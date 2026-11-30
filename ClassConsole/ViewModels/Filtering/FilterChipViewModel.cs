using CommunityToolkit.Mvvm.ComponentModel;
using System.Windows.Input;

namespace ClassConsole.ViewModels.Filtering
{
    public partial class FilterChipViewModel : ObservableObject
    {
        public string Text { get; }
        public ICommand RemoveCommand { get; }

        // Picked out with Backspace, ready to be removed by pressing it again
        [ObservableProperty]
        public partial bool IsHighlighted { get; set; }

        public FilterChipViewModel(string text, ICommand removeCommand)
        {
            Text = text;
            RemoveCommand = removeCommand;
        }
    }
}
