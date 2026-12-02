using ClassConsole.Services.Settings;
using System;

namespace ClassConsole.Tests.Services.Settings
{
    /// <summary>
    /// Keeps settings in memory and counts the updates, so nothing is written to disk.
    /// </summary>
    public class TestSettingsService : ISettingsService
    {
        private UserSettings _current;

        public IUserSettings Current => _current;

        public int UpdateCount { get; private set; }

        public event EventHandler? SettingsChanged;

        public TestSettingsService() : this(new UserSettings())
        {
        }

        public TestSettingsService(UserSettings settings)
        {
            _current = settings;
        }

        public void Update(Action<UserSettings> change)
        {
            change(_current);
            UpdateCount++;
            SettingsChanged?.Invoke(this, EventArgs.Empty);
        }

        public void ClearSecrets()
        {
            _current.PrivateKey = string.Empty;
            SettingsChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
