using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace ClassConsole.ViewModels
{
    public abstract class ViewModel : INotifyPropertyChanged, IDisposable
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        /// <summary>
        /// Unsubscribe from any events here, so a view model that is no longer shown can be cleaned up.
        /// </summary>
        public virtual void Dispose()
        {
        }
    }
}
