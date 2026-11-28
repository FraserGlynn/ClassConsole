using ClassConsole.Resources;

namespace ClassConsole.Services.Settings
{
    /// <summary>
    /// For platforms we haven't built secure storage for yet.
    /// </summary>
    public class UnsupportedSecretStore : ISecretStore
    {
        public string? Get(string key) => null;

        public void Set(string key, string value) => throw new ClassConsoleException(Strings.SecretStore_Exception_PlatformNotSupported);

        public void Delete(string key) => throw new ClassConsoleException(Strings.SecretStore_Exception_PlatformNotSupported);
    }
}
