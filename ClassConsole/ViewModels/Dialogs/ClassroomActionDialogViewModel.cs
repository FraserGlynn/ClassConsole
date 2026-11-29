using ClassConsole.Commands;
using ClassConsole.Models;
using ClassConsole.Resources;
using ClassConsole.Services;
using ClassConsole.Stores;
using Serilog;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;

namespace ClassConsole.ViewModels.Dialogs
{
    /// <summary>
    /// Asks to confirm, runs the action on every classroom with progress, then shows any that failed.
    /// If they all worked it just closes. Classrooms that were done before stopping stay done.
    /// </summary>
    public abstract class ClassroomActionDialogViewModel : DialogViewModel
    {
        private static readonly ILogger _logger = Log.ForContext<ClassroomActionDialogViewModel>();

        // Enough to be quick without hitting Google's limits
        private const int MaxConcurrentActions = 5;

        private enum Stage
        {
            Confirming,
            Running,
            Finished
        }

        private readonly AsyncRelayCommand _runCommand;
        private readonly RelayCommand _stopCommand;
        private readonly ICommand _doneCommand;

        private CancellationTokenSource? _runCancellation;
        private bool _wasStopped;
        private int _succeededCount;

        protected IReadOnlyList<ClassroomModel> Classrooms { get; }

        public ObservableCollection<ActionFailure> Failures { get; } = new();

        /// <summary>
        /// What's shown on the confirm page.
        /// </summary>
        public string Message
        {
            get => Get(string.Empty);
            protected set => Set(value);
        }

        /// <summary>
        /// The confirm button's text, e.g. "Archive".
        /// </summary>
        public string ActionText
        {
            get => Get(string.Empty);
            protected set
            {
                if (Set(value))
                {
                    OnPropertyChanged(nameof(ConfirmButtonText));
                }
            }
        }

        public bool IsConfirming => CurrentStage == Stage.Confirming;
        public bool IsRunning => CurrentStage == Stage.Running;
        public bool IsFinished => CurrentStage == Stage.Finished;

        public int TotalCount => Classrooms.Count;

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
                string resultText = GetResultText(_succeededCount);

                if (_wasStopped)
                {
                    return string.Format(Strings.ClassroomAction_Stopped, CompletedCount, TotalCount) + " " + resultText;
                }

                return resultText;
            }
        }

        public bool HasFailures => Failures.Count > 0;

        public string FailuresHeading => GetFailuresHeading(Failures.Count);

        // The dialog's two buttons do different things on each page
        public string? CancelButtonText => IsRunning ? Strings.ClassroomAction_Stop : Strings.Dialog_Cancel;
        public ICommand? CancelButtonCommand => IsFinished ? null : (IsRunning ? _stopCommand : CancelCommand);
        public string ConfirmButtonText => IsFinished ? Strings.ClassroomAction_Done : ActionText;
        public ICommand? ConfirmButtonCommand => IsRunning ? null : (IsFinished ? _doneCommand : _runCommand);

        private Stage CurrentStage
        {
            get => Get(Stage.Confirming);
            set
            {
                if (Set(value))
                {
                    OnPropertyChanged(nameof(IsConfirming));
                    OnPropertyChanged(nameof(IsRunning));
                    OnPropertyChanged(nameof(IsFinished));
                    OnPropertyChanged(nameof(CancelButtonText));
                    OnPropertyChanged(nameof(CancelButtonCommand));
                    OnPropertyChanged(nameof(ConfirmButtonText));
                    OnPropertyChanged(nameof(ConfirmButtonCommand));
                }
            }
        }

        protected ClassroomActionDialogViewModel(DialogNavigationStore dialogNavigationStore, IReadOnlyList<ClassroomModel> classrooms)
            : base(dialogNavigationStore)
        {
            Classrooms = classrooms;

            _runCommand = new AsyncRelayCommand(RunAsync, CanRun);
            _stopCommand = new RelayCommand(() => _runCancellation?.Cancel());
            _doneCommand = new RelayCommand(Close);
        }

        public override void Dispose()
        {
            // Closing the dialog part way through stops what's left
            _runCancellation?.Cancel();
            base.Dispose();
        }

        /// <summary>
        /// Throw a ClassConsoleException if it fails, the message is shown in the results.
        /// </summary>
        protected abstract Task ActionAsync(ClassroomModel classroom, CancellationToken cancellationToken);

        /// <summary>
        /// e.g. "Archived 12 classrooms."
        /// </summary>
        protected abstract string GetResultText(int succeededCount);

        /// <summary>
        /// e.g. "2 classrooms couldn't be archived".
        /// </summary>
        protected abstract string GetFailuresHeading(int failedCount);

        protected virtual bool CanRun() => true;

        protected void RaiseCanRunChanged() => _runCommand.RaiseCanExecuteChanged();

        private async Task RunAsync()
        {
            _runCancellation = new CancellationTokenSource();
            CurrentStage = Stage.Running;
            IsBusy = true;

            try
            {
                using (SemaphoreService semaphore = new(MaxConcurrentActions))
                {
                    await semaphore.RunAsync(Classrooms, RunOneAsync, _runCancellation.Token);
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

            _logger.Information("{Action} finished: {Succeeded} worked, {Failed} failed, stopped early: {WasStopped}", GetType().Name, _succeededCount, Failures.Count, _wasStopped);

            // Nothing to report if everything worked, the list already shows the changes.
            // Checks the cancellation too, as closing the dialog part way through cancels it and it mustn't close a different dialog.
            if (Failures.Count == 0 && _runCancellation.IsCancellationRequested == false)
            {
                Close();
                return;
            }

            OnPropertyChanged(nameof(ResultText));
            OnPropertyChanged(nameof(HasFailures));
            OnPropertyChanged(nameof(FailuresHeading));
            CurrentStage = Stage.Finished;
        }

        private async Task RunOneAsync(ClassroomModel classroom)
        {
            try
            {
                await ActionAsync(classroom, _runCancellation!.Token);
                _succeededCount++;
            }
            catch (ClassConsoleException ex)
            {
                _logger.Warning(ex, "{Action} failed for classroom {ClassroomId}", GetType().Name, classroom.Id);
                Failures.Add(new ActionFailure(classroom, ex.Message));
            }

            CompletedCount++;
        }
    }
}
