using System;

namespace ClassConsole.Services.Settings
{
    /// <summary>
    /// Keeps the setting in secure storage instead of the settings file. Strings only.
    /// </summary>
    [AttributeUsage(AttributeTargets.Property)]
    public class SecretAttribute : Attribute
    {
    }
}
