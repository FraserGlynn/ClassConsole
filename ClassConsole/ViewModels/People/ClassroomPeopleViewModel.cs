using ClassConsole.Commands;
using ClassConsole.Models;
using ClassConsole.Resources;
using ClassConsole.Services;
using ClassConsole.Services.Google;
using ClassConsole.Stores;
using ClassConsole.ViewModels.Dialogs;
using Serilog;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;

namespace ClassConsole.ViewModels.People
{
    /// <summary>
    /// The teachers and students in the side sheet, laid out like Google Classroom's People page.
    /// Changes go to Google straight away: people are added through a dialog, and removing someone or making them
    /// the owner asks first. Anything Google refuses is shown against the person.
    /// </summary>
    public class ClassroomPeopleViewModel : BaseViewModel
    {
        private static readonly ILogger _logger = Log.ForContext<ClassroomPeopleViewModel>();

        // Enough to be quick without hitting Google's limits
        private const int MaxConcurrentRemovals = 5;

        private readonly ClassroomModel _classroom;
        private readonly ClassroomsStore _classroomsStore;
        private readonly IClassroomInteraction _classroomInteraction;
        private readonly DialogNavigationStore _dialogNavigationStore;
        private readonly DialogFactory _dialogFactory;
        private readonly CancellationToken _cancellationToken;
        private readonly RelayCommand _addTeachersCommand;
        private readonly RelayCommand _addStudentsCommand;
        private readonly AsyncRelayCommand _removeSelectedStudentsCommand;

        public ObservableCollection<ClassroomMemberViewModel> Teachers { get; } = new();
        public ObservableCollection<ClassroomMemberViewModel> Students { get; } = new();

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
                    RefreshCounts();
                }
            }
        }

        /// <summary>
        /// e.g. "3 teachers", next to the Add button like Classroom.
        /// </summary>
        public string TeachersCountText => Teachers.Count == 1 ? Strings.People_OneTeacher : string.Format(Strings.People_TeachersCount, Teachers.Count);
        public string StudentsCountText => Students.Count == 1 ? Strings.People_OneStudent : string.Format(Strings.People_StudentsCount, Students.Count);

        /// <summary>
        /// e.g. "People (34)", once they've loaded.
        /// </summary>
        public string TabText => HasLoaded ? string.Format(Strings.People_TabWithCount, Teachers.Count + Students.Count) : Strings.People_Heading;

        public ICommand AddTeachersCommand => _addTeachersCommand;
        public ICommand AddStudentsCommand => _addStudentsCommand;
        public ICommand RemoveSelectedStudentsCommand => _removeSelectedStudentsCommand;

        public int SelectedStudentCount => Students.Count(student => student.IsSelected);

        public bool HasSelectedStudents => SelectedStudentCount > 0;

        public string SelectedStudentsText => string.Format(Strings.People_SelectedCount, SelectedStudentCount);

        public bool HasStudents => Students.Count > 0;

        public bool IsRemovingStudents
        {
            get => Get<bool>();
            private set
            {
                if (Set(value))
                {
                    OnPropertyChanged(nameof(IsShowingSelectedCount));
                }
            }
        }

        public int RemovalTotal
        {
            get => Get<int>();
            private set => Set(value);
        }

        public int RemovalCompleted
        {
            get => Get<int>();
            private set
            {
                if (Set(value))
                {
                    OnPropertyChanged(nameof(RemovalProgressText));
                }
            }
        }

        /// <summary>
        /// e.g. "2 of 5 removed", in place of how many are ticked while they're being removed.
        /// </summary>
        public string RemovalProgressText => string.Format(Strings.People_RemovingProgress, RemovalCompleted, RemovalTotal);

        public bool IsShowingSelectedCount => HasSelectedStudents && IsRemovingStudents == false;

        /// <summary>
        /// The tick above the students: on when they're all ticked, off when none are, and in between otherwise.
        /// Ticking it ticks everyone, unticking it clears them.
        /// </summary>
        public bool? AreAllStudentsSelected
        {
            get
            {
                if (SelectedStudentCount == 0)
                {
                    return false;
                }

                return SelectedStudentCount == Students.Count ? true : null;
            }
            set
            {
                bool isSelecting = value == true;
                foreach (ClassroomMemberViewModel student in Students)
                {
                    student.IsSelected = isSelecting;
                }
            }
        }

        /// <param name="cancellationToken">Cancelled when the side sheet closes.</param>
        public ClassroomPeopleViewModel(ClassroomModel classroom, ClassroomsStore classroomsStore, IClassroomInteraction classroomInteraction, DialogNavigationStore dialogNavigationStore, DialogFactory dialogFactory, CancellationToken cancellationToken)
        {
            _classroom = classroom;
            _classroomsStore = classroomsStore;
            _classroomInteraction = classroomInteraction;
            _dialogNavigationStore = dialogNavigationStore;
            _dialogFactory = dialogFactory;
            _cancellationToken = cancellationToken;

            _addTeachersCommand = new RelayCommand(() => OpenAddDialog(ClassroomRole.Teacher), () => HasLoaded);
            _addStudentsCommand = new RelayCommand(() => OpenAddDialog(ClassroomRole.Student), () => HasLoaded);
            _removeSelectedStudentsCommand = new AsyncRelayCommand(RemoveSelectedStudentsAsync, () => HasSelectedStudents);
        }

        public async Task LoadAsync()
        {
            IsLoading = true;
            LoadErrorMessage = null;

            try
            {
                Task<List<ClassroomMemberModel>> teachersTask = _classroomInteraction.ListMembersAsync(_classroom.Id, ClassroomRole.Teacher, _cancellationToken);
                Task<List<ClassroomMemberModel>> studentsTask = _classroomInteraction.ListMembersAsync(_classroom.Id, ClassroomRole.Student, _cancellationToken);

                await Task.WhenAll(teachersTask, studentsTask);

                Fill(Teachers, teachersTask.Result);
                Fill(Students, studentsTask.Result);
                HasLoaded = true;
                _addTeachersCommand.RaiseCanExecuteChanged();
                _addStudentsCommand.RaiseCanExecuteChanged();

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
        }

        /// <summary>
        /// For when the owner was changed, here or somewhere else such as a bulk transfer.
        /// </summary>
        public void RefreshOwner()
        {
            foreach (ClassroomMemberViewModel teacher in Teachers)
            {
                teacher.IsOwner = teacher.Member.UserId == _classroom.OwnerId;
            }
        }

        private void OpenAddDialog(ClassroomRole role)
        {
            List<ClassroomMemberModel> currentMembers = Teachers.Concat(Students).Select(member => member.Member).ToList();
            AddClassroomMembersDialogViewModel dialog = _dialogFactory.CreateAddMembersDialog(_classroom, role, currentMembers, MemberAdded);
            _dialogNavigationStore.Open(dialog);
        }

        private void MemberAdded(ClassroomMemberModel member)
        {
            ObservableCollection<ClassroomMemberViewModel> list = ListFor(member.Role);

            // Google says someone already there was added, so they'd otherwise show twice
            if (list.Any(existing => existing.Member.UserId == member.UserId))
            {
                return;
            }

            list.Add(CreateMemberViewModel(member));
            RefreshCounts();
        }

        private async Task RemoveAsync(ClassroomMemberViewModel member)
        {
            string title = string.Format(Strings.People_ConfirmRemoveTitle, member.Name);
            string message = string.Format(Strings.People_ConfirmRemoveMessage, member.Name);
            if (await ConfirmAsync(title, message, Strings.People_Remove) == false)
            {
                return;
            }

            member.IsBusy = true;
            member.ErrorMessage = null;

            try
            {
                await _classroomsStore.RemoveMemberAsync(_classroom, member.Member, _cancellationToken);
                ListFor(member.Member.Role).Remove(member);
                RefreshCounts();
            }
            catch (OperationCanceledException)
            {
                // The side sheet was closed
            }
            catch (ClassConsoleException ex)
            {
                _logger.Warning(ex, "Couldn't remove {Email} from classroom {ClassroomId}", member.Email, _classroom.Id);
                member.ErrorMessage = ex.Message;
            }
            finally
            {
                member.IsBusy = false;
            }
        }

        private async Task RemoveSelectedStudentsAsync()
        {
            List<ClassroomMemberViewModel> students = Students.Where(student => student.IsSelected).ToList();

            string title = students.Count == 1
                ? string.Format(Strings.People_ConfirmRemoveTitle, students[0].Name)
                : string.Format(Strings.People_ConfirmRemoveStudentsTitle, students.Count);
            if (await ConfirmAsync(title, Strings.People_ConfirmRemoveStudentsMessage, Strings.People_Remove) == false)
            {
                return;
            }

            RemovalTotal = students.Count;
            RemovalCompleted = 0;
            IsRemovingStudents = true;

            try
            {
                using (SemaphoreService semaphore = new(MaxConcurrentRemovals))
                {
                    await semaphore.RunAsync(students, RemoveSelectedStudentAsync, _cancellationToken);
                }
            }
            catch (OperationCanceledException)
            {
                // The side sheet was closed. Whoever was removed already stays removed.
            }
            finally
            {
                IsRemovingStudents = false;
            }
        }

        // Anyone Google refuses stays ticked, with the reason, so they can be tried again
        private async Task RemoveSelectedStudentAsync(ClassroomMemberViewModel student)
        {
            student.IsInBulkRemoval = true;
            student.IsBusy = true;
            student.ErrorMessage = null;

            try
            {
                await _classroomsStore.RemoveMemberAsync(_classroom, student.Member, _cancellationToken);
                student.IsSelected = false;
                Students.Remove(student);
                RefreshCounts();
            }
            catch (ClassConsoleException ex)
            {
                _logger.Warning(ex, "Couldn't remove {Email} from classroom {ClassroomId}", student.Email, _classroom.Id);
                student.ErrorMessage = ex.Message;
            }
            finally
            {
                student.IsBusy = false;
                student.IsInBulkRemoval = false;
                RemovalCompleted++;
            }
        }

        private async Task MakeOwnerAsync(ClassroomMemberViewModel member)
        {
            ClassroomMemberViewModel? currentOwner = Teachers.FirstOrDefault(teacher => teacher.IsOwner);
            string currentOwnerName = currentOwner?.Name ?? Strings.People_CurrentOwner;

            string title = string.Format(Strings.People_ConfirmOwnerTitle, member.Name);
            string message = string.Format(Strings.People_ConfirmOwnerMessage, member.Name, currentOwnerName);
            if (await ConfirmAsync(title, message, Strings.People_MakeOwner) == false)
            {
                return;
            }

            member.IsBusy = true;
            member.ErrorMessage = null;

            try
            {
                await _classroomsStore.TransferOwnershipAsync(_classroom, member.Email, _cancellationToken);
                RefreshOwner();
            }
            catch (OperationCanceledException)
            {
                // The side sheet was closed
            }
            catch (ClassConsoleException ex)
            {
                _logger.Warning(ex, "Couldn't make {Email} the owner of classroom {ClassroomId}", member.Email, _classroom.Id);
                member.ErrorMessage = ex.Message;
            }
            finally
            {
                member.IsBusy = false;
            }
        }

        private async Task<bool> ConfirmAsync(string title, string message, string confirmText)
        {
            ConfirmDialogViewModel dialog = _dialogFactory.CreateConfirmDialog(title, message, confirmText);
            _dialogNavigationStore.Open(dialog);
            return await dialog.Result;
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
            ClassroomMemberViewModel memberViewModel = new(member, RemoveAsync, MakeOwnerAsync, SelectionChanged);
            memberViewModel.IsOwner = member.UserId == _classroom.OwnerId;
            return memberViewModel;
        }

        private ObservableCollection<ClassroomMemberViewModel> ListFor(ClassroomRole role) => role == ClassroomRole.Teacher ? Teachers : Students;

        private void RefreshCounts()
        {
            OnPropertyChanged(nameof(TeachersCountText));
            OnPropertyChanged(nameof(StudentsCountText));
            OnPropertyChanged(nameof(TabText));
            OnPropertyChanged(nameof(HasStudents));
            SelectionChanged();
        }

        private void SelectionChanged()
        {
            OnPropertyChanged(nameof(SelectedStudentCount));
            OnPropertyChanged(nameof(HasSelectedStudents));
            OnPropertyChanged(nameof(SelectedStudentsText));
            OnPropertyChanged(nameof(IsShowingSelectedCount));
            OnPropertyChanged(nameof(AreAllStudentsSelected));
            _removeSelectedStudentsCommand.RaiseCanExecuteChanged();
        }
    }
}
