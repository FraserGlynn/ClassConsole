using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using ClassConsole.ViewModels.Filtering;

namespace ClassConsole.Views.Filtering
{
    /// <summary>
    /// Only passes keys and the mouse on to the view model. Backspace and Left/Right only mean something
    /// in some cases, which key bindings can't express.
    /// </summary>
    public partial class ClassroomFilterBarView : UserControl
    {
        private TextBox? _searchBox;

        public ClassroomFilterBarView()
        {
            InitializeComponent();

            // Tunnelling, so the keys get here before the text box uses them
            AddHandler(KeyDownEvent, SearchBox_KeyDown, RoutingStrategies.Tunnel);
        }

        private ClassroomFilterBarViewModel? ViewModel => DataContext as ClassroomFilterBarViewModel;

        // The text box is made by the bar's item template, so the menu is placed against it once it exists
        private void SearchBox_Loaded(object? sender, RoutedEventArgs e)
        {
            _searchBox = sender as TextBox;
            SuggestionsPopup.PlacementTarget = _searchBox;
        }

        private void SearchBox_KeyDown(object? sender, KeyEventArgs e)
        {
            if (ViewModel == null || e.Source != _searchBox)
            {
                return;
            }

            switch (e.Key)
            {
                case Key.Up:
                    ViewModel.MoveHighlight(-1);
                    e.Handled = true;
                    break;
                case Key.Down:
                    ViewModel.MoveHighlight(1);
                    e.Handled = true;
                    break;
                case Key.Left:
                    e.Handled = ViewModel.MoveRoleHighlight(-1);
                    break;
                case Key.Right:
                    e.Handled = ViewModel.MoveRoleHighlight(1);
                    break;
                case Key.Enter:
                    ViewModel.AddHighlighted();
                    e.Handled = true;
                    break;
                case Key.Escape:
                    ViewModel.IsSuggestionsOpen = false;
                    break;
                case Key.Back:
                    e.Handled = ViewModel.HandleBackspace();
                    break;
            }
        }

        // The mouse moves the same highlight as the keyboard, so Enter and a click never disagree
        private void Suggestion_PointerEntered(object? sender, PointerEventArgs e)
        {
            if (ViewModel == null || sender is Button button == false)
            {
                return;
            }

            if (button.DataContext is FilterSuggestionViewModel suggestion)
            {
                ViewModel.Highlight(suggestion);
            }
            else if (button.DataContext is PersonFilterSuggestionViewModel person)
            {
                ViewModel.Highlight(person, button.Name == "AsStudentButton");
            }
        }

        // The bar looks like one text box, so clicking anywhere in it should let you type
        private void Field_PointerPressed(object? sender, PointerPressedEventArgs e) => _searchBox?.Focus();
    }
}
