using ClassConsole.Commands;
using ClassConsole.Models;
using ClassConsole.Resources;
using ClassConsole.Services.Google;
using ClassConsole.Stores;
using ClassConsole.ViewModels.Dialogs;
using ClassConsole.ViewModels.People;
using Serilog;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;

namespace ClassConsole.ViewModels
{
    /// <summary>
    /// The side sheet for one classroom. Edits are made to copies of the fields, and changes to the people are only
    /// marked, so the classroom itself only changes once Google has saved them.
    /// </summary>
    public class ClassroomDetailsViewModel : BaseViewModel
    {
        private static readonly ILogger _logger = Log.ForContext<ClassroomDetailsViewModel>();

        private readonly ClassroomsStore _classroomsStore;
        private readonly IClassroomInteraction _classroomInteraction;
        private readonly DialogNavigationStore _dialogNavigationStore;
        private readonly DialogFactory _dialogFactory;
        private readonly Action _close;

        private readonly AsyncRelayCommand _saveCommand;
        private readonly RelayCommand _discardChangesCommand;
        private readonly CancellationTokenSource _cancellation = new();

        public ClassroomModel Classroom { get; }

        public ClassroomPeopleViewModel People { get; }

        public string Name
        {
            get => Get(string.Empty);
            set
            {
                if (Set(value))
                {
                    NameError = string.IsNullOrWhiteSpace(value) ? Strings.Edit_Error_NameRequired : null;
                    FieldChanged();
                }
            }
        }

        public string? NameError
        {
            get => Get<string?>();
            private set => Set(value);
        }

        public string Section
        {
            get => Get(string.Empty);
            set
            {
                if (Set(value))
                {
                    FieldChanged();
                }
            }
        }

        public string Room
        {
            get => Get(string.Empty);
            set
            {
                if (Set(value))
                {
                    FieldChanged();
                }
            }
        }

        public string Heading
        {
            get => Get(string.Empty);
            set
            {
                if (Set(value))
                {
                    FieldChanged();
                }
            }
        }

        public string Description
        {
            get => Get(string.Empty);
            set
            {
                if (Set(value))
                {
                    FieldChanged();
                }
            }
        }

        public bool IsSaving
        {
            get => Get<bool>();
            private set
            {
                if (Set(value))
                {
                    _saveCommand.RaiseCanExecuteChanged();
                    _discardChangesCommand.RaiseCanExecuteChanged();
                }
            }
        }

        public string? ErrorMessage
        {
            get => Get<string?>();
            private set => Set(value);
        }

        public bool HasChanges => GetChanges().HasChanges || People.HasChanges;

        /// <summary>
        /// 0 for Details, 1 for People. Only used when the sheet is too narrow to show both side by side.
        /// </summary>
        public int SelectedTabIndex
        {
            get => Get<int>();
            set
            {
                if (Set(value))
                {
                    OnPropertyChanged(nameof(IsPeopleTabSelected));
                }
            }
        }

        public bool IsPeopleTabSelected => SelectedTabIndex == 1;

        public string Title => Classroom.Name;
        public string State => ClassroomStateNames.GetName(Classroom.State);
        public bool IsActive => Classroom.State == ClassroomState.Active;
        public bool IsArchived => Classroom.State == ClassroomState.Archived;
        public bool CanArchive => IsArchived == false;
        public bool CanActivate => IsActive == false;
        public string Created => DisplayText.Date(Classroom.CreatedOn);
        public string Updated => DisplayText.Date(Classroom.UpdatedOn);
        public string Id => Classroom.Id;

        public string Owner
        {
            get
            {
                if (Classroom.HasDetails == false)
                {
                    return Strings.Details_Loading;
                }

                return Classroom.OwnerEmail ?? Strings.ClassroomList_OwnerUnknown;
            }
        }

        public string Teachers => Classroom.TeacherCount?.ToString("N0") ?? Strings.Details_Loading;
        public string Students => Classroom.StudentCount?.ToString("N0") ?? Strings.Details_Loading;

        public ICommand SaveCommand => _saveCommand;
        public ICommand DiscardChangesCommand => _discardChangesCommand;
        public ICommand CloseCommand { get; }
        public ICommand ArchiveCommand { get; }
        public ICommand ActivateCommand { get; }
        public ICommand DeleteCommand { get; }

        public ClassroomDetailsViewModel(ClassroomModel classroom, ClassroomsStore classroomsStore, IClassroomInteraction classroomInteraction, DialogNavigationStore dialogNavigationStore, DialogFactory dialogFactory, Action close)
        {
            Classroom = classroom;
            _classroomsStore = classroomsStore;
            _classroomInteraction = classroomInteraction;
            _dialogNavigationStore = dialogNavigationStore;
            _dialogFactory = dialogFactory;
            _close = close;

            _saveCommand = new AsyncRelayCommand(SaveAsync, () => HasChanges && IsSaving == false && string.IsNullOrWhiteSpace(Name) == false);
            _discardChangesCommand = new RelayCommand(DiscardChanges, () => HasChanges && IsSaving == false);
            CloseCommand = new RelayCommand(_close);
            ArchiveCommand = new RelayCommand(() => _dialogNavigationStore.Open(_dialogFactory.CreateArchiveDialog(OnlyThisClassroom())));
            ActivateCommand = new RelayCommand(() => _dialogNavigationStore.Open(_dialogFactory.CreateActivateDialog(OnlyThisClassroom())));
            DeleteCommand = new RelayCommand(() => _dialogNavigationStore.Open(_dialogFactory.CreateDeleteDialog(OnlyThisClassroom())));

            People = new ClassroomPeopleViewModel(classroom, classroomsStore, classroomInteraction);
            People.ChangesChanged += People_ChangesChanged;

            ResetFields();

            _classroomsStore.ClassroomUpdated += ClassroomsStore_ClassroomUpdated;
            _classroomsStore.ClassroomRemoved += ClassroomsStore_ClassroomRemoved;
            _classroomsStore.ClassroomsChanged += ClassroomsStore_ClassroomsChanged;

            if (Classroom.HasDetails == false)
            {
                // Not awaited so the sheet shows straight away, LoadDetailsAsync handles its own errors
                _ = LoadDetailsAsync();
            }

            // Not awaited for the same reason, LoadPeopleAsync handles its own errors
            _ = LoadPeopleAsync();
        }

        public override void Dispose()
        {
            _cancellation.Cancel();
            _classroomsStore.ClassroomUpdated -= ClassroomsStore_ClassroomUpdated;
            _classroomsStore.ClassroomRemoved -= ClassroomsStore_ClassroomRemoved;
            _classroomsStore.ClassroomsChanged -= ClassroomsStore_ClassroomsChanged;
            People.ChangesChanged -= People_ChangesChanged;
            People.Dispose();
            base.Dispose();
        }

        private async Task SaveAsync()
        {
            if (People.RemovalCount > 0)
            {
                bool isConfirmed = await ConfirmRemovalsAsync();
                if (isConfirmed == false)
                {
                    return;
                }
            }

            IsSaving = true;
            ErrorMessage = null;

            try
            {
                bool hasSavedFields = await SaveFieldsAsync();
                await People.SaveAsync(_cancellation.Token);

                if (hasSavedFields)
                {
                    ResetFields();
                }
            }
            catch (OperationCanceledException)
            {
                // The sheet was closed while saving
            }
            finally
            {
                IsSaving = false;
                FieldChanged();
            }
        }

        // Returns false if Google refused, the error is shown in the sheet. The people are still saved either way.
        private async Task<bool> SaveFieldsAsync()
        {
            ClassroomChanges changes = GetChanges();
            if (changes.HasChanges == false)
            {
                return true;
            }

            try
            {
                await _classroomsStore.UpdateClassroomAsync(Classroom, changes, _cancellation.Token);
                return true;
            }
            catch (ClassConsoleException ex)
            {
                _logger.Warning(ex, "Couldn't save classroom {ClassroomId}", Classroom.Id);
                ErrorMessage = ex.Message;
                return false;
            }
        }

        private async Task<bool> ConfirmRemovalsAsync()
        {
            string message = People.RemovalCount == 1
                ? Strings.People_ConfirmRemoveOne
                : string.Format(Strings.People_ConfirmRemoveMany, People.RemovalCount);

            ConfirmDialogViewModel dialog = _dialogFactory.CreateConfirmDialog(Strings.People_ConfirmRemoveTitle, message, Strings.People_ConfirmRemoveAction);
            _dialogNavigationStore.Open(dialog);

            return await dialog.Result;
        }

        private async Task LoadPeopleAsync()
        {
            try
            {
                await People.LoadAsync(_cancellation.Token);
            }
            catch (OperationCanceledException)
            {
                // The sheet was closed first
            }
        }

        private async Task LoadDetailsAsync()
        {
            try
            {
                await _classroomInteraction.LoadDetailsAsync(Classroom, _cancellation.Token);
                RefreshClassroom();
            }
            catch (OperationCanceledException)
            {
                // The sheet was closed first
            }
            catch (ClassConsoleException ex)
            {
                _logger.Warning(ex, "Couldn't load details for classroom {ClassroomId}", Classroom.Id);
            }
        }

        // Only what's different is sent, so a field someone else changed in the meantime isn't overwritten
        private ClassroomChanges GetChanges()
        {
            ClassroomChanges changes = new();

            if (Name.Trim() != Classroom.Name)
            {
                changes.Name = Name.Trim();
            }

            if (Section.Trim() != Classroom.Section)
            {
                changes.Section = Section.Trim();
            }

            if (Room.Trim() != Classroom.Room)
            {
                changes.Room = Room.Trim();
            }

            if (Heading.Trim() != Classroom.Heading)
            {
                changes.Heading = Heading.Trim();
            }

            if (Description.Trim() != Classroom.Description)
            {
                changes.Description = Description.Trim();
            }

            return changes;
        }

        private void ResetFields()
        {
            Name = Classroom.Name;
            Section = Classroom.Section;
            Room = Classroom.Room;
            Heading = Classroom.Heading;
            Description = Classroom.Description;
            ErrorMessage = null;
        }

        private void DiscardChanges()
        {
            ResetFields();
            People.Discard();
        }

        private List<ClassroomModel> OnlyThisClassroom() => new() { Classroom };

        private void FieldChanged()
        {
            OnPropertyChanged(nameof(HasChanges));
            _saveCommand.RaiseCanExecuteChanged();
            _discardChangesCommand.RaiseCanExecuteChanged();
        }

        private void RefreshClassroom()
        {
            OnPropertyChanged(nameof(Title));
            OnPropertyChanged(nameof(State));
            OnPropertyChanged(nameof(IsActive));
            OnPropertyChanged(nameof(IsArchived));
            OnPropertyChanged(nameof(CanArchive));
            OnPropertyChanged(nameof(CanActivate));
            OnPropertyChanged(nameof(Owner));
            OnPropertyChanged(nameof(Teachers));
            OnPropertyChanged(nameof(Students));
            OnPropertyChanged(nameof(Updated));
            FieldChanged();
        }

        private void ClassroomsStore_ClassroomUpdated(object? sender, ClassroomEventArgs e)
        {
            if (e.Classroom != Classroom)
            {
                return;
            }

            // Something else changed it, e.g. a bulk edit. Anything being typed is kept.
            if (GetChanges().HasChanges == false)
            {
                ResetFields();
            }

            People.RefreshOwner();
            RefreshClassroom();
        }

        private void ClassroomsStore_ClassroomRemoved(object? sender, ClassroomEventArgs e)
        {
            if (e.Classroom == Classroom)
            {
                _close();
            }
        }

        private void People_ChangesChanged(object? sender, EventArgs e) => FieldChanged();

        // A reload makes new classrooms, so this one is out of date
        private void ClassroomsStore_ClassroomsChanged(object? sender, EventArgs e) => _close();
    }
}
