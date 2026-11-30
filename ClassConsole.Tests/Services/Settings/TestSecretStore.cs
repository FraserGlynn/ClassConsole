using ClassConsole.Services.Settings;
using System;
using System.Collections.Generic;

namespace ClassConsole.Tests.Services.Settings
{
    /// <summary>
    /// Keeps secrets in memory rather than Windows Credential Manager.
    /// </summary>
    public class TestSecretStore : ISecretStore
    {
        public Dictionary<string, string> Secrets { get; } = new();

        // Set this to make saving a secret fail
        public Exception? SetException { get; set; }

        public string? Get(string key)
        {
            if (Secrets.TryGetValue(key, out string? value))
            {
                return value;
            }

            return null;
        }

        public void Set(string key, string value)
        {
            if (SetException != null)
            {
                throw SetException;
            }

            Secrets[key] = value;
        }

        public void Delete(string key)
        {
            Secrets.Remove(key);
        }
    }
}
