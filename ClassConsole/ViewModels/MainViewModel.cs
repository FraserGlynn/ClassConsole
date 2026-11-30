using ClassConsole.Services.Google;
using ClassConsole.Services.Settings;
using ClassConsole.Services.Updates;
using ClassConsole.Stores;
using ClassConsole.ViewModels.Dialogs;
using ClassConsole.ViewModels.Filtering;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.ComponentModel;
using System.Threading.Tasks;

namespace ClassConsole.ViewModels
{
    public partial class MainViewModel : ObservableObject, IDisposable
    {
        private readonly IClassroomInteraction _classroomInteraction;
        private readonly ClassroomsStore _classroomsStore;
        private readonly DialogNavigationStore _dialogNavigationStore;
        private readonly DialogFactory _dialogFactory;
        private readonly UserPhotoStore _userPhotoStore;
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
        [ObservableProperty]
        public partial ClassroomDetailsViewModel? Details { get; private set; }

        public DialogViewModel? CurrentDialog => _dialogNavigationStore.CurrentDialog;
        public bool IsDialogOpen => _dialogNavigationStore.IsOpen;

        public bool CanConnect => _classroomInteraction.CanConnect;
        public bool ShowConnectPrompt => CanConnect == false;
        public bool ShowClassroomList => CanConnect;

        public MainViewModel(IClassroomInteraction classroomInteraction, ClassroomsStore classroomsStore, ClassroomListViewModel classroomList, ClassroomFilterBarViewModel filterBar, SelectionBarViewModel selectionBar, DialogNavigationStore dialogNavigationStore, DialogFactory dialogFactory, UserPhotoStore userPhotoStore, ISettingsService settingsService, IUpdateService updateService)
        {
            _classroomInteraction = classroomInteraction;
            _classroomsStore = classroomsStore;
            _dialogNavigationStore = dialogNavigationStore;
            _dialogFactory = dialogFactory;
            _userPhotoStore = userPhotoStore;
            _settingsService = settingsService;
            _updateService = updateService;
            ClassroomList = classroomList;
            FilterBar = filterBar;
            SelectionBar = selectionBar;

            _dialogNavigationStore.CurrentDialogChanged += DialogNavigationStore_CurrentDialogChanged;
            _classroomInteraction.ConnectionChanged += ClassroomInteraction_ConnectionChanged;
            ClassroomList.ClassroomOpened += ClassroomList_ClassroomOpened;
            ClassroomList.PropertyChanged += ClassroomList_PropertyChanged;
        }

        /// <summary>
        /// Called once the window is showing.
        /// </summary>
        public async Task StartAsync()
        {
            if (CanConnect)
            {
                await ClassroomList.LoadCommand.ExecuteAsync(null);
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

        public void Dispose()
        {
            _dialogNavigationStore.CurrentDialogChanged -= DialogNavigationStore_CurrentDialogChanged;
            _classroomInteraction.ConnectionChanged -= ClassroomInteraction_ConnectionChanged;
            ClassroomList.ClassroomOpened -= ClassroomList_ClassroomOpened;
            ClassroomList.PropertyChanged -= ClassroomList_PropertyChanged;
            CloseDetails();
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

        [RelayCommand]
        private void OpenSettings() => _dialogNavigationStore.Open(_dialogFactory.CreateSettingsDialog());

        [RelayCommand]
        private void CloseDialog() => _dialogNavigationStore.Close();

        private void ClassroomList_ClassroomOpened(object? sender, ClassroomEventArgs e)
        {
            if (Details?.Classroom == e.Classroom)
            {
                return;
            }

            Details?.Dispose();
            Details = new ClassroomDetailsViewModel(e.Classroom, _classroomsStore, _classroomInteraction, _dialogNavigationStore, _dialogFactory, _userPhotoStore, CloseDetails);
            ClassroomList.OpenClassroom = e.Classroom;
        }

        // Closed as soon as a load starts, as the open classroom may not be in the new list
        private void ClassroomList_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(ClassroomListViewModel.IsLoading) && ClassroomList.IsLoading)
            {
                CloseDetails();
            }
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
