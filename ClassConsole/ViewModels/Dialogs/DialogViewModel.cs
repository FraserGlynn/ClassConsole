using ClassConsole.Commands;
using ClassConsole.Stores;
using System.Windows.Input;

namespace ClassConsole.ViewModels.Dialogs
{
    public abstract class DialogViewModel : BaseViewModel
    {
        private readonly DialogNavigationStore _dialogNavigationStore;

        public string Title
        {
            get => Get(string.Empty);
            protected set => Set(value);
        }

        public bool IsBusy
        {
            get => Get<bool>();
            protected set => Set(value);
        }

        public ICommand CancelCommand { get; }

        protected DialogViewModel(DialogNavigationStore dialogNavigationStore)
        {
            _dialogNavigationStore = dialogNavigationStore;
            CancelCommand = new RelayCommand(Close);
        }

        protected void Close() => _dialogNavigationStore.Close();
    }
}
