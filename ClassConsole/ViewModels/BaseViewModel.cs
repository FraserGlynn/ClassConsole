using CommunityToolkit.Mvvm.ComponentModel;
using System;

namespace ClassConsole.ViewModels
{
    public abstract class BaseViewModel : ObservableObject, IDisposable
    {
        public virtual void Dispose()
        {
        }
    }
}
