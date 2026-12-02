using System;

namespace ClassConsole.Services.Settings
{
    public interface ISettingsService
    {
        /// <summary>
        /// Read only. Use Update to change anything.
        /// </summary>
        IUserSettings Current { get; }

        /// <summary>
        /// Only raised if something actually changed.
        /// </summary>
        event EventHandler? SettingsChanged;

        /// <summary>
        /// Saves straight away, e.g. Update(settings => settings.PageSize = 100). If saving fails, Current is left as it was.
        /// </summary>
        void Update(Action<UserSettings> change);

        /// <summary>
        /// Deletes every secret from secure storage, e.g. the private key.
        /// </summary>
        void ClearSecrets();
    }
}
