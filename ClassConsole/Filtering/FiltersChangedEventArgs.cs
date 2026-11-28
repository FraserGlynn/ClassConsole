using System;

namespace ClassConsole.Filtering
{
    public class FiltersChangedEventArgs : EventArgs
    {
        /// <summary>
        /// True when an external filter changed, so the classrooms need loading again.
        /// </summary>
        public bool IsQueryChanged { get; }

        public FiltersChangedEventArgs(bool isQueryChanged)
        {
            IsQueryChanged = isQueryChanged;
        }
    }
}
