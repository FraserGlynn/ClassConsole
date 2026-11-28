namespace ClassConsole.Services.Settings
{
    /// <summary>
    /// Keeps secret values, such as the service account's private key, in the operating system's own
    /// secure storage rather than in the settings file.
    /// </summary>
    public interface ISecretStore
    {
        /// <summary>
        /// Gets a secret, or null if nothing has been saved under that key.
        /// </summary>
        string? Get(string key);

        /// <summary>
        /// Saves a secret, replacing anything already saved under that key.
        /// </summary>
        void Set(string key, string value);

        /// <summary>
        /// Removes a secret. Does nothing if there isn't one saved under that key.
        /// </summary>
        void Delete(string key);
    }
}
