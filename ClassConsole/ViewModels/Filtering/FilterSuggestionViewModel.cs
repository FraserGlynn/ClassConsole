using CommunityToolkit.Mvvm.ComponentModel;
using System.Windows.Input;

namespace ClassConsole.ViewModels.Filtering
{
    public partial class FilterSuggestionViewModel : ObservableObject
    {
        public string Text { get; }
        public ICommand AddCommand { get; }

        // The row Enter will add
        [ObservableProperty]
        public partial bool IsHighlighted { get; set; }

        public FilterSuggestionViewModel(string text, ICommand addCommand)
        {
            Text = text;
            AddCommand = addCommand;
        }
    }
}
