using ClassConsole.ViewModels.Dialogs;
using System;

namespace ClassConsole.Stores
{
    /// <summary>
    /// Only one dialog can be open at a time, opening another closes the first.
    /// </summary>
    public class DialogNavigationStore
    {
        public DialogViewModel? CurrentDialog { get; private set; }

        public bool IsOpen => CurrentDialog != null;

        public event EventHandler? CurrentDialogChanged;

        public void Open(DialogViewModel dialog)
        {
            CurrentDialog?.Dispose();
            CurrentDialog = dialog;
            CurrentDialogChanged?.Invoke(this, EventArgs.Empty);
        }

        public void Close()
        {
            if (CurrentDialog == null)
            {
                return;
            }

            CurrentDialog.Dispose();
            CurrentDialog = null;
            CurrentDialogChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
