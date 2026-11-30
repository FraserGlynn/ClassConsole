using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace ClassConsole.ViewModels
{
    public abstract partial class BaseViewModel : ObservableObject, IDisposable
    {
        private readonly Dictionary<string, object?> _propertyValues = new();

        protected T Get<T>(T defaultValue = default!, [CallerMemberName] string propertyName = "")
        {
            if (_propertyValues.TryGetValue(propertyName, out object? value))
            {
                return (T)value!;
            }

            return defaultValue;
        }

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

        public virtual void Dispose()
        {
        }
    }
}
