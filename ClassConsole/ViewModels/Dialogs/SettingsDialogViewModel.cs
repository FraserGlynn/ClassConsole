using Avalonia.Threading;
using ClassConsole.Models;
using ClassConsole.Resources;
using ClassConsole.Services;
using ClassConsole.Services.Google;
using ClassConsole.Services.Settings;
using ClassConsole.Services.Updates;
using ClassConsole.Stores;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Serilog;
using System;
using System.IO;
using System.Net.Mail;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;

namespace ClassConsole.ViewModels.Dialogs
{
    public partial class SettingsDialogViewModel : DialogViewModel
    {
        private static readonly ILogger _logger = Log.ForContext<SettingsDialogViewModel>();

        private readonly ISettingsService _settingsService;
        private readonly GoogleServiceProvider _googleServiceProvider;
        private readonly IFileDialogService _fileDialogService;

        private CancellationTokenSource? _testCancellation;

        // The saved key, or one read from a key file. Never shown.
        private string _privateKey;

        [ObservableProperty]
        public partial string AdminEmail { get; set; } = string.Empty;

        // Shown on the fields themselves. Each one clears as soon as its field is changed.
        [ObservableProperty]
        public partial string? AdminEmailError { get; private set; }

        [ObservableProperty]
        public partial string? ServiceAccountEmailError { get; private set; }

        [ObservableProperty]
        public partial string? PrivateKeyError { get; private set; }

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(KeyFileSummary))]
        public partial string ServiceAccountEmail { get; set; } = string.Empty;

        /// <summary>
        /// Which half of the segmented button is picked: a key file, or typing the details in.
        /// </summary>
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsKeyFileEntry))]
        public partial bool IsManualEntry { get; set; }

        // Only acts on being ticked, the other button being unticked is handled by IsManualEntry
        public bool IsKeyFileEntry
        {
            get
            {
                return IsManualEntry == false;
            }
            set
            {
                if (value)
                {
                    IsManualEntry = false;
                }
            }
        }

        /// <summary>
        /// What's been pasted into the private key box. Left empty, the saved key is kept.
        /// </summary>
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(PrivateKeyHelp))]
        public partial string PrivateKeyText { get; set; } = string.Empty;

        public string PrivateKeyHelp
        {
            get
            {
                if (string.IsNullOrWhiteSpace(PrivateKeyText) && string.IsNullOrWhiteSpace(_privateKey) == false)
                {
                    return Strings.Settings_PrivateKeySaved;
                }

                return Strings.Settings_PrivateKeyHelp;
            }
        }

        public string KeyFileSummary
        {
            get
            {
                if (string.IsNullOrEmpty(ServiceAccountEmail))
                {
                    return Strings.Settings_NoKeyFile;
                }

                return string.Format(Strings.Settings_ServiceAccount, ServiceAccountEmail);
            }
        }

        [ObservableProperty]
        public partial string? InfoMessage { get; private set; }

        [ObservableProperty]
        public partial string? ErrorMessage { get; private set; }

        /// <summary>
        /// 0 is the Google connection tab, 1 is the Appearance tab and 2 is the Updates tab.
        /// </summary>
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsConnectionTabSelected), nameof(IsAppearanceTabSelected), nameof(IsUpdatesTabSelected))]
        [NotifyPropertyChangedFor(nameof(CancelText), nameof(ConfirmCommand))]
        public partial int SelectedTabIndex { get; set; }

        public bool IsConnectionTabSelected => SelectedTabIndex == 0;
        public bool IsAppearanceTabSelected => SelectedTabIndex == 1;
        public bool IsUpdatesTabSelected => SelectedTabIndex == 2;

        // Only the connection tab needs saving, the others apply straight away so they only have Close.
        // Close still discards any unsaved connection changes, the same as Cancel.
        public string CancelText => IsConnectionTabSelected ? Strings.Dialog_Cancel : Strings.Dialog_Close;
        public ICommand? ConfirmCommand => IsConnectionTabSelected ? SaveCommand : null;

        public UpdatesSettingsViewModel Updates { get; }

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsSystemTheme), nameof(IsLightTheme), nameof(IsDarkTheme))]
        public partial AppTheme Theme { get; set; }

        // Each of these only acts on being ticked, the others being unticked is handled by Theme
        public bool IsLightTheme
        {
            get
            {
                return Theme == AppTheme.Light;
            }
            set
            {
                if (value)
                {
                    Theme = AppTheme.Light;
                }
            }
        }

        public bool IsDarkTheme
        {
            get
            {
                return Theme == AppTheme.Dark;
            }
            set
            {
                if (value)
                {
                    Theme = AppTheme.Dark;
                }
            }
        }

        public bool IsSystemTheme
        {
            get
            {
                return Theme == AppTheme.System;
            }
            set
            {
                if (value)
                {
                    Theme = AppTheme.System;
                }
            }
        }

        // Kept apart from ErrorMessage, which is on the other tab
        [ObservableProperty]
        public partial string? ThemeErrorMessage { get; private set; }

        public SettingsDialogViewModel(DialogNavigationStore dialogNavigationStore, ISettingsService settingsService, GoogleServiceProvider googleServiceProvider, IFileDialogService fileDialogService, IUpdateService updateService)
            : base(dialogNavigationStore)
        {
            _settingsService = settingsService;
            _googleServiceProvider = googleServiceProvider;
            _fileDialogService = fileDialogService;

            Title = Strings.Settings_Title;
            Updates = new UpdatesSettingsViewModel(settingsService, updateService);

            IUserSettings settings = _settingsService.Current;
            _privateKey = settings.PrivateKey;
            AdminEmail = settings.AdminEmail;
            ServiceAccountEmail = settings.ServiceAccountEmail;
            Theme = settings.Theme;
        }

        public override void Dispose()
        {
            _testCancellation?.Cancel();
            Updates.Dispose();
            base.Dispose();
        }

        partial void OnAdminEmailChanged(string value)
        {
            AdminEmailError = null;
            DetailsChanged();
        }

        partial void OnServiceAccountEmailChanged(string value)
        {
            ServiceAccountEmailError = null;
            DetailsChanged();
        }

        partial void OnIsManualEntryChanged(bool value)
        {
            ServiceAccountEmailError = null;
            PrivateKeyError = null;
            DetailsChanged();
        }

        partial void OnPrivateKeyTextChanged(string value)
        {
            PrivateKeyError = null;
            ReadPastedKeyFile();
            DetailsChanged();
        }

        partial void OnThemeChanged(AppTheme value) => SaveTheme();

        [RelayCommand]
        private async Task ChooseKeyFileAsync()
        {
            string? json;
            try
            {
                json = await _fileDialogService.OpenTextFileAsync(Strings.Settings_KeyFileDialogTitle, Strings.Settings_KeyFileType, "*.json");
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                _logger.Warning(ex, "Couldn't read the key file");
                ErrorMessage = Strings.Settings_Error_KeyFileUnreadable;
                return;
            }

            if (json == null)
            {
                return;
            }

            ServiceAccountKey? key = ServiceAccountKey.TryRead(json);
            if (key == null)
            {
                ErrorMessage = Strings.Settings_Error_KeyFileUnreadable;
                return;
            }

            _privateKey = key.PrivateKey;
            PrivateKeyText = string.Empty;
            ServiceAccountEmail = key.ClientEmail;
            OnPropertyChanged(nameof(PrivateKeyHelp));
        }

        // If the whole key file was pasted in, both boxes are filled in from it
        private void ReadPastedKeyFile()
        {
            if (PrivateKeyText.TrimStart().StartsWith('{') == false)
            {
                return;
            }

            ServiceAccountKey? key = ServiceAccountKey.TryRead(PrivateKeyText);
            if (key == null)
            {
                return;
            }

            ServiceAccountEmail = key.ClientEmail;

            // The text box ignores changes made while it's still updating us, so this waits until it's finished
            Dispatcher.UIThread.Post(() => PrivateKeyText = key.PrivateKey);
        }

        [RelayCommand(CanExecute = nameof(HasAllDetails))]
        private async Task TestConnectionAsync()
        {
            string? privateKey = CheckDetails();
            if (privateKey == null)
            {
                return;
            }

            _testCancellation = new CancellationTokenSource();
            SetBusy(true);
            ErrorMessage = null;
            InfoMessage = Strings.Settings_Testing;

            try
            {
                await _googleServiceProvider.TestConnectionAsync(AdminEmail.Trim(), ServiceAccountEmail.Trim(), privateKey, _testCancellation.Token);
                InfoMessage = Strings.Settings_TestSucceeded;
            }
            catch (OperationCanceledException)
            {
                InfoMessage = null;
            }
            catch (ClassConsoleException ex)
            {
                _logger.Warning(ex, "Connection test failed");
                InfoMessage = null;
                ErrorMessage = ex.Message;
            }
            finally
            {
                SetBusy(false);
            }
        }

        [RelayCommand(CanExecute = nameof(CanSave))]
        private void Save()
        {
            string? privateKey = CheckDetails();
            if (privateKey == null)
            {
                return;
            }

            try
            {
                _settingsService.Update(settings =>
                {
                    settings.AdminEmail = AdminEmail.Trim();
                    settings.ServiceAccountEmail = ServiceAccountEmail.Trim();
                    settings.PrivateKey = privateKey;
                });

                Close();
            }
            catch (Exception ex) when (ex is ClassConsoleException || ex is IOException || ex is UnauthorizedAccessException)
            {
                _logger.Error(ex, "Couldn't save settings");
                ErrorMessage = ex.Message;
            }
        }

        private void SaveTheme()
        {
            ThemeErrorMessage = null;

            try
            {
                _settingsService.Update(settings => settings.Theme = Theme);
            }
            catch (Exception ex) when (ex is ClassConsoleException || ex is IOException || ex is UnauthorizedAccessException)
            {
                _logger.Error(ex, "Couldn't save the theme");
                ThemeErrorMessage = ex.Message;
            }
        }

        /// <summary>
        /// Shows what's wrong on each field and returns null if the details can't be used, otherwise returns the private key to use.
        /// </summary>
        private string? CheckDetails()
        {
            ErrorMessage = null;
            AdminEmailError = null;
            ServiceAccountEmailError = null;
            PrivateKeyError = null;

            if (IsEmailValid(AdminEmail) == false)
            {
                AdminEmailError = Strings.Settings_Error_AdminEmailInvalid;
            }

            if (IsEmailValid(ServiceAccountEmail) == false)
            {
                // There's no field to show it on when it came from a key file
                if (IsManualEntry)
                {
                    ServiceAccountEmailError = Strings.Settings_Error_ServiceAccountEmailInvalid;
                }
                else
                {
                    ErrorMessage = Strings.Settings_Error_KeyFileUnreadable;
                }
            }

            string? privateKey = _privateKey;
            if (UsesPastedKey())
            {
                privateKey = ServiceAccountKey.TryReadPrivateKey(PrivateKeyText);
                if (privateKey == null)
                {
                    PrivateKeyError = Strings.Settings_Error_PrivateKeyInvalid;
                }
            }

            if (AdminEmailError != null || ServiceAccountEmailError != null || PrivateKeyError != null || ErrorMessage != null)
            {
                return null;
            }

            return privateKey;
        }

        private bool HasAllDetails()
        {
            bool hasPrivateKey = UsesPastedKey() || string.IsNullOrWhiteSpace(_privateKey) == false;

            return string.IsNullOrWhiteSpace(AdminEmail) == false
                && string.IsNullOrWhiteSpace(ServiceAccountEmail) == false
                && hasPrivateKey;
        }

        private bool CanSave() => HasAllDetails() && IsBusy == false;

        private bool UsesPastedKey() => IsManualEntry && string.IsNullOrWhiteSpace(PrivateKeyText) == false;

        private static bool IsEmailValid(string email) => MailAddress.TryCreate(email.Trim(), out MailAddress? _);

        // Anything the last test said no longer applies once the details change
        private void DetailsChanged()
        {
            InfoMessage = null;
            ErrorMessage = null;
            TestConnectionCommand.NotifyCanExecuteChanged();
            SaveCommand.NotifyCanExecuteChanged();
        }

        private void SetBusy(bool isBusy)
        {
            IsBusy = isBusy;
            SaveCommand.NotifyCanExecuteChanged();
        }
    }
}
