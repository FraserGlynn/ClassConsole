using Avalonia;
using Avalonia.Controls;
using System.Windows.Input;

namespace ClassConsole.Controls
{
    /// <summary>
    /// The frame around every dialog: title, content, Cancel and confirm buttons.
    /// </summary>
    public class Dialog : ContentControl
    {
        public static readonly StyledProperty<string?> TitleProperty = AvaloniaProperty.Register<Dialog, string?>(nameof(Title));
        public static readonly StyledProperty<bool> IsBusyProperty = AvaloniaProperty.Register<Dialog, bool>(nameof(IsBusy));

        public static readonly StyledProperty<string?> CancelTextProperty = AvaloniaProperty.Register<Dialog, string?>(nameof(CancelText));
        public static readonly StyledProperty<ICommand?> CancelCommandProperty = AvaloniaProperty.Register<Dialog, ICommand?>(nameof(CancelCommand));

        public static readonly StyledProperty<string?> ConfirmTextProperty = AvaloniaProperty.Register<Dialog, string?>(nameof(ConfirmText));
        public static readonly StyledProperty<ICommand?> ConfirmCommandProperty = AvaloniaProperty.Register<Dialog, ICommand?>(nameof(ConfirmCommand));

        public string? Title
        {
            get { return GetValue(TitleProperty); }
            set { SetValue(TitleProperty, value); }
        }

        public bool IsBusy
        {
            get { return GetValue(IsBusyProperty); }
            set { SetValue(IsBusyProperty, value); }
        }

        public string? CancelText
        {
            get { return GetValue(CancelTextProperty); }
            set { SetValue(CancelTextProperty, value); }
        }

        public ICommand? CancelCommand
        {
            get { return GetValue(CancelCommandProperty); }
            set { SetValue(CancelCommandProperty, value); }
        }

        public string? ConfirmText
        {
            get { return GetValue(ConfirmTextProperty); }
            set { SetValue(ConfirmTextProperty, value); }
        }

        public ICommand? ConfirmCommand
        {
            get { return GetValue(ConfirmCommandProperty); }
            set { SetValue(ConfirmCommandProperty, value); }
        }
    }
}
