using ClassConsole.Commands;
using ClassConsole.Resources;
using ClassConsole.Services;
using ClassConsole.Services.Google;
using ClassConsole.Services.Settings;
using ClassConsole.Stores;
using Serilog;
using System;
using System.IO;
using System.Net.Mail;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;

namespace ClassConsole.ViewModels.Dialogs
{
    public class SettingsDialogViewModel : DialogViewModel
    {
        private static readonly ILogger _logger = Log.ForContext<SettingsDialogViewModel>();

        private readonly ISettingsService _settingsService;
        private readonly GoogleServiceProvider _googleServiceProvider;
        private readonly IFileDialogService _fileDialogService;

        private readonly AsyncRelayCommand _testConnectionCommand;
        private readonly RelayCommand _saveCommand;

        private CancellationTokenSource? _testCancellation;
        private string _privateKey;

        public string AdminEmail
        {
            get => Get(string.Empty);
            set
            {
                if (Set(value))
                {
                    DetailsChanged();
                }
            }
        }

        public string ServiceAccountEmail
        {
            get => Get(string.Empty);
            private set
            {
                if (Set(value))
                {
                    OnPropertyChanged(nameof(KeyFileSummary));
                    DetailsChanged();
                }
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

        public string? InfoMessage
        {
            get => Get<string?>();
            private set => Set(value);
        }

        public string? ErrorMessage
        {
            get => Get<string?>();
            private set => Set(value);
        }

        public ICommand ChooseKeyFileCommand { get; }
        public ICommand TestConnectionCommand => _testConnectionCommand;
        public ICommand SaveCommand => _saveCommand;

        public SettingsDialogViewModel(DialogNavigationStore dialogNavigationStore, ISettingsService settingsService, GoogleServiceProvider googleServiceProvider, IFileDialogService fileDialogService)
            : base(dialogNavigationStore)
        {
            _settingsService = settingsService;
            _googleServiceProvider = googleServiceProvider;
            _fileDialogService = fileDialogService;

            Title = Strings.Settings_Title;

            ChooseKeyFileCommand = new AsyncRelayCommand(ChooseKeyFileAsync);
            _testConnectionCommand = new AsyncRelayCommand(TestConnectionAsync, HasAllDetails);
            _saveCommand = new RelayCommand(Save, () => HasAllDetails() && IsBusy == false);

            // Has to be after the commands are created as these update them
            IUserSettings settings = _settingsService.Current;
            _privateKey = settings.PrivateKey;
            AdminEmail = settings.AdminEmail;
            ServiceAccountEmail = settings.ServiceAccountEmail;
        }

        public override void Dispose()
        {
            _testCancellation?.Cancel();
            base.Dispose();
        }

        private async Task ChooseKeyFileAsync()
        {
            string? json = await _fileDialogService.OpenTextFileAsync(Strings.Settings_KeyFileDialogTitle, Strings.Settings_KeyFileType, "*.json");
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
            ServiceAccountEmail = key.ClientEmail;
        }

        private async Task TestConnectionAsync()
        {
            if (IsAdminEmailValid() == false)
            {
                ErrorMessage = Strings.Settings_Error_AdminEmailInvalid;
                return;
            }

            _testCancellation = new CancellationTokenSource();
            SetBusy(true);
            ErrorMessage = null;
            InfoMessage = Strings.Settings_Testing;

            try
            {
                await _googleServiceProvider.TestConnectionAsync(AdminEmail.Trim(), ServiceAccountEmail, _privateKey, _testCancellation.Token);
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

        private void Save()
        {
            if (IsAdminEmailValid() == false)
            {
                ErrorMessage = Strings.Settings_Error_AdminEmailInvalid;
                return;
            }

            try
            {
                _settingsService.Update(settings =>
                {
                    settings.AdminEmail = AdminEmail.Trim();
                    settings.ServiceAccountEmail = ServiceAccountEmail;
                    settings.PrivateKey = _privateKey;
                });

                Close();
            }
            catch (Exception ex) when (ex is ClassConsoleException || ex is IOException || ex is UnauthorizedAccessException)
            {
                _logger.Error(ex, "Couldn't save settings");
                ErrorMessage = ex.Message;
            }
        }

        private bool HasAllDetails()
        {
            return string.IsNullOrWhiteSpace(AdminEmail) == false
                && string.IsNullOrWhiteSpace(ServiceAccountEmail) == false
                && string.IsNullOrWhiteSpace(_privateKey) == false;
        }

        private bool IsAdminEmailValid() => MailAddress.TryCreate(AdminEmail.Trim(), out MailAddress? _);

        // Anything the last test said no longer applies once the details change
        private void DetailsChanged()
        {
            InfoMessage = null;
            ErrorMessage = null;
            _testConnectionCommand.RaiseCanExecuteChanged();
            _saveCommand.RaiseCanExecuteChanged();
        }

        private void SetBusy(bool isBusy)
        {
            IsBusy = isBusy;
            _saveCommand.RaiseCanExecuteChanged();
        }
    }
}
