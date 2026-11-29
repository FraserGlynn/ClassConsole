using ClassConsole.Models;
using System.Collections.Generic;

namespace ClassConsole.Services.Settings
{
    /// <summary>
    /// A read-only interface for user settings. To change values, use ISettingsService.Update.
    /// </summary>
    public interface IUserSettings
    {
        string AdminEmail { get; }
        string ServiceAccountEmail { get; }
        string PrivateKey { get; }

        bool HasCredentials { get; }

        int PageSize { get; }
        IReadOnlyList<ClassroomState> IncludedStates { get; }

        AppTheme Theme { get; }

        bool CheckForUpdatesAutomatically { get; }
    }
}
