using ClassConsole.Stores;
using CommunityToolkit.Mvvm.Input;
using System.Threading.Tasks;

namespace ClassConsole.ViewModels.Dialogs
{
    /// <summary>
    /// Asks a yes or no question. Await Result to find out the answer, closing the dialog any other way counts as no.
    /// </summary>
    public partial class ConfirmDialogViewModel : DialogViewModel
    {
        private readonly TaskCompletionSource<bool> _result = new();

        public string Message { get; }
        public string ConfirmText { get; }

        public Task<bool> Result => _result.Task;

        public ConfirmDialogViewModel(DialogNavigationStore dialogNavigationStore, string title, string message, string confirmText)
            : base(dialogNavigationStore)
        {
            Title = title;
            Message = message;
            ConfirmText = confirmText;
        }

        public override void Dispose()
        {
            _result.TrySetResult(false);
            base.Dispose();
        }

        [RelayCommand]
        private void Confirm()
        {
            _result.TrySetResult(true);
            Close();
        }
    }
}
