using ClassConsole.Models;
using ClassConsole.Resources;
using ClassConsole.Services;
using ClassConsole.Services.Google;
using ClassConsole.Stores;
using Serilog;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ClassConsole.ViewModels.People
{
    /// <summary>
    /// The teachers and students in the side sheet. Adding, removing and changing the owner are only marked
    /// until the sheet is saved, then they're sent to Google. Only what Google confirms is shown as done,
    /// anything it refuses stays marked with the reason. (The old app's ClassroomMembershipManager.)
    /// </summary>
    public class ClassroomPeopleViewModel : BaseViewModel
    {
        private static readonly ILogger _logger = Log.ForContext<ClassroomPeopleViewModel>();

        // Enough to be quick without hitting Google's limits
        private const int MaxConcurrentChanges = 5;

        private readonly ClassroomModel _classroom;
        private readonly ClassroomsStore _classroomsStore;
        private readonly IClassroomInteraction _classroomInteraction;

        public ObservableCollection<ClassroomMemberViewModel> Teachers { get; } = new();
        public ObservableCollection<ClassroomMemberViewModel> Students { get; } = new();

        public PeoplePickerViewModel TeacherPicker { get; }
        public PeoplePickerViewModel StudentPicker { get; }

        public bool IsLoading
        {
            get => Get<bool>();
            private set => Set(value);
        }

        public string? LoadErrorMessage
        {
            get => Get<string?>();
            private set => Set(value);
        }

        public bool HasLoaded
        {
            get => Get<bool>();
            private set
            {
                if (Set(value))
                {
                    OnPropertyChanged(nameof(TabText));
                }
            }
        }

        public string TeachersHeading => string.Format(Strings.People_TeachersHeading, Teachers.Count(member => member.IsPendingAdd == false));
        public string StudentsHeading => string.Format(Strings.People_StudentsHeading, Students.Count(member => member.IsPendingAdd == false));

        /// <summary>
        /// e.g. "People (34)", once they've loaded.
        /// </summary>
        public string TabText
        {
            get
            {
                if (HasLoaded == false)
                {
                    return Strings.People_Heading;
                }

                return string.Format(Strings.People_TabWithCount, AllMembers().Count(member => member.IsPendingAdd == false));
            }
        }

        public bool HasChanges => AllMembers().Any(member => member.HasPendingChange);

        public int RemovalCount => AllMembers().Count(member => member.IsPendingRemoval);

        /// <summary>
        /// Raised whenever a change is marked or undone, so the sheet's Save button can follow it.
        /// </summary>
        public event EventHandler? ChangesChanged;

        public ClassroomPeopleViewModel(ClassroomModel classroom, ClassroomsStore classroomsStore, IClassroomInteraction classroomInteraction)
        {
            _classroom = classroom;
            _classroomsStore = classroomsStore;
            _classroomInteraction = classroomInteraction;

            TeacherPicker = new PeoplePickerViewModel(classroomInteraction, Strings.People_AddTeacher, user => Add(user, ClassroomRole.Teacher));
            StudentPicker = new PeoplePickerViewModel(classroomInteraction, Strings.People_AddStudent, user => Add(user, ClassroomRole.Student));
        }

        public override void Dispose()
        {
            TeacherPicker.Dispose();
            StudentPicker.Dispose();
            base.Dispose();
        }

        public async Task LoadAsync(CancellationToken cancellationToken)
        {
            IsLoading = true;
            LoadErrorMessage = null;

            try
            {
                Task<List<ClassroomMemberModel>> teachersTask = _classroomInteraction.ListMembersAsync(_classroom.Id, ClassroomRole.Teacher, cancellationToken);
                Task<List<ClassroomMemberModel>> studentsTask = _classroomInteraction.ListMembersAsync(_classroom.Id, ClassroomRole.Student, cancellationToken);

                await Task.WhenAll(teachersTask, studentsTask);

                Fill(Teachers, teachersTask.Result);
                Fill(Students, studentsTask.Result);
                HasLoaded = true;

                // Now the counts are known exactly, the list can show them too
                _classroomsStore.SetMemberCounts(_classroom, Teachers.Count, Students.Count);
            }
            catch (ClassConsoleException ex)
            {
                _logger.Warning(ex, "Couldn't load the people in classroom {ClassroomId}", _classroom.Id);
                LoadErrorMessage = ex.Message;
            }
            finally
            {
                IsLoading = false;
            }

            RaiseChangesChanged();
        }

        /// <summary>
        /// Adds go first, then the new owner, then removals, so someone can be added, made owner and the old owner
        /// removed in one save. Failures don't stop the rest, they're shown against the person.
        /// </summary>
        public async Task SaveAsync(CancellationToken cancellationToken)
        {
            List<ClassroomMemberViewModel> toAdd = AllMembers().Where(member => member.IsPendingAdd).ToList();
            ClassroomMemberViewModel? newOwner = Teachers.FirstOrDefault(member => member.IsPendingOwner);
            List<ClassroomMemberViewModel> toRemove = AllMembers().Where(member => member.IsPendingRemoval).ToList();

            using (SemaphoreService semaphore = new(MaxConcurrentChanges))
            {
                await semaphore.RunAsync(toAdd, member => AddToGoogleAsync(member, cancellationToken), cancellationToken);

                if (newOwner != null)
                {
                    await TransferOwnershipAsync(newOwner, cancellationToken);
                }

                await semaphore.RunAsync(toRemove, member => RemoveFromGoogleAsync(member, cancellationToken), cancellationToken);
            }

            RefreshOwner();
            RaiseChangesChanged();
        }

        /// <summary>
        /// Undoes every change that hasn't been saved.
        /// </summary>
        public void Discard()
        {
            foreach (ClassroomMemberViewModel member in AllMembers().ToList())
            {
                if (member.IsPendingAdd)
                {
                    RemoveFromList(member);
                    continue;
                }

                member.IsPendingRemoval = false;
                member.IsPendingOwner = false;
                member.ErrorMessage = null;
            }

            TeacherPicker.ErrorMessage = null;
            StudentPicker.ErrorMessage = null;
            RefreshOwner();
            RaiseChangesChanged();
        }

        /// <summary>
        /// For when the owner was changed somewhere else, e.g. a bulk transfer.
        /// </summary>
        public void RefreshOwner()
        {
            bool hasNewOwner = Teachers.Any(member => member.IsPendingOwner);

            foreach (ClassroomMemberViewModel teacher in Teachers)
            {
                teacher.IsOwner = teacher.Member.UserId == _classroom.OwnerId && teacher.IsPendingAdd == false;
                teacher.CanRemoveOwner = hasNewOwner;

                // The owner can't be removed unless someone else takes over
                if (teacher.IsOwner && teacher.IsPendingRemoval && hasNewOwner == false)
                {
                    teacher.IsPendingRemoval = false;
                }
            }
        }

        private void Add(DirectoryUserModel user, ClassroomRole role)
        {
            PeoplePickerViewModel picker = role == ClassroomRole.Teacher ? TeacherPicker : StudentPicker;
            ClassroomMemberViewModel? existing = AllMembers().FirstOrDefault(member => IsSamePerson(member, user));

            if (existing != null)
            {
                if (existing.Member.Role != role)
                {
                    string message = role == ClassroomRole.Teacher ? Strings.MemberError_AlreadyStudent : Strings.MemberError_AlreadyTeacher;
                    picker.ErrorMessage = string.Format(message, user.Email);
                    return;
                }

                // Adding someone marked for removal just keeps them
                existing.IsPendingRemoval = false;
                existing.ErrorMessage = null;
                RaiseChangesChanged();
                return;
            }

            ClassroomMemberModel member = new()
            {
                UserId = user.Id,
                Email = user.Email,
                Name = user.Name,
                Role = role
            };

            ClassroomMemberViewModel memberViewModel = CreateMemberViewModel(member);
            memberViewModel.IsPendingAdd = true;
            ListFor(role).Add(memberViewModel);

            RaiseChangesChanged();
        }

        private void Remove(ClassroomMemberViewModel member)
        {
            member.ErrorMessage = null;

            if (member.IsPendingAdd)
            {
                RemoveFromList(member);
            }
            else
            {
                member.IsPendingOwner = false;
                member.IsPendingRemoval = true;
            }

            RefreshOwner();
            RaiseChangesChanged();
        }

        private void Undo(ClassroomMemberViewModel member)
        {
            member.ErrorMessage = null;
            member.IsPendingRemoval = false;
            member.IsPendingOwner = false;

            RefreshOwner();
            RaiseChangesChanged();
        }

        private void MakeOwner(ClassroomMemberViewModel member)
        {
            foreach (ClassroomMemberViewModel teacher in Teachers)
            {
                teacher.IsPendingOwner = false;
            }

            member.ErrorMessage = null;
            member.IsPendingOwner = true;

            RefreshOwner();
            RaiseChangesChanged();
        }

        private async Task AddToGoogleAsync(ClassroomMemberViewModel member, CancellationToken cancellationToken)
        {
            try
            {
                member.Member = await _classroomsStore.AddMemberAsync(_classroom, member.Member.Email, member.Member.Role, cancellationToken);
                member.IsPendingAdd = false;
                member.ErrorMessage = null;
            }
            catch (ClassConsoleException ex)
            {
                _logger.Warning(ex, "Couldn't add {Email} to classroom {ClassroomId}", member.Member.Email, _classroom.Id);
                member.ErrorMessage = ex.Message;
            }
        }

        private async Task TransferOwnershipAsync(ClassroomMemberViewModel newOwner, CancellationToken cancellationToken)
        {
            // If adding them failed, Google would refuse this too
            if (newOwner.IsPendingAdd)
            {
                return;
            }

            try
            {
                newOwner.Member = await _classroomsStore.TransferOwnershipAsync(_classroom, newOwner.Member.Email, cancellationToken);
                newOwner.IsPendingOwner = false;
                newOwner.ErrorMessage = null;
            }
            catch (ClassConsoleException ex)
            {
                _logger.Warning(ex, "Couldn't make {Email} the owner of classroom {ClassroomId}", newOwner.Member.Email, _classroom.Id);
                newOwner.ErrorMessage = ex.Message;
            }
        }

        private async Task RemoveFromGoogleAsync(ClassroomMemberViewModel member, CancellationToken cancellationToken)
        {
            try
            {
                await _classroomsStore.RemoveMemberAsync(_classroom, member.Member, cancellationToken);
                RemoveFromList(member);
            }
            catch (ClassConsoleException ex)
            {
                _logger.Warning(ex, "Couldn't remove {Email} from classroom {ClassroomId}", member.Member.Email, _classroom.Id);
                member.ErrorMessage = ex.Message;
            }
        }

        private void Fill(ObservableCollection<ClassroomMemberViewModel> list, List<ClassroomMemberModel> members)
        {
            list.Clear();

            // The owner first, then everyone by name, like Google Classroom shows them
            IEnumerable<ClassroomMemberModel> sortedMembers = members
                .OrderBy(member => member.UserId == _classroom.OwnerId ? 0 : 1)
                .ThenBy(member => string.IsNullOrEmpty(member.Name) ? member.Email : member.Name, StringComparer.CurrentCultureIgnoreCase);

            foreach (ClassroomMemberModel member in sortedMembers)
            {
                list.Add(CreateMemberViewModel(member));
            }

            RefreshOwner();
        }

        private ClassroomMemberViewModel CreateMemberViewModel(ClassroomMemberModel member)
        {
            return new ClassroomMemberViewModel(member, Remove, Undo, MakeOwner);
        }

        private void RemoveFromList(ClassroomMemberViewModel member)
        {
            ListFor(member.Member.Role).Remove(member);
        }

        private ObservableCollection<ClassroomMemberViewModel> ListFor(ClassroomRole role) => role == ClassroomRole.Teacher ? Teachers : Students;

        private IEnumerable<ClassroomMemberViewModel> AllMembers() => Teachers.Concat(Students);

        private static bool IsSamePerson(ClassroomMemberViewModel member, DirectoryUserModel user)
        {
            return member.Member.UserId == user.Id || string.Equals(member.Member.Email, user.Email, StringComparison.OrdinalIgnoreCase);
        }

        private void RaiseChangesChanged()
        {
            OnPropertyChanged(nameof(HasChanges));
            OnPropertyChanged(nameof(RemovalCount));
            OnPropertyChanged(nameof(TeachersHeading));
            OnPropertyChanged(nameof(StudentsHeading));
            OnPropertyChanged(nameof(TabText));
            ChangesChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
