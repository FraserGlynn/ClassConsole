using System.Windows.Input;

namespace ClassConsole.ViewModels.Filtering
{
    public class FilterChipViewModel : BaseViewModel
    {
        public string Text { get; }
        public ICommand RemoveCommand { get; }

        // Picked out with Backspace, ready to be removed by pressing it again
        public bool IsHighlighted
        {
            get => Get<bool>();
            set => Set(value);
        }

        public FilterChipViewModel(string text, ICommand removeCommand)
        {
            Text = text;
            RemoveCommand = removeCommand;
        }
    }
}
