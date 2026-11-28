using System;

namespace ClassConsole
{
    /// <summary>
    /// The message is written for the user, so it can be shown to them as it is.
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
