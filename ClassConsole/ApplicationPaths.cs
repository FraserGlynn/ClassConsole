using System;
using System.IO;

namespace ClassConsole
{
    /// <summary>
    /// Where ClassConsole keeps its files. These use the operating system's own app data folders, so they
    /// work the same way on Windows, macOS and Linux.
    /// </summary>
    public static class ApplicationPaths
    {
        private const string ApplicationFolderName = "ClassConsole";

        public static string SettingsFolder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), ApplicationFolderName);

        public static string SettingsFile => Path.Combine(SettingsFolder, "settings.json");

        public static string LogsFolder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), ApplicationFolderName, "Logs");
    }
}
