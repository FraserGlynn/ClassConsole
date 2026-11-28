using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace ClassConsole.ViewModels
{
    public abstract class BaseViewModel : INotifyPropertyChanged, IDisposable
    {
        private readonly Dictionary<string, object?> _propertyValues = new();

        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>
        /// Returns defaultValue until the property has been set.
        /// </summary>
        protected T Get<T>(T defaultValue = default!, [CallerMemberName] string propertyName = "")
        {
            if (_propertyValues.TryGetValue(propertyName, out object? value))
            {
                return (T)value!;
            }

            return defaultValue;
        }

        /// <summary>
        /// Returns false if the value hasn't changed.
        /// </summary>
        protected bool Set<T>(T value, [CallerMemberName] string propertyName = "")
        {
            if (_propertyValues.TryGetValue(propertyName, out object? currentValue) && EqualityComparer<T>.Default.Equals((T)currentValue!, value))
            {
                return false;
            }

            _propertyValues[propertyName] = value;
            OnPropertyChanged(propertyName);
            return true;
        }

        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public virtual void Dispose()
        {
        }
    }
}
