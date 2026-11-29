using ClassConsole.Commands;
using ClassConsole.Stores;
using System.Threading.Tasks;
using System.Windows.Input;

namespace ClassConsole.ViewModels.Dialogs
{
    /// <summary>
    /// Asks a yes or no question. Await Result to find out the answer, closing the dialog any other way counts as no.
    /// </summary>
    public class ConfirmDialogViewModel : DialogViewModel
    {
        private readonly TaskCompletionSource<bool> _result = new();

        public string Message { get; }
        public string ConfirmText { get; }

        public ICommand ConfirmCommand { get; }

        public Task<bool> Result => _result.Task;

        public ConfirmDialogViewModel(DialogNavigationStore dialogNavigationStore, string title, string message, string confirmText)
            : base(dialogNavigationStore)
        {
            Title = title;
            Message = message;
            ConfirmText = confirmText;

            ConfirmCommand = new RelayCommand(Confirm);
        }

        public override void Dispose()
        {
            _result.TrySetResult(false);
            base.Dispose();
        }

        private void Confirm()
        {
            _result.TrySetResult(true);
            Close();
        }
    }
}
