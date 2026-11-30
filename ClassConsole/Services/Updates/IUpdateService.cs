using System;
using System.Threading.Tasks;

namespace ClassConsole.Services.Updates
{
    /// <summary>
    /// Checks GitHub for new releases and installs them. StatusChanged is always raised on the UI thread.
    /// </summary>
    public interface IUpdateService
    {
        UpdateStatus Status { get; }

        /// <summary>
        /// The version that can be installed, once a check has found one.
        /// </summary>
        string? AvailableVersion { get; }

        /// <summary>
        /// What's changed in AvailableVersion, as plain text. Null if the release has no notes.
        /// </summary>
        string? ReleaseNotes { get; }

        /// <summary>
        /// 0 to 100 while Status is Downloading.
        /// </summary>
        int DownloadProgress { get; }

        DateTimeOffset? LastChecked { get; }

        /// <summary>
        /// Why updates are Unavailable, or what went wrong when Status is Failed. Ready to show to the user.
        /// </summary>
        string? Message { get; }

        string ReleaseNotesUrl { get; }

        event EventHandler? StatusChanged;

        Task CheckForUpdatesAsync();

        Task DownloadUpdateAsync();

        /// <summary>
        /// Closes ClassConsole, installs the downloaded update and opens it again.
        /// </summary>
        void RestartToUpdate();

        /// <summary>
        /// Called as ClassConsole closes, so a downloaded update is installed once it has.
        /// </summary>
        void InstallOnExit();
    }
}
