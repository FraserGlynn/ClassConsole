using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using ClassConsole.ViewModels;

namespace ClassConsole.Views
{
    public partial class ClassroomListView : UserControl
    {
        public ClassroomListView()
        {
            InitializeComponent();
        }

        // Clicking a row opens its details, unless the click was on its checkbox
        private void ClassroomsGrid_Tapped(object? sender, TappedEventArgs e)
        {
            if (e.Source is not Visual source || source.FindAncestorOfType<CheckBox>(includeSelf: true) != null)
            {
                return;
            }

            DataGridRow? row = source.FindAncestorOfType<DataGridRow>(includeSelf: true);
            if (row?.DataContext is ClassroomListItemViewModel classroomRow && DataContext is ClassroomListViewModel viewModel)
            {
                viewModel.OpenClassroomCommand.Execute(classroomRow);
            }
        }
    }
}
