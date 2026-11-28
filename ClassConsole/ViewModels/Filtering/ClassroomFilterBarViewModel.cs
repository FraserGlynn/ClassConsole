using ClassConsole.Commands;
using ClassConsole.Filtering;
using ClassConsole.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Input;

namespace ClassConsole.ViewModels.Filtering
{
    public class ClassroomFilterBarViewModel : BaseViewModel
    {
        // The order they're shown in the state menu
        private static readonly ClassroomState[] _states =
        {
            ClassroomState.Active,
            ClassroomState.Archived,
            ClassroomState.Provisioned,
            ClassroomState.Declined,
            ClassroomState.Suspended
        };

        private readonly ClassroomFilterManager _filterManager;

        public string SearchText
        {
            get => Get(string.Empty);
            set
            {
                if (Set(value))
                {
                    _filterManager.SetSearchText(value);
                    Suggestions = CreateSuggestions();
                    IsSuggestionsOpen = string.IsNullOrWhiteSpace(value) == false;
                }
            }
        }

        public IReadOnlyList<FilterSuggestionViewModel> Suggestions
        {
            get => Get<IReadOnlyList<FilterSuggestionViewModel>>();
            private set => Set(value);
        }

        public bool IsSuggestionsOpen
        {
            get => Get<bool>();
            set => Set(value);
        }

        public IReadOnlyList<FilterChipViewModel> Chips
        {
            get => Get<IReadOnlyList<FilterChipViewModel>>();
            private set
            {
                if (Set(value))
                {
                    OnPropertyChanged(nameof(HasChips));
                }
            }
        }

        public bool HasChips => Chips.Count > 0;

        public string StatesText => _filterManager.StateFilter.CriteriaString;

        public IReadOnlyList<StateOptionViewModel> StateOptions
        {
            get => Get<IReadOnlyList<StateOptionViewModel>>();
            private set => Set(value);
        }

        public bool IsStateMenuOpen
        {
            get => Get<bool>();
            set
            {
                if (Set(value))
                {
                    if (value)
                    {
                        StateOptions = CreateStateOptions();
                    }
                    else
                    {
                        // Applied when the menu closes, so ticking several states only reloads once
                        _filterManager.SetStates(StateOptions.Where(option => option.IsSelected).Select(option => option.State));
                    }
                }
            }
        }

        public ICommand AddFirstSuggestionCommand { get; }
        public ICommand ClearFiltersCommand { get; }

        public ClassroomFilterBarViewModel(ClassroomFilterManager filterManager)
        {
            _filterManager = filterManager;

            Suggestions = new List<FilterSuggestionViewModel>();
            Chips = new List<FilterChipViewModel>();
            StateOptions = CreateStateOptions();

            AddFirstSuggestionCommand = new RelayCommand(() => AddFilter(ClassroomFilters.All[0]));
            ClearFiltersCommand = new RelayCommand(_filterManager.Clear);

            _filterManager.FiltersChanged += FilterManager_FiltersChanged;
        }

        public override void Dispose()
        {
            _filterManager.FiltersChanged -= FilterManager_FiltersChanged;
            base.Dispose();
        }

        private void AddFilter(ClassroomFilterDefinition definition)
        {
            string text = SearchText.Trim();
            if (text.Length == 0)
            {
                return;
            }

            _filterManager.Add(definition.CreateFilter(text));
            SearchText = string.Empty;
            IsSuggestionsOpen = false;
        }

        private void FilterManager_FiltersChanged(object? sender, FiltersChangedEventArgs e)
        {
            Chips = _filterManager.Filters
                .Select(filter => new FilterChipViewModel(filter.Description, new RelayCommand(() => _filterManager.Remove(filter))))
                .ToList();

            // Clearing the filters clears the search text too
            if (SearchText != _filterManager.SearchText)
            {
                SearchText = _filterManager.SearchText;
            }

            OnPropertyChanged(nameof(StatesText));
        }

        private List<FilterSuggestionViewModel> CreateSuggestions()
        {
            string text = SearchText.Trim();

            return ClassroomFilters.All
                .Select(definition => new FilterSuggestionViewModel(definition.Name + " \"" + text + "\"", new RelayCommand(() => AddFilter(definition))))
                .ToList();
        }

        private List<StateOptionViewModel> CreateStateOptions()
        {
            return _states
                .Select(state => new StateOptionViewModel(state, _filterManager.StateFilter.States.Contains(state)))
                .ToList();
        }
    }
}
