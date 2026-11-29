using Avalonia;
using Avalonia.Controls;

namespace ClassConsole.Controls
{
    /// <summary>
    /// Extra settings for text boxes using the OutlinedTextField theme: help text shown under the field,
    /// and an error that replaces it and turns the field red.
    /// e.g. controls:TextField.ErrorText="{Binding AdminEmailError}"
    /// </summary>
    public class TextField
    {
        public static readonly AttachedProperty<string?> SupportingTextProperty = AvaloniaProperty.RegisterAttached<TextField, TextBox, string?>("SupportingText");
        public static readonly AttachedProperty<string?> ErrorTextProperty = AvaloniaProperty.RegisterAttached<TextField, TextBox, string?>("ErrorText");

        /// <summary>
        /// Set for you when there's error text, so the theme can style the error state.
        /// </summary>
        public static readonly AttachedProperty<bool> HasErrorProperty = AvaloniaProperty.RegisterAttached<TextField, TextBox, bool>("HasError");

        static TextField()
        {
            ErrorTextProperty.Changed.AddClassHandler<TextBox>((textBox, e) => textBox.SetValue(HasErrorProperty, string.IsNullOrEmpty(GetErrorText(textBox)) == false));
        }

        private TextField()
        {
        }

        public static string? GetSupportingText(TextBox textBox) => textBox.GetValue(SupportingTextProperty);

        public static void SetSupportingText(TextBox textBox, string? value) => textBox.SetValue(SupportingTextProperty, value);

        public static string? GetErrorText(TextBox textBox) => textBox.GetValue(ErrorTextProperty);

        public static void SetErrorText(TextBox textBox, string? value) => textBox.SetValue(ErrorTextProperty, value);

        public static bool GetHasError(TextBox textBox) => textBox.GetValue(HasErrorProperty);
    }
}
