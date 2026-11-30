using ClassConsole.Stores;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;

namespace ClassConsole.ViewModels.Dialogs
{
    public abstract partial class DialogViewModel : ObservableObject, IDisposable
    {
        private readonly DialogNavigationStore _dialogNavigationStore;

        [ObservableProperty]
        public partial string Title { get; protected set; } = string.Empty;

        [ObservableProperty]
        public partial bool IsBusy { get; protected set; }

        protected DialogViewModel(DialogNavigationStore dialogNavigationStore)
        {
            _dialogNavigationStore = dialogNavigationStore;
        }

        // Called when the dialog closes, however it closes
        public virtual void Dispose()
        {
        }

        protected void Close() => _dialogNavigationStore.Close();

        [RelayCommand]
        private void Cancel() => Close();
    }
}
