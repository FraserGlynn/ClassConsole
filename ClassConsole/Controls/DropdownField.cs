using Avalonia;
using Avalonia.Controls.Primitives;

namespace ClassConsole.Controls
{
    /// <summary>
    /// An M3 outlined field that opens a menu. It's checked while the menu is open.
    /// </summary>
    public class DropdownField : ToggleButton
    {
        public static readonly StyledProperty<string?> LabelProperty = AvaloniaProperty.Register<DropdownField, string?>(nameof(Label));

        public string? Label
        {
            get { return GetValue(LabelProperty); }
            set { SetValue(LabelProperty, value); }
        }
    }
}
