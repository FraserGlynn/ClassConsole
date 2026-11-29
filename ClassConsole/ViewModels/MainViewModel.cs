using ClassConsole.Commands;
using ClassConsole.Services.Google;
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
        public bool ShowConnectPrompt => CanConnect == false && IsStyleGalleryOpen == false;
        public bool ShowClassroomList => CanConnect && IsStyleGalleryOpen == false;

        public bool IsStyleGalleryOpen
        {
            get => Get<bool>();
            set
            {
                if (Set(value))
                {
                    OnPropertyChanged(nameof(ShowConnectPrompt));
                    OnPropertyChanged(nameof(ShowClassroomList));
                }
            }
        }

#if DEBUG
        public bool IsDebugBuild => true;
#else
        public bool IsDebugBuild => false;
#endif

        public ICommand OpenSettingsCommand { get; }
        public ICommand CloseDialogCommand { get; }
        public ICommand ToggleStyleGalleryCommand { get; }

        public MainViewModel(IClassroomInteraction classroomInteraction, ClassroomsStore classroomsStore, ClassroomListViewModel classroomList, ClassroomFilterBarViewModel filterBar, SelectionBarViewModel selectionBar, DialogNavigationStore dialogNavigationStore, DialogFactory dialogFactory)
        {
            _classroomInteraction = classroomInteraction;
            _classroomsStore = classroomsStore;
            _dialogNavigationStore = dialogNavigationStore;
            _dialogFactory = dialogFactory;
            ClassroomList = classroomList;
            FilterBar = filterBar;
            SelectionBar = selectionBar;

            OpenSettingsCommand = new RelayCommand(OpenSettings);
            CloseDialogCommand = new RelayCommand(_dialogNavigationStore.Close);
            ToggleStyleGalleryCommand = new RelayCommand(() => IsStyleGalleryOpen = IsStyleGalleryOpen == false);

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
        }

        public override void Dispose()
        {
            _dialogNavigationStore.CurrentDialogChanged -= DialogNavigationStore_CurrentDialogChanged;
            _classroomInteraction.ConnectionChanged -= ClassroomInteraction_ConnectionChanged;
            ClassroomList.ClassroomOpened -= ClassroomList_ClassroomOpened;
            CloseDetails();
            base.Dispose();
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
        }

        private void ClassroomInteraction_ConnectionChanged(object? sender, EventArgs e)
        {
            OnPropertyChanged(nameof(CanConnect));
            OnPropertyChanged(nameof(ShowConnectPrompt));
            OnPropertyChanged(nameof(ShowClassroomList));
        }
    }
}
