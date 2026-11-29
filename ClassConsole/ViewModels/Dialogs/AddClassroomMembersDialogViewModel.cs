using ClassConsole.Commands;
using ClassConsole.Models;
using ClassConsole.Resources;
using ClassConsole.Services;
using ClassConsole.Services.Google;
using ClassConsole.Stores;
using ClassConsole.ViewModels.People;
using Serilog;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;

namespace ClassConsole.ViewModels.Dialogs
{
    /// <summary>
    /// Adds teachers or students to one classroom, opened from the side sheet. People already in the classroom aren't
    /// offered. Pick people, then Add shows progress like the bulk actions; each person is passed back as soon as Google
    /// has added them. If everyone's added it closes, otherwise it lists who couldn't be and why.
    /// </summary>
    public class AddClassroomMembersDialogViewModel : DialogViewModel
    {
        private static readonly ILogger _logger = Log.ForContext<AddClassroomMembersDialogViewModel>();

        // Enough to be quick without hitting Google's limits
        private const int MaxConcurrentAdds = 5;

        private enum Stage
        {
            Picking,
            Running,
            Finished
        }

        private readonly ClassroomsStore _classroomsStore;
        private readonly ClassroomModel _classroom;
        private readonly ClassroomRole _role;
        private readonly Action<ClassroomMemberModel> _added;
        private readonly AsyncRelayCommand _addCommand;
        private readonly RelayCommand _stopCommand;
        private readonly CancellationTokenSource _cancellation = new();

        private int _addedCount;
        private bool _wasStopped;

        public PeopleMultiPickerViewModel People { get; }

        public ObservableCollection<PersonFailure> Failures { get; } = new();

        public bool IsPicking => CurrentStage == Stage.Picking;
        public bool IsRunning => CurrentStage == Stage.Running;
        public bool IsFinished => CurrentStage == Stage.Finished;

        public int TotalCount
        {
            get => Get<int>();
            private set => Set(value);
        }

        public int CompletedCount
        {
            get => Get<int>();
            private set
            {
                if (Set(value))
                {
                    OnPropertyChanged(nameof(ProgressText));
                }
            }
        }

        public string ProgressText => string.Format(Strings.ClassroomAction_Progress, CompletedCount, TotalCount);

        public string ResultText
        {
            get
            {
                string resultText = string.Format(Strings.AddMembersDialog_Result, DisplayText.People(_addedCount));

                if (_wasStopped)
                {
                    return string.Format(Strings.ClassroomAction_Stopped, CompletedCount, TotalCount) + " " + resultText;
                }

                return resultText;
            }
        }

        public bool HasFailures => Failures.Count > 0;

        public string FailuresHeading => string.Format(Strings.AddMembersDialog_Failures, DisplayText.People(Failures.Count));

        // The dialog's two buttons do different things on each page, as in the bulk action dialogs
        public string? CancelButtonText => IsRunning ? Strings.ClassroomAction_Stop : Strings.Dialog_Cancel;
        public ICommand? CancelButtonCommand => IsFinished ? null : (IsRunning ? _stopCommand : CancelCommand);
        public string ConfirmButtonText => IsFinished ? Strings.ClassroomAction_Done : Strings.AddPeopleDialog_Action;
        public ICommand? ConfirmButtonCommand => IsRunning ? null : (IsFinished ? CancelCommand : _addCommand);

        private Stage CurrentStage
        {
            get => Get(Stage.Picking);
            set
            {
                if (Set(value))
                {
                    OnPropertyChanged(nameof(IsPicking));
                    OnPropertyChanged(nameof(IsRunning));
                    OnPropertyChanged(nameof(IsFinished));
                    OnPropertyChanged(nameof(CancelButtonText));
                    OnPropertyChanged(nameof(CancelButtonCommand));
                    OnPropertyChanged(nameof(ConfirmButtonText));
                    OnPropertyChanged(nameof(ConfirmButtonCommand));
                }
            }
        }

        public AddClassroomMembersDialogViewModel(DialogNavigationStore dialogNavigationStore, ClassroomsStore classroomsStore, IDirectoryInteraction directoryInteraction, ClassroomModel classroom, ClassroomRole role, IReadOnlyList<ClassroomMemberModel> currentMembers, Action<ClassroomMemberModel> added)
            : base(dialogNavigationStore)
        {
            _classroomsStore = classroomsStore;
            _classroom = classroom;
            _role = role;
            _added = added;

            Title = role == ClassroomRole.Teacher ? Strings.AddMembersDialog_TeachersTitle : Strings.AddMembersDialog_StudentsTitle;

            People = new PeopleMultiPickerViewModel(directoryInteraction, Strings.AddPeopleDialog_Search, user => IsInClassroom(user, currentMembers));
            People.SelectionChanged += People_SelectionChanged;

            _addCommand = new AsyncRelayCommand(AddAsync, () => People.HasSelection);
            _stopCommand = new RelayCommand(() => _cancellation.Cancel());
        }

        public override void Dispose()
        {
            // Closing the dialog part way through stops what's left
            _cancellation.Cancel();
            People.SelectionChanged -= People_SelectionChanged;
            People.Dispose();
            base.Dispose();
        }

        private async Task AddAsync()
        {
            List<DirectoryUserModel> people = People.SelectedPeople.Select(chip => chip.User).ToList();

            TotalCount = people.Count;
            CurrentStage = Stage.Running;
            IsBusy = true;

            try
            {
                using (SemaphoreService semaphore = new(MaxConcurrentAdds))
                {
                    await semaphore.RunAsync(people, AddOneAsync, _cancellation.Token);
                }
            }
            catch (OperationCanceledException)
            {
                _wasStopped = true;
            }
            finally
            {
                IsBusy = false;
            }

            // Nothing to report if everyone was added, the side sheet already shows them
            if (Failures.Count == 0 && _wasStopped == false)
            {
                Close();
                return;
            }

            OnPropertyChanged(nameof(ResultText));
            OnPropertyChanged(nameof(HasFailures));
            OnPropertyChanged(nameof(FailuresHeading));
            CurrentStage = Stage.Finished;
        }

        private async Task AddOneAsync(DirectoryUserModel person)
        {
            try
            {
                ClassroomMemberModel member = await _classroomsStore.AddMemberAsync(_classroom, person.Email, _role, _cancellation.Token);
                _addedCount++;
                _added(member);
            }
            catch (ClassConsoleException ex)
            {
                _logger.Warning(ex, "Couldn't add {Email} to classroom {ClassroomId}", person.Email, _classroom.Id);
                Failures.Add(new PersonFailure(person, ex.Message));
            }

            CompletedCount++;
        }

        private static bool IsInClassroom(DirectoryUserModel user, IReadOnlyList<ClassroomMemberModel> members)
        {
            return members.Any(member => member.UserId == user.Id || string.Equals(member.Email, user.Email, StringComparison.OrdinalIgnoreCase));
        }

        private void People_SelectionChanged(object? sender, EventArgs e) => _addCommand.RaiseCanExecuteChanged();
    }
}
