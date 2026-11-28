using System;

namespace ClassConsole
{
    /// <summary>
    /// An error whose message is written for the person using the app, so it can be shown to them as it is.
    /// </summary>
    public class ClassConsoleException : Exception
    {
        public ClassConsoleException(string message) : base(message)
        {
        }

        public ClassConsoleException(string message, Exception innerException) : base(message, innerException)
        {
        }
    }
}
