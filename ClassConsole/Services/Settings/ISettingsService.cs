using System;

namespace ClassConsole.Services.Settings
{
    /// <summary>
    /// Loads and saves the user's settings.
    /// </summary>
    public interface ISettingsService
    {
        /// <summary>
        /// The settings in use, which can only be read through here.
        /// </summary>
        IUserSettings Current { get; }

        /// <summary>
        /// Raised after settings have been saved with something different in them.
        /// </summary>
        event EventHandler? SettingsChanged;

        /// <summary>
        /// Changes settings and saves them straight away, for example:
        /// Update(settings => settings.PageSize = 100). If saving fails, Current is left as it was.
        /// </summary>
        void Update(Action<UserSettings> change);
    }
}
