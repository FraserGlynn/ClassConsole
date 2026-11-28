namespace ClassConsole.Services.Settings
{
    /// <summary>
    /// Keeps secrets in the operating system's secure storage rather than the settings file.
    /// </summary>
    public interface ISecretStore
    {
        /// <summary>
        /// Returns null if nothing has been saved.
        /// </summary>
        string? Get(string key);

        void Set(string key, string value);

        /// <summary>
        /// Does nothing if there isn't one saved.
        /// </summary>
        void Delete(string key);
    }
}
