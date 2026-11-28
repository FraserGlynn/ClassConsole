using System.Windows.Input;

namespace ClassConsole.ViewModels.Filtering
{
    public class FilterChipViewModel : BaseViewModel
    {
        public string Text { get; }
        public ICommand RemoveCommand { get; }

        public FilterChipViewModel(string text, ICommand removeCommand)
        {
            Text = text;
            RemoveCommand = removeCommand;
        }
    }
}
