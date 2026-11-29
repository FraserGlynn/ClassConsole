using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using ClassConsole.ViewModels.People;
using System.Linq;

namespace ClassConsole.Views.People
{
    /// <summary>
    /// Only passes keys and clicks on to the view model. Up, Down and Enter work on the list while typing,
    /// and Backspace only means something when the text box is empty, which key bindings can't express.
    /// </summary>
    public partial class PeopleMultiPickerView : UserControl
    {
        // How close to the bottom of the list scrolling gets before the next page is loaded, about two rows
        private const double LoadMoreWithin = 120;

        public PeopleMultiPickerView()
        {
            InitializeComponent();

            // Tunnelling, so the keys get here before the text box uses them
            AddHandler(KeyDownEvent, Field_KeyDown, RoutingStrategies.Tunnel);

            OptionsList.AddHandler(ScrollViewer.ScrollChangedEvent, OptionsList_ScrollChanged);
        }

        private PeopleMultiPickerViewModel? ViewModel => DataContext as PeopleMultiPickerViewModel;

        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);

            // Ready to type as soon as the dialog opens. Posted so the text box exists by then.
            Dispatcher.UIThread.Post(FocusSearchBox, DispatcherPriority.Loaded);
        }

        private void Field_KeyDown(object? sender, KeyEventArgs e)
        {
            if (ViewModel == null || e.Source is TextBox == false)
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
                case Key.Enter:
                    ViewModel.ToggleHighlighted();
                    e.Handled = true;
                    break;
                case Key.Back:
                    e.Handled = ViewModel.HandleBackspace();
                    break;
            }
        }

        // Clicking a row selects it first, which makes it the highlighted one, so this picks that.
        // Taps on the scroll bar aren't on a row, so they're ignored.
        private void OptionsList_Tapped(object? sender, TappedEventArgs e)
        {
            bool isOnRow = (e.Source as Visual)?.FindAncestorOfType<ListBoxItem>(includeSelf: true) != null;
            if (isOnRow == false)
            {
                return;
            }

            ViewModel?.ToggleHighlighted();
            FocusSearchBox();
        }

        private void OptionsList_ScrollChanged(object? sender, ScrollChangedEventArgs e)
        {
            if (e.Source is ScrollViewer scrollViewer == false)
            {
                return;
            }

            double distanceFromBottom = scrollViewer.Extent.Height - scrollViewer.Viewport.Height - scrollViewer.Offset.Y;
            if (distanceFromBottom < LoadMoreWithin)
            {
                ViewModel?.LoadMore();
            }
        }

        // The field looks like one text box, so clicking anywhere in it should let you type
        private void Field_PointerPressed(object? sender, PointerPressedEventArgs e) => FocusSearchBox();

        private void FocusSearchBox()
        {
            TextBox? searchBox = this.GetVisualDescendants().OfType<TextBox>().FirstOrDefault();
            searchBox?.Focus();
        }
    }
}
