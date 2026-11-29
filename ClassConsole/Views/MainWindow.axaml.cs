using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using ClassConsole.Resources;

namespace ClassConsole.Views
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);

            if (change.Property == WindowStateProperty)
            {
                UpdateMaximiseButton();
            }
        }

        private void MinimiseClicked(object? sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void MaximiseClicked(object? sender, RoutedEventArgs e)
        {
            if (WindowState == WindowState.Maximized)
            {
                WindowState = WindowState.Normal;
            }
            else
            {
                WindowState = WindowState.Maximized;
            }
        }

        private void CloseClicked(object? sender, RoutedEventArgs e)
        {
            Close();
        }

        // The maximise button becomes restore while the window is maximised.
        private void UpdateMaximiseButton()
        {
            bool isMaximised = WindowState == WindowState.Maximized;
            string iconKey = isMaximised ? "RestoreIcon" : "MaximiseIcon";

            if (this.TryFindResource(iconKey, out object? icon))
            {
                MaximiseIcon.Data = icon as Geometry;
            }

            ToolTip.SetTip(MaximiseButton, isMaximised ? Strings.MainWindow_Restore : Strings.MainWindow_Maximise);
        }
    }
}
