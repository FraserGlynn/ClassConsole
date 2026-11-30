using CommunityToolkit.Mvvm.ComponentModel;
using System;

namespace ClassConsole.ViewModels.Dialogs
{
    /// <summary>
    /// One field in the bulk edit dialog. It's only changed if it's ticked.
    /// </summary>
    public partial class BulkEditFieldViewModel : ObservableObject
    {
        public string Label { get; }
        public bool IsMultiline { get; }

        [ObservableProperty]
        public partial bool IsIncluded { get; set; }

        [ObservableProperty]
        public partial string Value { get; set; } = string.Empty;

        public event EventHandler? Changed;

        public BulkEditFieldViewModel(string label, bool isMultiline = false)
        {
            Label = label;
            IsMultiline = isMultiline;
        }

        partial void OnIsIncludedChanged(bool value) => Changed?.Invoke(this, EventArgs.Empty);

        partial void OnValueChanged(string value) => Changed?.Invoke(this, EventArgs.Empty);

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
