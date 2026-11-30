using ClassConsole.Commands;
using ClassConsole.Resources;
using ClassConsole.Services.Updates;
using ClassConsole.Stores;
using System;
using System.Threading.Tasks;
using System.Windows.Input;

namespace ClassConsole.ViewModels.Dialogs
{
    /// <summary>
    /// Shown at startup when there's a new version. Later downloads it quietly so it's installed when ClassConsole closes.
    /// </summary>
    public class UpdateAvailableDialogViewModel : DialogViewModel
    {
        private readonly IUpdateService _updateService;

        public string Message { get; }
        public string? ReleaseNotes { get; }
        public Uri ReleaseNotesUri { get; }

        public bool IsDownloading => _updateService.Status == UpdateStatus.Downloading;
        public int DownloadProgress => _updateService.DownloadProgress;

        // Only set if downloading fails, as otherwise ClassConsole restarts
        public string? ErrorMessage
        {
            get => Get<string?>();
            private set => Set(value);
        }

        public ICommand UpdateNowCommand { get; }

        public UpdateAvailableDialogViewModel(DialogNavigationStore dialogNavigationStore, IUpdateService updateService)
            : base(dialogNavigationStore)
        {
            _updateService = updateService;

            Title = Strings.UpdateDialog_Title;
            Message = string.Format(Strings.UpdateDialog_Message, _updateService.AvailableVersion, AppVersion.Display);
            ReleaseNotes = _updateService.ReleaseNotes;
            ReleaseNotesUri = new Uri(_updateService.ReleaseNotesUrl);

            UpdateNowCommand = new AsyncRelayCommand(UpdateNowAsync);

            _updateService.StatusChanged += UpdateService_StatusChanged;
        }

        public override void Dispose()
        {
            _updateService.StatusChanged -= UpdateService_StatusChanged;

            // Covers Later, and the dialog being closed while it's still downloading, which carries on regardless
            if (_updateService.Status == UpdateStatus.Available)
            {
                _ = _updateService.DownloadUpdateAsync();
            }

            base.Dispose();
        }

        private async Task UpdateNowAsync()
        {
            // The dialog's own busy bar isn't used, as the download has a progress bar of its own
            ErrorMessage = null;
            await _updateService.DownloadUpdateAsync();

            if (_updateService.Status == UpdateStatus.ReadyToRestart)
            {
                _updateService.RestartToUpdate();
            }
            else
            {
                ErrorMessage = _updateService.Message;
            }
        }

        private void UpdateService_StatusChanged(object? sender, EventArgs e)
        {
            OnPropertyChanged(nameof(IsDownloading));
            OnPropertyChanged(nameof(DownloadProgress));
        }
    }
}
