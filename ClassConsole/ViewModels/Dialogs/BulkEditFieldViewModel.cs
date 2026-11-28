using System;

namespace ClassConsole.ViewModels.Dialogs
{
    /// <summary>
    /// One field in the bulk edit dialog. It's only changed if it's ticked.
    /// </summary>
    public class BulkEditFieldViewModel : BaseViewModel
    {
        public string Label { get; }
        public bool IsMultiline { get; }

        public bool IsIncluded
        {
            get => Get<bool>();
            set
            {
                if (Set(value))
                {
                    Changed?.Invoke(this, EventArgs.Empty);
                }
            }
        }

        public string Value
        {
            get => Get(string.Empty);
            set
            {
                if (Set(value))
                {
                    Changed?.Invoke(this, EventArgs.Empty);
                }
            }
        }

        public event EventHandler? Changed;

        public BulkEditFieldViewModel(string label, bool isMultiline = false)
        {
            Label = label;
            IsMultiline = isMultiline;
        }

        /// <summary>
        /// Null if it isn't ticked, so it's left alone.
        /// </summary>
        public string? GetChange()
        {
            if (IsIncluded == false)
            {
                return null;
            }

            return Value.Trim();
        }
    }
}
