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
        private readonly DialogNavigationStore _dialogNavigationStore;
        private readonly DialogFactory _dialogFactory;

        public ClassroomListViewModel ClassroomList { get; }
        public ClassroomFilterBarViewModel FilterBar { get; }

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

        public MainViewModel(IClassroomInteraction classroomInteraction, ClassroomListViewModel classroomList, ClassroomFilterBarViewModel filterBar, DialogNavigationStore dialogNavigationStore, DialogFactory dialogFactory)
        {
            _classroomInteraction = classroomInteraction;
            _dialogNavigationStore = dialogNavigationStore;
            _dialogFactory = dialogFactory;
            ClassroomList = classroomList;
            FilterBar = filterBar;

            OpenSettingsCommand = new RelayCommand(OpenSettings);
            CloseDialogCommand = new RelayCommand(_dialogNavigationStore.Close);
            ToggleStyleGalleryCommand = new RelayCommand(() => IsStyleGalleryOpen = IsStyleGalleryOpen == false);

            _dialogNavigationStore.CurrentDialogChanged += DialogNavigationStore_CurrentDialogChanged;
            _classroomInteraction.ConnectionChanged += ClassroomInteraction_ConnectionChanged;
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
            base.Dispose();
        }

        private void OpenSettings() => _dialogNavigationStore.Open(_dialogFactory.CreateSettingsDialog());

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
