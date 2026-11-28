using System;

namespace ClassConsole.Services.Settings
{
    /// <summary>
    /// Marks a setting as secret. Secret settings are kept in the operating system's secure storage instead
    /// of the settings file. Only string properties can be secret.
    /// </summary>
    [AttributeUsage(AttributeTargets.Property)]
    public class SecretAttribute : Attribute
    {
    }
}
