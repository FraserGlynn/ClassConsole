using ClassConsole.Resources;

namespace ClassConsole.Services.Settings
{
    /// <summary>
    /// Used on platforms where secure storage hasn't been built yet. Nothing can have been saved, so reading
    /// a secret just finds nothing; saving one gives a clear error instead.
    /// </summary>
    public class UnsupportedSecretStore : ISecretStore
    {
        public string? Get(string key) => null;

        public void Set(string key, string value) => throw new ClassConsoleException(Strings.SecretStore_Exception_PlatformNotSupported);

        public void Delete(string key) => throw new ClassConsoleException(Strings.SecretStore_Exception_PlatformNotSupported);
    }
}
