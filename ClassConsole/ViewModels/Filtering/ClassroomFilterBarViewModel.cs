using ClassConsole.Filtering;
using ClassConsole.Models;
using ClassConsole.Services.Google;
using ClassConsole.Stores;
using ClassConsole.ViewModels.People;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Input;

namespace ClassConsole.ViewModels.Filtering
{
    /// <summary>
    /// The search bar works like the people multi picker: filters are chips in the bar with the text box after them.
    /// What's typed only filters once it's been added as a chip. Up and Down move through the suggestions, Left and
    /// Right pick teacher or student on a person, Enter adds, and Backspace in an empty box highlights then removes the last chip.
    /// </summary>
    public partial class ClassroomFilterBarViewModel : ObservableObject, IDisposable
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

        // Few enough to sit under the filter suggestions without a long menu
        private const int MaxPeopleSuggestions = 5;

        private readonly ClassroomFilterManager _filterManager;
        private readonly UserPhotoStore _userPhotoStore;
        private readonly List<FilterChipViewModel> _chips = new();

        // The highlighted row counts through the filter suggestions and then the people
        private int _highlightIndex;
        private bool _isStudentHighlighted;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(HasContent))]
        public partial string SearchText { get; set; } = string.Empty;

        [ObservableProperty]
        public partial IReadOnlyList<FilterSuggestionViewModel> Suggestions { get; private set; } = new List<FilterSuggestionViewModel>();

        /// <summary>
        /// People whose name or email starts with what's typed, to filter by their classrooms.
        /// </summary>
        public PeopleSearchViewModel PeopleSearch { get; }

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(HasPersonSuggestions))]
        public partial IReadOnlyList<PersonFilterSuggestionViewModel> PersonSuggestions { get; private set; } = new List<PersonFilterSuggestionViewModel>();

        public bool HasPersonSuggestions => PersonSuggestions.Count > 0;

        [ObservableProperty]
        public partial bool IsSuggestionsOpen { get; set; }

        /// <summary>
        /// What goes in the bar: the chips, then this view model, which the view shows as the text box.
        /// It's one list so the text box wraps along after the chips.
        /// </summary>
        public ObservableCollection<object> FieldItems { get; } = new();

        // Whether there's anything for the clear button to clear
        public bool HasContent => _chips.Count > 0 || SearchText.Length > 0;

        public string StatesText => _filterManager.StateFilter.CriteriaString;

        [ObservableProperty]
        public partial IReadOnlyList<StateOptionViewModel> StateOptions { get; private set; }

        [ObservableProperty]
        public partial bool IsStateMenuOpen { get; set; }

        private int RowCount => Suggestions.Count + PersonSuggestions.Count;

        public ClassroomFilterBarViewModel(ClassroomFilterManager filterManager, IDirectoryInteraction directoryInteraction, UserPhotoStore userPhotoStore)
        {
            _filterManager = filterManager;
            _userPhotoStore = userPhotoStore;

            PeopleSearch = new PeopleSearchViewModel(directoryInteraction, MaxPeopleSuggestions, isListingWhenEmpty: false);
            PeopleSearch.ResultsChanged += PeopleSearch_ResultsChanged;

            StateOptions = CreateStateOptions();
            FieldItems.Add(this);

            _filterManager.FiltersChanged += FilterManager_FiltersChanged;
            UpdateChips();
        }

        public void Dispose()
        {
            _filterManager.FiltersChanged -= FilterManager_FiltersChanged;
            PeopleSearch.ResultsChanged -= PeopleSearch_ResultsChanged;
            PeopleSearch.Dispose();
        }

        partial void OnSearchTextChanged(string value)
        {
            ClearChipHighlight();
            PeopleSearch.Search(value);
            Suggestions = CreateSuggestions();
            IsSuggestionsOpen = string.IsNullOrWhiteSpace(value) == false;

            // So Enter adds the first suggestion unless something else has been picked
            _highlightIndex = 0;
            _isStudentHighlighted = false;
            ApplyHighlight();
        }

        partial void OnPersonSuggestionsChanged(IReadOnlyList<PersonFilterSuggestionViewModel> value)
        {
            // The person that was highlighted may have gone
            if (_highlightIndex >= RowCount)
            {
                _highlightIndex = 0;
                _isStudentHighlighted = false;
            }

            ApplyHighlight();
        }

        partial void OnIsStateMenuOpenChanged(bool value)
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

        /// <summary>
        /// Moves the highlight up (-1) or down (1) the suggestions, stopping at either end.
        /// </summary>
        public void MoveHighlight(int step)
        {
            if (RowCount == 0 || string.IsNullOrWhiteSpace(SearchText))
            {
                return;
            }

            // Arrowing after clicking away brings the menu back
            IsSuggestionsOpen = true;

            _highlightIndex = Math.Clamp(_highlightIndex + step, 0, RowCount - 1);
            ApplyHighlight();
        }

        /// <summary>
        /// Moves between teacher (-1) and student (1) on a person. Returns false when a person isn't highlighted,
        /// so the caret moves as usual.
        /// </summary>
        public bool MoveRoleHighlight(int step)
        {
            if (IsSuggestionsOpen == false || HighlightedPerson == null)
            {
                return false;
            }

            _isStudentHighlighted = step > 0;
            ApplyHighlight();
            return true;
        }

        // For the mouse, so it and the keyboard share one highlight
        public void Highlight(FilterSuggestionViewModel suggestion)
        {
            int index = IndexOf(Suggestions, suggestion);
            if (index >= 0)
            {
                _highlightIndex = index;
                ApplyHighlight();
            }
        }

        public void Highlight(PersonFilterSuggestionViewModel person, bool isStudent)
        {
            int index = IndexOf(PersonSuggestions, person);
            if (index >= 0)
            {
                _highlightIndex = Suggestions.Count + index;
                _isStudentHighlighted = isStudent;
                ApplyHighlight();
            }
        }

        public void AddHighlighted()
        {
            if (string.IsNullOrWhiteSpace(SearchText) || RowCount == 0)
            {
                return;
            }

            if (_highlightIndex < Suggestions.Count)
            {
                Suggestions[_highlightIndex].AddCommand.Execute(null);
                return;
            }

            PersonFilterSuggestionViewModel person = PersonSuggestions[_highlightIndex - Suggestions.Count];
            ICommand command = _isStudentHighlighted ? person.AddAsStudentCommand : person.AddAsTeacherCommand;
            command.Execute(null);
        }

        /// <summary>
        /// Returns false when there's text, so the text box deletes a character as usual.
        /// </summary>
        public bool HandleBackspace()
        {
            if (SearchText.Length > 0 || _chips.Count == 0)
            {
                return false;
            }

            FilterChipViewModel lastChip = _chips[_chips.Count - 1];
            if (lastChip.IsHighlighted)
            {
                lastChip.RemoveCommand.Execute(null);
            }
            else
            {
                lastChip.IsHighlighted = true;
            }

            return true;
        }

        private PersonFilterSuggestionViewModel? HighlightedPerson
        {
            get
            {
                int personIndex = _highlightIndex - Suggestions.Count;
                return personIndex >= 0 && personIndex < PersonSuggestions.Count ? PersonSuggestions[personIndex] : null;
            }
        }

        private void ApplyHighlight()
        {
            for (int i = 0; i < Suggestions.Count; i++)
            {
                Suggestions[i].IsHighlighted = i == _highlightIndex;
            }

            PersonFilterSuggestionViewModel? highlightedPerson = HighlightedPerson;
            foreach (PersonFilterSuggestionViewModel person in PersonSuggestions)
            {
                person.IsTeacherHighlighted = person == highlightedPerson && _isStudentHighlighted == false;
                person.IsStudentHighlighted = person == highlightedPerson && _isStudentHighlighted;
            }
        }

        private void AddFilter(ClassroomFilterDefinition definition)
        {
            string text = SearchText.Trim();
            if (text.Length == 0)
            {
                return;
            }

            AddFilter(definition.CreateFilter(text));
        }

        private void AddFilter(IClassroomFilter filter)
        {
            _filterManager.Add(filter);
            SearchText = string.Empty;
            IsSuggestionsOpen = false;
        }

        [RelayCommand]
        private void Clear()
        {
            _filterManager.Clear();
            SearchText = string.Empty;
            IsSuggestionsOpen = false;
        }

        private void PeopleSearch_ResultsChanged(object? sender, EventArgs e)
        {
            PersonSuggestions = PeopleSearch.Results
                .Select(user => new PersonFilterSuggestionViewModel(
                    user,
                    new RelayCommand(() => AddFilter(new TeacherFilter(user))),
                    new RelayCommand(() => AddFilter(new StudentFilter(user))),
                    _userPhotoStore))
                .ToList();
        }

        private void FilterManager_FiltersChanged(object? sender, FiltersChangedEventArgs e)
        {
            UpdateChips();
            OnPropertyChanged(nameof(StatesText));
        }

        // The text box is left where it is, so it keeps focus and what's typed
        private void UpdateChips()
        {
            foreach (FilterChipViewModel chip in _chips)
            {
                FieldItems.Remove(chip);
            }

            _chips.Clear();
            foreach (IClassroomFilter filter in _filterManager.Filters)
            {
                FilterChipViewModel chip = new(filter.Description, new RelayCommand(() => _filterManager.Remove(filter)));
                _chips.Add(chip);
                FieldItems.Insert(FieldItems.Count - 1, chip);
            }

            OnPropertyChanged(nameof(HasContent));
        }

        private void ClearChipHighlight()
        {
            foreach (FilterChipViewModel chip in _chips)
            {
                chip.IsHighlighted = false;
            }
        }

        private static int IndexOf<T>(IReadOnlyList<T> list, T item)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (EqualityComparer<T>.Default.Equals(list[i], item))
                {
                    return i;
                }
            }

            return -1;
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
