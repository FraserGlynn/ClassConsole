using ClassConsole.Commands;
using ClassConsole.Resources;
using ClassConsole.Services.Settings;
using ClassConsole.Services.Updates;
using Serilog;
using System;
using System.IO;
using System.Windows.Input;

namespace ClassConsole.ViewModels.Dialogs
{
    /// <summary>
    /// The Updates tab in Settings. Everything here applies straight away, so there's nothing to save.
    /// </summary>
    public class UpdatesSettingsViewModel : BaseViewModel
    {
        private static readonly ILogger _logger = Log.ForContext<UpdatesSettingsViewModel>();

        private readonly ISettingsService _settingsService;
        private readonly IUpdateService _updateService;

        public string VersionText { get; } = string.Format(Strings.Updates_Version, AppVersion.Display);

        public string? StatusText
        {
            get
            {
                switch (_updateService.Status)
                {
                    case UpdateStatus.Checking:
                        return Strings.Updates_Checking;
                    case UpdateStatus.UpToDate:
                        return string.Format(Strings.Updates_UpToDate, _updateService.LastChecked?.ToLocalTime().ToString("t"));
                    case UpdateStatus.Available:
                        return string.Format(Strings.Updates_Available, _updateService.AvailableVersion);
                    case UpdateStatus.Downloading:
                        return Strings.Updates_Downloading;
                    case UpdateStatus.ReadyToRestart:
                        return string.Format(Strings.Updates_ReadyToRestart, _updateService.AvailableVersion);
                    case UpdateStatus.Unavailable:
                        return _updateService.Message;
                    default:
                        return null;
                }
            }
        }

        // Unavailable has its reason in StatusText instead, as it isn't an error
        public string? ErrorText
        {
            get
            {
                if (_updateService.Status == UpdateStatus.Unavailable)
                {
                    return null;
                }

                return _updateService.Message;
            }
        }

        public bool IsDownloading => _updateService.Status == UpdateStatus.Downloading;
        public int DownloadProgress => _updateService.DownloadProgress;

        public bool CanUpdate => _updateService.Status != UpdateStatus.Unavailable;

        public bool ShowCheckButton
        {
            get
            {
                return _updateService.Status == UpdateStatus.NotChecked
                    || _updateService.Status == UpdateStatus.Checking
                    || _updateService.Status == UpdateStatus.UpToDate
                    || _updateService.Status == UpdateStatus.Failed;
            }
        }

        public bool ShowDownloadButton => _updateService.Status == UpdateStatus.Available;
        public bool ShowRestartButton => _updateService.Status == UpdateStatus.ReadyToRestart;

        public Uri ReleaseNotesUri => new(_updateService.ReleaseNotesUrl);

        public bool CheckAutomatically
        {
            get => Get<bool>();
            set
            {
                if (Set(value))
                {
                    SaveCheckAutomatically();
                }
            }
        }

        public string? SettingErrorMessage
        {
            get => Get<string?>();
            private set => Set(value);
        }

        public ICommand CheckForUpdatesCommand { get; }
        public ICommand DownloadCommand { get; }
        public ICommand RestartCommand { get; }

        public UpdatesSettingsViewModel(ISettingsService settingsService, IUpdateService updateService)
        {
            _settingsService = settingsService;
            _updateService = updateService;

            CheckForUpdatesCommand = new AsyncRelayCommand(_updateService.CheckForUpdatesAsync);
            DownloadCommand = new AsyncRelayCommand(_updateService.DownloadUpdateAsync);
            RestartCommand = new RelayCommand(_updateService.RestartToUpdate);

            // Set directly so opening Settings doesn't save it again
            Set(_settingsService.Current.CheckForUpdatesAutomatically, nameof(CheckAutomatically));

            _updateService.StatusChanged += UpdateService_StatusChanged;
        }

        public override void Dispose()
        {
            _updateService.StatusChanged -= UpdateService_StatusChanged;
            base.Dispose();
        }

        private void SaveCheckAutomatically()
        {
            SettingErrorMessage = null;

            try
            {
                _settingsService.Update(settings => settings.CheckForUpdatesAutomatically = CheckAutomatically);
            }
            catch (Exception ex) when (ex is ClassConsoleException || ex is IOException || ex is UnauthorizedAccessException)
            {
                _logger.Error(ex, "Couldn't save the automatic update setting");
                SettingErrorMessage = ex.Message;
            }
        }

        private void UpdateService_StatusChanged(object? sender, EventArgs e)
        {
            OnPropertyChanged(nameof(StatusText));
            OnPropertyChanged(nameof(ErrorText));
            OnPropertyChanged(nameof(IsDownloading));
            OnPropertyChanged(nameof(DownloadProgress));
            OnPropertyChanged(nameof(ShowCheckButton));
            OnPropertyChanged(nameof(ShowDownloadButton));
            OnPropertyChanged(nameof(ShowRestartButton));
            OnPropertyChanged(nameof(ReleaseNotesUri));
        }
    }
}
