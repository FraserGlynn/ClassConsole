using ClassConsole.Commands;
using ClassConsole.Services.Google;
using ClassConsole.Services.Settings;
using ClassConsole.Services.Updates;
using ClassConsole.Stores;
using ClassConsole.ViewModels.Dialogs;
using ClassConsole.ViewModels.Filtering;
using System;
using System.Threading.Tasks;
using System.Windows.Input;

namespace ClassConsole.ViewModels
{
    public class MainViewModel : BaseViewModel
    {
        private readonly IClassroomInteraction _classroomInteraction;
        private readonly ClassroomsStore _classroomsStore;
        private readonly DialogNavigationStore _dialogNavigationStore;
        private readonly DialogFactory _dialogFactory;
        private readonly ISettingsService _settingsService;
        private readonly IUpdateService _updateService;

        // Set when an update is found while a dialog is open, so the prompt waits until it's closed
        private bool _isUpdatePromptWaiting;

        public ClassroomListViewModel ClassroomList { get; }
        public ClassroomFilterBarViewModel FilterBar { get; }
        public SelectionBarViewModel SelectionBar { get; }

        /// <summary>
        /// The side sheet, null when it's closed.
        /// </summary>
        public ClassroomDetailsViewModel? Details
        {
            get => Get<ClassroomDetailsViewModel?>();
            private set => Set(value);
        }

        public DialogViewModel? CurrentDialog => _dialogNavigationStore.CurrentDialog;
        public bool IsDialogOpen => _dialogNavigationStore.IsOpen;

        public bool CanConnect => _classroomInteraction.CanConnect;
        public bool ShowConnectPrompt => CanConnect == false;
        public bool ShowClassroomList => CanConnect;

        public ICommand OpenSettingsCommand { get; }
        public ICommand CloseDialogCommand { get; }

        public MainViewModel(IClassroomInteraction classroomInteraction, ClassroomsStore classroomsStore, ClassroomListViewModel classroomList, ClassroomFilterBarViewModel filterBar, SelectionBarViewModel selectionBar, DialogNavigationStore dialogNavigationStore, DialogFactory dialogFactory, ISettingsService settingsService, IUpdateService updateService)
        {
            _classroomInteraction = classroomInteraction;
            _classroomsStore = classroomsStore;
            _dialogNavigationStore = dialogNavigationStore;
            _dialogFactory = dialogFactory;
            _settingsService = settingsService;
            _updateService = updateService;
            ClassroomList = classroomList;
            FilterBar = filterBar;
            SelectionBar = selectionBar;

            OpenSettingsCommand = new RelayCommand(OpenSettings);
            CloseDialogCommand = new RelayCommand(_dialogNavigationStore.Close);

            _dialogNavigationStore.CurrentDialogChanged += DialogNavigationStore_CurrentDialogChanged;
            _classroomInteraction.ConnectionChanged += ClassroomInteraction_ConnectionChanged;
            ClassroomList.ClassroomOpened += ClassroomList_ClassroomOpened;
        }

        /// <summary>
        /// Called once the window is showing.
        /// </summary>
        public async Task StartAsync()
        {
            if (CanConnect)
            {
                await ClassroomList.LoadCommand.ExecuteAsync();
            }

            // After the classrooms so it never slows them down
            if (_settingsService.Current.CheckForUpdatesAutomatically)
            {
                await _updateService.CheckForUpdatesAsync();
                if (_updateService.Status == UpdateStatus.Available)
                {
                    _isUpdatePromptWaiting = true;
                    ShowUpdatePrompt();
                }
            }
        }

        public override void Dispose()
        {
            _dialogNavigationStore.CurrentDialogChanged -= DialogNavigationStore_CurrentDialogChanged;
            _classroomInteraction.ConnectionChanged -= ClassroomInteraction_ConnectionChanged;
            ClassroomList.ClassroomOpened -= ClassroomList_ClassroomOpened;
            CloseDetails();
            base.Dispose();
        }

        // Never interrupts another dialog, e.g. one that's part way through deleting classrooms
        private void ShowUpdatePrompt()
        {
            if (_isUpdatePromptWaiting == false || _dialogNavigationStore.IsOpen)
            {
                return;
            }

            _isUpdatePromptWaiting = false;

            // It may have been downloaded from Settings in the meantime
            if (_updateService.Status == UpdateStatus.Available)
            {
                _dialogNavigationStore.Open(_dialogFactory.CreateUpdateAvailableDialog());
            }
        }

        private void OpenSettings() => _dialogNavigationStore.Open(_dialogFactory.CreateSettingsDialog());

        private void ClassroomList_ClassroomOpened(object? sender, ClassroomEventArgs e)
        {
            if (Details?.Classroom == e.Classroom)
            {
                return;
            }

            Details?.Dispose();
            Details = new ClassroomDetailsViewModel(e.Classroom, _classroomsStore, _classroomInteraction, _dialogNavigationStore, _dialogFactory, CloseDetails);
            ClassroomList.OpenClassroom = e.Classroom;
        }

        private void CloseDetails()
        {
            Details?.Dispose();
            Details = null;
            ClassroomList.OpenClassroom = null;
        }

        private void DialogNavigationStore_CurrentDialogChanged(object? sender, EventArgs e)
        {
            OnPropertyChanged(nameof(CurrentDialog));
            OnPropertyChanged(nameof(IsDialogOpen));
            ShowUpdatePrompt();
        }

        private void ClassroomInteraction_ConnectionChanged(object? sender, EventArgs e)
        {
            OnPropertyChanged(nameof(CanConnect));
            OnPropertyChanged(nameof(ShowConnectPrompt));
            OnPropertyChanged(nameof(ShowClassroomList));
        }
    }
}
