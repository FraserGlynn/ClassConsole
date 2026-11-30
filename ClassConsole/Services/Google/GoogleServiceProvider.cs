using ClassConsole.Resources;
using ClassConsole.Services.Settings;
using Google.Apis.Admin.Directory.directory_v1;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Classroom.v1;
using Google.Apis.Http;
using Google.Apis.Services;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace ClassConsole.Services.Google
{
    /// <summary>
    /// Builds the Google clients from the saved settings, and rebuilds them when the connection details change.
    /// </summary>
    public class GoogleServiceProvider : IDisposable
    {
        private const string ApplicationName = "ClassConsole";

        private readonly ISettingsService _settingsService;
        private readonly IGoogleRequestPolicy _requestPolicy;
        private readonly object _lock = new();

        private ConnectionDetails _connectionDetails;
        private ClassroomService? _classroomService;
        private DirectoryService? _directoryService;

        public event EventHandler? ConnectionChanged;

        public bool HasCredentials => _settingsService.Current.HasCredentials;

        public string AdminEmail => _settingsService.Current.AdminEmail;

        public GoogleServiceProvider(ISettingsService settingsService, IGoogleRequestPolicy requestPolicy)
        {
            _settingsService = settingsService;
            _requestPolicy = requestPolicy;

            _connectionDetails = ReadConnectionDetails();
            _settingsService.SettingsChanged += SettingsService_SettingsChanged;
        }

        public ClassroomService GetClassroomService()
        {
            CreateServicesIfNeeded();
            return _classroomService!;
        }

        public DirectoryService GetDirectoryService()
        {
            CreateServicesIfNeeded();
            return _directoryService!;
        }

        /// <summary>
        /// Checks the details work without saving them. Classroom and Directory are checked separately,
        /// so the message says which one isn't set up.
        /// </summary>
        public async Task TestConnectionAsync(string adminEmail, string serviceAccountEmail, string privateKey, CancellationToken cancellationToken)
        {
            ConnectionDetails connectionDetails = new(adminEmail, serviceAccountEmail, privateKey);
            string? classroomProblem = null;
            string? directoryProblem = null;

            using (ClassroomService classroomService = new(CreateInitializer(connectionDetails, GoogleScopes.Classroom)))
            {
                ConfigureRetries(classroomService);

                try
                {
                    CoursesResource.ListRequest listRequest = classroomService.Courses.List();
                    listRequest.PageSize = 1;
                    await listRequest.ExecuteAsync(cancellationToken);
                }
                catch (Exception ex) when (cancellationToken.IsCancellationRequested == false)
                {
                    classroomProblem = GoogleErrors.ToClassConsoleException(ex, adminEmail, GoogleScopes.Classroom).Message;
                }
            }

            using (DirectoryService directoryService = new(CreateInitializer(connectionDetails, GoogleScopes.Directory)))
            {
                ConfigureRetries(directoryService);

                try
                {
                    await directoryService.Users.Get(adminEmail).ExecuteAsync(cancellationToken);
                }
                catch (Exception ex) when (cancellationToken.IsCancellationRequested == false)
                {
                    directoryProblem = GoogleErrors.ToClassConsoleException(ex, adminEmail, GoogleScopes.Directory).Message;
                }
            }

            // e.g. a bad key fails both the same way, so there's no need to say it twice
            if (classroomProblem != null && classroomProblem == directoryProblem)
            {
                throw new ClassConsoleException(classroomProblem);
            }

            List<string> problems = new();
            if (classroomProblem != null)
            {
                problems.Add(string.Format(Strings.Settings_ClassroomTestFailed, classroomProblem));
            }

            if (directoryProblem != null)
            {
                problems.Add(string.Format(Strings.Settings_DirectoryTestFailed, directoryProblem));
            }

            if (problems.Count > 0)
            {
                throw new ClassConsoleException(string.Join(Environment.NewLine + Environment.NewLine, problems));
            }
        }

        public void Dispose()
        {
            _settingsService.SettingsChanged -= SettingsService_SettingsChanged;
            DisposeServices();
        }

        private void SettingsService_SettingsChanged(object? sender, EventArgs e)
        {
            ConnectionDetails newConnectionDetails = ReadConnectionDetails();
            if (newConnectionDetails == _connectionDetails)
            {
                return;
            }

            lock (_lock)
            {
                _connectionDetails = newConnectionDetails;
                DisposeServices();
            }

            ConnectionChanged?.Invoke(this, EventArgs.Empty);
        }

        private ConnectionDetails ReadConnectionDetails()
        {
            IUserSettings settings = _settingsService.Current;
            return new ConnectionDetails(settings.AdminEmail, settings.ServiceAccountEmail, settings.PrivateKey);
        }

        private void CreateServicesIfNeeded()
        {
            lock (_lock)
            {
                if (_classroomService != null && _directoryService != null)
                {
                    return;
                }

                if (HasCredentials == false)
                {
                    throw new ClassConsoleException(Strings.GoogleError_NotConnected);
                }

                _classroomService = new ClassroomService(CreateInitializer(_connectionDetails, GoogleScopes.Classroom));
                _directoryService = new DirectoryService(CreateInitializer(_connectionDetails, GoogleScopes.Directory));
                ConfigureRetries(_classroomService);
                ConfigureRetries(_directoryService);
            }
        }

        private static BaseClientService.Initializer CreateInitializer(ConnectionDetails connectionDetails, string[] scopes)
        {
            ServiceAccountCredential credential;
            try
            {
                ServiceAccountCredential.Initializer credentialInitializer = new ServiceAccountCredential.Initializer(connectionDetails.ServiceAccountEmail)
                {
                    User = connectionDetails.AdminEmail,
                    Scopes = scopes
                }.FromPrivateKey(connectionDetails.PrivateKey);

                credential = new ServiceAccountCredential(credentialInitializer);
            }
            catch (Exception ex)
            {
                throw new ClassConsoleException(Strings.GoogleError_InvalidKey, ex);
            }

            return new BaseClientService.Initializer
            {
                ApplicationName = ApplicationName,
                HttpClientInitializer = credential,
                HttpClientTimeout = TimeSpan.FromMinutes(5),
                // Turned off as our own retry handler takes care of this
                DefaultExponentialBackOffPolicy = ExponentialBackOffPolicy.None
            };
        }

        private void ConfigureRetries(BaseClientService service)
        {
            GoogleRetryHandler retryHandler = new(_requestPolicy);

            ConfigurableMessageHandler messageHandler = service.HttpClient.MessageHandler;
            messageHandler.NumTries = _requestPolicy.MaxAttempts;
            messageHandler.AddUnsuccessfulResponseHandler(retryHandler);
            messageHandler.AddExceptionHandler(retryHandler);
        }

        private void DisposeServices()
        {
            _classroomService?.Dispose();
            _directoryService?.Dispose();
            _classroomService = null;
            _directoryService = null;
        }

        private record ConnectionDetails(string AdminEmail, string ServiceAccountEmail, string PrivateKey)
        {
            // Records print every property by default, which would put the private key in any log or message this ends up in
            public override string ToString() => ServiceAccountEmail + " acting as " + AdminEmail;
        }
    }
}
