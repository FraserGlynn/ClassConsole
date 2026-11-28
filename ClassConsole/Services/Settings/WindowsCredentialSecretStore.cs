using ClassConsole.Resources;
using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;

namespace ClassConsole.Services.Settings
{
    /// <summary>
    /// Keeps secrets in Windows Credential Manager, under "Windows Credentials" as "ClassConsole:{key}".
    /// </summary>
    [SupportedOSPlatform("windows")]
    public class WindowsCredentialSecretStore : ISecretStore
    {
        private const string TargetPrefix = "ClassConsole:";

        private const int CredentialTypeGeneric = 1;
        private const int CredentialPersistLocalMachine = 2;
        private const int ErrorNotFound = 1168;

        // Windows won't store more than this in a single credential
        private const int MaxSecretSizeInBytes = 2560;

        public string? Get(string key)
        {
            if (CredRead(TargetPrefix + key, CredentialTypeGeneric, 0, out IntPtr credentialPointer) == false)
            {
                int error = Marshal.GetLastWin32Error();
                if (error == ErrorNotFound)
                {
                    return null;
                }

                throw new Win32Exception(error);
            }

            try
            {
                Credential credential = Marshal.PtrToStructure<Credential>(credentialPointer);
                if (credential.CredentialBlobSize == 0)
                {
                    return string.Empty;
                }

                byte[] secretBytes = new byte[credential.CredentialBlobSize];
                Marshal.Copy(credential.CredentialBlob, secretBytes, 0, credential.CredentialBlobSize);
                return Encoding.UTF8.GetString(secretBytes);
            }
            finally
            {
                CredFree(credentialPointer);
            }
        }

        public void Set(string key, string value)
        {
            byte[] secretBytes = Encoding.UTF8.GetBytes(value);
            if (secretBytes.Length > MaxSecretSizeInBytes)
            {
                throw new ClassConsoleException(string.Format(Strings.SecretStore_Exception_SecretTooLarge, key));
            }

            IntPtr secretPointer = Marshal.AllocHGlobal(secretBytes.Length);
            try
            {
                Marshal.Copy(secretBytes, 0, secretPointer, secretBytes.Length);

                Credential credential = new()
                {
                    Type = CredentialTypeGeneric,
                    TargetName = TargetPrefix + key,
                    CredentialBlob = secretPointer,
                    CredentialBlobSize = secretBytes.Length,
                    Persist = CredentialPersistLocalMachine,
                    UserName = Environment.UserName
                };

                if (CredWrite(ref credential, 0) == false)
                {
                    throw new Win32Exception(Marshal.GetLastWin32Error());
                }
            }
            finally
            {
                Marshal.FreeHGlobal(secretPointer);
            }
        }

        public void Delete(string key)
        {
            if (CredDelete(TargetPrefix + key, CredentialTypeGeneric, 0) == false)
            {
                int error = Marshal.GetLastWin32Error();
                if (error != ErrorNotFound)
                {
                    throw new Win32Exception(error);
                }
            }
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct Credential
        {
            public int Flags;
            public int Type;
            public string TargetName;
            public string? Comment;
            public System.Runtime.InteropServices.ComTypes.FILETIME LastWritten;
            public int CredentialBlobSize;
            public IntPtr CredentialBlob;
            public int Persist;
            public int AttributeCount;
            public IntPtr Attributes;
            public string? TargetAlias;
            public string? UserName;
        }

        [DllImport("advapi32.dll", EntryPoint = "CredReadW", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool CredRead(string target, int type, int flags, out IntPtr credential);

        [DllImport("advapi32.dll", EntryPoint = "CredWriteW", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool CredWrite(ref Credential credential, int flags);

        [DllImport("advapi32.dll", EntryPoint = "CredDeleteW", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool CredDelete(string target, int type, int flags);

        [DllImport("advapi32.dll")]
        private static extern void CredFree(IntPtr buffer);
    }
}
