using ClassConsole.Models;
using ClassConsole.Services.Settings;
using System;
using System.IO;
using Xunit;

namespace ClassConsole.Tests.Services.Settings
{
    public class SettingsServiceTests : IDisposable
    {
        private const string PrivateKey = "-----BEGIN PRIVATE KEY-----\nABC123\n-----END PRIVATE KEY-----\n";

        private readonly string _folder = Path.Combine(Path.GetTempPath(), "ClassConsole.Tests", Guid.NewGuid().ToString());
        private readonly string _filePath;
        private readonly TestSecretStore _secretStore = new();

        public SettingsServiceTests()
        {
            _filePath = Path.Combine(_folder, "settings.json");
        }

        public void Dispose()
        {
            if (Directory.Exists(_folder))
            {
                Directory.Delete(_folder, recursive: true);
            }
        }

        [Fact]
        public void Constructor_NoFile_UsesTheDefaults()
        {
            SettingsService settingsService = new(_secretStore, _filePath);

            Assert.Equal(50, settingsService.Current.PageSize);
            Assert.Equal(new[] { ClassroomState.Active }, settingsService.Current.IncludedStates);
        }

        [Fact]
        public void Update_SavedSettings_AreReadBackByANewInstance()
        {
            SettingsService settingsService = new(_secretStore, _filePath);

            settingsService.Update(settings =>
            {
                settings.AdminEmail = "admin@school.org";
                settings.PrivateKey = PrivateKey;
                settings.PageSize = 100;
                settings.IncludedStates = new() { ClassroomState.Archived };
                settings.Theme = AppTheme.Dark;
            });

            SettingsService reloaded = new(_secretStore, _filePath);
            Assert.Equal("admin@school.org", reloaded.Current.AdminEmail);
            Assert.Equal(PrivateKey, reloaded.Current.PrivateKey);
            Assert.Equal(100, reloaded.Current.PageSize);
            Assert.Equal(new[] { ClassroomState.Archived }, reloaded.Current.IncludedStates);
            Assert.Equal(AppTheme.Dark, reloaded.Current.Theme);
        }

        [Fact]
        public void Update_PrivateKey_GoesToTheSecretStoreAndNotTheFile()
        {
            SettingsService settingsService = new(_secretStore, _filePath);

            settingsService.Update(settings => settings.PrivateKey = PrivateKey);

            Assert.Equal(PrivateKey, _secretStore.Get(nameof(UserSettings.PrivateKey)));
            string json = File.ReadAllText(_filePath);
            Assert.DoesNotContain(nameof(UserSettings.PrivateKey), json);
            Assert.DoesNotContain("ABC123", json);
        }

        [Fact]
        public void Update_ClearingThePrivateKey_DeletesItFromTheSecretStore()
        {
            SettingsService settingsService = new(_secretStore, _filePath);
            settingsService.Update(settings => settings.PrivateKey = PrivateKey);

            settingsService.Update(settings => settings.PrivateKey = string.Empty);

            Assert.Empty(_secretStore.Secrets);
        }

        [Fact]
        public void Update_Change_RaisesSettingsChanged()
        {
            SettingsService settingsService = new(_secretStore, _filePath);
            int changedCount = 0;
            settingsService.SettingsChanged += (sender, e) => changedCount++;

            settingsService.Update(settings => settings.PageSize = 100);

            Assert.Equal(1, changedCount);
        }

        [Fact]
        public void Update_NothingChanged_DoesNotSaveOrRaiseSettingsChanged()
        {
            SettingsService settingsService = new(_secretStore, _filePath);
            int changedCount = 0;
            settingsService.SettingsChanged += (sender, e) => changedCount++;

            settingsService.Update(settings => settings.PageSize = 50);

            Assert.Equal(0, changedCount);
            Assert.False(File.Exists(_filePath));
        }

        [Fact]
        public void Update_SecretStoreFails_LeavesCurrentAsItWas()
        {
            SettingsService settingsService = new(_secretStore, _filePath);
            _secretStore.SetException = new InvalidOperationException("Credential Manager is unavailable");

            Assert.Throws<InvalidOperationException>(() => settingsService.Update(settings =>
            {
                settings.PageSize = 100;
                settings.PrivateKey = PrivateKey;
            }));

            Assert.Equal(50, settingsService.Current.PageSize);
            Assert.Equal(string.Empty, settingsService.Current.PrivateKey);
        }

        [Fact]
        public void Update_FileCannotBeWritten_LeavesCurrentAsItWas()
        {
            SettingsService settingsService = new(_secretStore, _filePath);
            // A folder where the temporary file goes makes writing it fail
            Directory.CreateDirectory(_filePath + ".tmp");

            Assert.Throws<UnauthorizedAccessException>(() => settingsService.Update(settings => settings.PageSize = 100));

            Assert.Equal(50, settingsService.Current.PageSize);
        }

        [Fact]
        public void Constructor_CorruptFile_BacksItUpAndUsesTheDefaults()
        {
            Directory.CreateDirectory(_folder);
            File.WriteAllText(_filePath, "{ not json");

            SettingsService settingsService = new(_secretStore, _filePath);

            Assert.Equal(50, settingsService.Current.PageSize);
            Assert.Equal("{ not json", File.ReadAllText(_filePath + ".broken"));
        }

        [Fact]
        public void ClearSecrets_SavedKey_DeletesItFromTheStoreAndCurrent()
        {
            SettingsService settingsService = new(_secretStore, _filePath);
            settingsService.Update(settings => settings.PrivateKey = PrivateKey);

            settingsService.ClearSecrets();

            Assert.Empty(_secretStore.Secrets);
            Assert.Equal(string.Empty, settingsService.Current.PrivateKey);
        }

        [Fact]
        public void ClearSecrets_NothingSaved_DoesNotRaiseSettingsChanged()
        {
            SettingsService settingsService = new(_secretStore, _filePath);
            bool raised = false;
            settingsService.SettingsChanged += (sender, e) => raised = true;

            settingsService.ClearSecrets();

            Assert.False(raised);
        }
    }
}
