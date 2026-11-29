using System;
using System.Reflection;

namespace ClassConsole
{
    /// <summary>
    /// The version this copy of ClassConsole was built as. Release builds get it from the git tag.
    /// </summary>
    public static class AppVersion
    {
        // .NET adds the commit to the end, e.g. 1.2.0+a1b2c3d
        public static string Full { get; } = ReadVersion();

        public static string Display { get; } = Full.Split('+')[0];

        private static string ReadVersion()
        {
            AssemblyInformationalVersionAttribute? attribute = typeof(AppVersion).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>();
            if (attribute == null || string.IsNullOrWhiteSpace(attribute.InformationalVersion))
            {
                Version? version = typeof(AppVersion).Assembly.GetName().Version;
                return version == null ? "0.0.0" : version.ToString(3);
            }

            return attribute.InformationalVersion;
        }
    }
}
