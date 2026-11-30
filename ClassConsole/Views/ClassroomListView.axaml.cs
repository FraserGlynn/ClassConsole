using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using ClassConsole.ViewModels;

namespace ClassConsole.Views
{
    /// <summary>
    /// The selected row is always the classroom open in the side sheet, so the grid's own selection is put back
    /// whenever it changes it, e.g. from a checkbox click or the arrow keys.
    /// </summary>
    public partial class ClassroomListView : UserControl
    {
        public ClassroomListView()
        {
            InitializeComponent();

            // Tunnelling, so the classroom is open before the grid selects the row and the two agree
            ClassroomsGrid.AddHandler(PointerPressedEvent, ClassroomsGrid_PointerPressed, RoutingStrategies.Tunnel);
            ClassroomsGrid.SelectionChanged += ClassroomsGrid_SelectionChanged;
        }

        private ClassroomListViewModel? ViewModel => DataContext as ClassroomListViewModel;

        // Pressing a row opens its details, unless the press was on its checkbox
        private void ClassroomsGrid_PointerPressed(object? sender, PointerPressedEventArgs e)
        {
            if (e.GetCurrentPoint(ClassroomsGrid).Properties.IsLeftButtonPressed == false)
            {
                return;
            }

            if (e.Source is not Visual source || source.FindAncestorOfType<CheckBox>(includeSelf: true) != null)
            {
                return;
            }

            DataGridRow? row = source.FindAncestorOfType<DataGridRow>(includeSelf: true);
            if (row?.DataContext is ClassroomListItemViewModel classroomRow && ViewModel != null)
            {
                ViewModel.OpenClassroomRowCommand.Execute(classroomRow);
            }
        }

        // Posted so the grid has finished changing its selection before it's put back
        private void ClassroomsGrid_SelectionChanged(object? sender, SelectionChangedEventArgs e)
        {
            Dispatcher.UIThread.Post(() =>
            {
                if (ViewModel != null && ClassroomsGrid.SelectedItem != ViewModel.OpenRow)
                {
                    ClassroomsGrid.SelectedItem = ViewModel.OpenRow;
                }
            });
        }
    }
}
