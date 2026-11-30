using Avalonia.Threading;
using ClassConsole.Resources;
using Microsoft.Win32;
using Serilog;
using System;
using System.IO;
using System.Linq;
using System.Runtime.Versioning;
using System.Threading.Tasks;
using Velopack;
using Velopack.Sources;

namespace ClassConsole.Services.Updates
{
    public class VelopackUpdateService : IUpdateService
    {
        private const string RepositoryUrl = "https://github.com/FraserGlynn/ClassConsole";

        // IT can turn updates off by setting DisableUpdates to 1 here
        private const string PolicyKey = @"SOFTWARE\Policies\ClassConsole";
        private const string DisableUpdatesValue = "DisableUpdates";

        private static readonly ILogger _logger = Log.ForContext<VelopackUpdateService>();

        private readonly UpdateManager? _updateManager;

        private UpdateInfo? _update;

        public UpdateStatus Status { get; private set; } = UpdateStatus.NotChecked;
        public string? AvailableVersion { get; private set; }
        public string? ReleaseNotes { get; private set; }
        public int DownloadProgress { get; private set; }
        public DateTimeOffset? LastChecked { get; private set; }
        public string? Message { get; private set; }

        public string ReleaseNotesUrl
        {
            get
            {
                if (AvailableVersion == null)
                {
                    return RepositoryUrl + "/releases";
                }

                return RepositoryUrl + "/releases/tag/v" + AvailableVersion;
            }
        }

        public event EventHandler? StatusChanged;

        /// <param name="localUpdateSource">A folder of vpk pack output to update from instead of GitHub, for testing.</param>
        public VelopackUpdateService(string? localUpdateSource)
        {
            string? unavailableReason = FindUnavailableReason();
            if (unavailableReason != null)
            {
                Status = UpdateStatus.Unavailable;
                Message = unavailableReason;
                return;
            }

            IUpdateSource source;
            if (string.IsNullOrWhiteSpace(localUpdateSource))
            {
                source = new GithubSource(RepositoryUrl, null, false);
            }
            else
            {
                _logger.Information("Checking for updates in {Folder} instead of GitHub", localUpdateSource);
                source = new SimpleFileSource(new DirectoryInfo(localUpdateSource));
            }

            _updateManager = new UpdateManager(source);
            if (_updateManager.IsInstalled == false)
            {
                _updateManager = null;
                Status = UpdateStatus.Unavailable;
                Message = Strings.Updates_NotInstalled;
            }
        }

        public async Task CheckForUpdatesAsync()
        {
            if (_updateManager == null || Status == UpdateStatus.Checking || Status == UpdateStatus.Downloading || Status == UpdateStatus.ReadyToRestart)
            {
                return;
            }

            SetStatus(UpdateStatus.Checking, null);

            try
            {
                _update = await _updateManager.CheckForUpdatesAsync();
                LastChecked = DateTimeOffset.Now;

                if (_update == null)
                {
                    _logger.Information("ClassConsole {Version} is up to date", AppVersion.Display);
                    AvailableVersion = null;
                    ReleaseNotes = null;
                    SetStatus(UpdateStatus.UpToDate, null);
                    return;
                }

                AvailableVersion = _update.TargetFullRelease.Version.ToString();
                ReleaseNotes = ReleaseNotesText.FromMarkdown(_update.TargetFullRelease.NotesMarkdown);
                _logger.Information("ClassConsole {NewVersion} is available, this is {Version}", AvailableVersion, AppVersion.Display);
                SetStatus(UpdateStatus.Available, null);
            }
            catch (Exception ex)
            {
                // Most likely there's no internet connection, so it's only a warning
                _logger.Warning(ex, "Couldn't check for updates");
                SetStatus(UpdateStatus.Failed, Strings.Updates_CheckFailed);
            }
        }

        public async Task DownloadUpdateAsync()
        {
            if (_updateManager == null || _update == null || Status != UpdateStatus.Available)
            {
                return;
            }

            DownloadProgress = 0;
            SetStatus(UpdateStatus.Downloading, null);

            try
            {
                await _updateManager.DownloadUpdatesAsync(_update, DownloadProgressChanged);
                _logger.Information("Downloaded ClassConsole {NewVersion}", AvailableVersion);
                SetStatus(UpdateStatus.ReadyToRestart, null);
            }
            catch (Exception ex)
            {
                _logger.Warning(ex, "Couldn't download ClassConsole {NewVersion}", AvailableVersion);

                // Left as Available so it can be tried again
                SetStatus(UpdateStatus.Available, Strings.Updates_DownloadFailed);
            }
        }

        public void RestartToUpdate()
        {
            if (_updateManager == null || _update == null || Status != UpdateStatus.ReadyToRestart)
            {
                return;
            }

            _logger.Information("Restarting to install ClassConsole {NewVersion}", AvailableVersion);

            // Opens again with the same arguments, so --demo and --update-source still apply when testing
            string[] args = Environment.GetCommandLineArgs().Skip(1).ToArray();
            _updateManager.ApplyUpdatesAndRestart(_update.TargetFullRelease, args);
        }

        public void InstallOnExit()
        {
            if (_updateManager == null || _update == null || Status != UpdateStatus.ReadyToRestart)
            {
                return;
            }

            try
            {
                _logger.Information("ClassConsole {NewVersion} will be installed once ClassConsole has closed", AvailableVersion);
                _updateManager.WaitExitThenApplyUpdates(_update.TargetFullRelease, true, false);
            }
            catch (Exception ex)
            {
                // Velopack also installs it the next time ClassConsole starts, so this isn't the end of the world
                _logger.Warning(ex, "Couldn't start installing the update");
            }
        }

        private static string? FindUnavailableReason()
        {
            // Program Files is Windows only, so on other platforms this is always false
            if (IsUnderFolder(AppContext.BaseDirectory, Environment.SpecialFolder.ProgramFiles) || IsUnderFolder(AppContext.BaseDirectory, Environment.SpecialFolder.ProgramFilesX86))
            {
                _logger.Information("Installed for all users, so updates are left to IT");
                return Strings.Updates_ManagedByOrganisation;
            }

            if (OperatingSystem.IsWindows() && IsTurnedOffByPolicy())
            {
                _logger.Information("Updates are turned off by policy");
                return Strings.Updates_ManagedByOrganisation;
            }

            return null;
        }

        [SupportedOSPlatform("windows")]
        private static bool IsTurnedOffByPolicy()
        {
            using (RegistryKey? key = Registry.LocalMachine.OpenSubKey(PolicyKey))
            {
                return key?.GetValue(DisableUpdatesValue) is int disableUpdates && disableUpdates == 1;
            }
        }

        private static bool IsUnderFolder(string path, Environment.SpecialFolder folder)
        {
            string folderPath = Environment.GetFolderPath(folder);
            if (string.IsNullOrEmpty(folderPath))
            {
                return false;
            }

            return path.StartsWith(Path.TrimEndingDirectorySeparator(folderPath) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
        }

        // Velopack reports progress from a background thread
        private void DownloadProgressChanged(int progress)
        {
            Dispatcher.UIThread.Post(() =>
            {
                if (Status == UpdateStatus.Downloading)
                {
                    DownloadProgress = progress;
                    StatusChanged?.Invoke(this, EventArgs.Empty);
                }
            });
        }

        private void SetStatus(UpdateStatus status, string? message)
        {
            Status = status;
            Message = message;

            if (Dispatcher.UIThread.CheckAccess())
            {
                StatusChanged?.Invoke(this, EventArgs.Empty);
            }
            else
            {
                Dispatcher.UIThread.Post(() => StatusChanged?.Invoke(this, EventArgs.Empty));
            }
        }
    }
}
