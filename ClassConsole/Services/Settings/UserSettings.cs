using ClassConsole.Models;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace ClassConsole.Services.Settings
{
    /// <summary>
    /// User settings with the defaults used until something is saved.
    /// Properties marked [Secret] go to secure storage; everything else is stored in the settings file.
    /// </summary>
    public class UserSettings : IUserSettings
    {
        public string AdminEmail { get; set; } = string.Empty;
        public string ServiceAccountEmail { get; set; } = string.Empty;

        [Secret]
        public string PrivateKey { get; set; } = string.Empty;

        public int PageSize { get; set; } = 50;
        public List<ClassroomState> IncludedStates { get; set; } = new() { ClassroomState.Active };

        public AppTheme Theme { get; set; } = AppTheme.System;

        public bool CheckForUpdatesAutomatically { get; set; } = true;

        [JsonIgnore]
        public bool HasCredentials
        {
            get
            {
                return string.IsNullOrWhiteSpace(AdminEmail) == false
                    && string.IsNullOrWhiteSpace(ServiceAccountEmail) == false
                    && string.IsNullOrWhiteSpace(PrivateKey) == false;
            }
        }

        // Make sure that it's read only through the interface.
        IReadOnlyList<ClassroomState> IUserSettings.IncludedStates => IncludedStates.AsReadOnly();
    }
}
