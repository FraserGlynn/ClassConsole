using System.Windows.Input;

namespace ClassConsole.ViewModels.Filtering
{
    public class FilterSuggestionViewModel : BaseViewModel
    {
        public string Text { get; }
        public ICommand AddCommand { get; }

        // The row Enter will add
        public bool IsHighlighted
        {
            get => Get<bool>();
            set => Set(value);
        }

        public FilterSuggestionViewModel(string text, ICommand addCommand)
        {
            Text = text;
            AddCommand = addCommand;
        }
    }
}
