using ClassConsole.Models;
using ClassConsole.Services.Google;
using ClassConsole.Stores;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;

namespace ClassConsole.ViewModels.People
{
    /// <summary>
    /// Picks several people from the directory, like Google Classroom's invite box. The people picked are chips
    /// in the field, and a list underneath shows the first people in the directory, or the ones matching what's typed.
    /// Up and Down move through the list, Enter picks or unpicks, and Backspace in an empty field highlights the last
    /// chip and then removes it. The list loads a page at a time, and more are loaded when you get near the end.
    /// People it's told to leave out (e.g. already in the classroom) don't appear in the list.
    /// </summary>
    public partial class PeopleMultiPickerViewModel : ObservableObject, IDisposable
    {
        // Enough to fill the list without it looking busy
        private const int PageSize = 20;

        // How close to the end the keyboard highlight gets before the next page is loaded
        private const int LoadMoreWithin = 3;

        private readonly Func<DirectoryUserModel, bool>? _isLeftOut;
        private readonly UserPhotoStore _userPhotoStore;

        public PeopleSearchViewModel Search { get; }

        public string Placeholder { get; }

        public ObservableCollection<PersonChipViewModel> SelectedPeople { get; } = new();

        /// <summary>
        /// What goes in the field: the chips, then this picker itself, which the view shows as the text box.
        /// It's one list so the text box wraps along after the chips.
        /// </summary>
        public ObservableCollection<object> FieldItems { get; } = new();

        [ObservableProperty]
        public partial string SearchText { get; set; } = string.Empty;

        /// <summary>
        /// Added to as more pages load, so the list keeps its place.
        /// </summary>
        public ObservableCollection<PersonOptionViewModel> Options { get; } = new();

        /// <summary>
        /// The row the keyboard is on.
        /// </summary>
        [ObservableProperty]
        public partial PersonOptionViewModel? HighlightedOption { get; set; }

        public bool HasSelection => SelectedPeople.Count > 0;

        /// <summary>
        /// Nobody to show once everything's loaded, e.g. no matches, or everyone who matches was left out.
        /// </summary>
        public bool HasNoOptions => Options.Count == 0 && Search.IsSearching == false && Search.IsLoadingMore == false
            && Search.HasMore == false && Search.ErrorMessage == null;

        public event EventHandler? SelectionChanged;

        /// <param name="isLeftOut">Leaves people out of the list, or null to show everyone.</param>
        public PeopleMultiPickerViewModel(IDirectoryInteraction directoryInteraction, UserPhotoStore userPhotoStore, string placeholder, Func<DirectoryUserModel, bool>? isLeftOut = null)
        {
            _userPhotoStore = userPhotoStore;
            Placeholder = placeholder;
            _isLeftOut = isLeftOut;
            FieldItems.Add(this);

            Search = new PeopleSearchViewModel(directoryInteraction, PageSize, isListingWhenEmpty: true);
            Search.ResultsChanged += Search_ResultsChanged;
            Search.MoreResultsLoaded += Search_MoreResultsLoaded;
            Search.PropertyChanged += Search_PropertyChanged;

            // The list starts with the first people in the directory, before anything's typed
            Search.Search(string.Empty);
        }

        public void Dispose()
        {
            Search.ResultsChanged -= Search_ResultsChanged;
            Search.MoreResultsLoaded -= Search_MoreResultsLoaded;
            Search.PropertyChanged -= Search_PropertyChanged;
            Search.Dispose();
        }

        /// <summary>
        /// Moves the highlight up (-1) or down (1) the list, stopping at either end.
        /// </summary>
        public void MoveHighlight(int step)
        {
            if (Options.Count == 0)
            {
                return;
            }

            int index = HighlightedOption == null ? -1 : Options.IndexOf(HighlightedOption);
            int newIndex = Math.Clamp(index + step, 0, Options.Count - 1);
            HighlightedOption = Options[newIndex];

            // Arrowing down works like scrolling, loading more before the end is reached
            if (newIndex >= Options.Count - LoadMoreWithin)
            {
                Search.LoadMore();
            }
        }

        /// <summary>
        /// For when the list has been scrolled near the end.
        /// </summary>
        public void LoadMore() => Search.LoadMore();


        /// <summary>
        /// Picks the highlighted person, or unpicks them if they were already picked.
        /// </summary>
        public void ToggleHighlighted()
        {
            if (HighlightedOption != null)
            {
                Toggle(HighlightedOption);
            }
        }

        /// <summary>
        /// Returns false when there's text, so the text box deletes a character as usual.
        /// </summary>
        public bool HandleBackspace()
        {
            if (SearchText.Length > 0 || SelectedPeople.Count == 0)
            {
                return false;
            }

            PersonChipViewModel lastPerson = SelectedPeople[SelectedPeople.Count - 1];
            if (lastPerson.IsHighlighted)
            {
                Remove(lastPerson);
            }
            else
            {
                lastPerson.IsHighlighted = true;
            }

            return true;
        }

        partial void OnSearchTextChanged(string value)
        {
            ClearChipHighlight();
            Search.Search(value);
        }

        private void Toggle(PersonOptionViewModel option)
        {
            PersonChipViewModel? existing = FindChip(option.User);
            if (existing != null)
            {
                Remove(existing);
            }
            else
            {
                Add(option.User);
            }

            HighlightedOption = option;
        }

        private void ToggleUser(DirectoryUserModel user)
        {
            PersonOptionViewModel? option = Options.FirstOrDefault(option => option.User == user);
            if (option != null)
            {
                Toggle(option);
            }
        }

        private void Add(DirectoryUserModel user)
        {
            ClearChipHighlight();

            PersonChipViewModel chip = new(user, Remove, _userPhotoStore);
            SelectedPeople.Add(chip);

            // The text box stays last
            FieldItems.Insert(FieldItems.Count - 1, chip);

            // The search is kept, so several people from the same search can be picked one after another
            PeopleChanged();
        }

        private void Remove(PersonChipViewModel chip)
        {
            SelectedPeople.Remove(chip);
            FieldItems.Remove(chip);
            PeopleChanged();
        }

        private void PeopleChanged()
        {
            foreach (PersonOptionViewModel option in Options)
            {
                option.IsSelected = FindChip(option.User) != null;
            }

            OnPropertyChanged(nameof(HasSelection));
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }

        private void ClearChipHighlight()
        {
            foreach (PersonChipViewModel chip in SelectedPeople)
            {
                chip.IsHighlighted = false;
            }
        }

        private PersonChipViewModel? FindChip(DirectoryUserModel user)
        {
            return SelectedPeople.FirstOrDefault(chip => string.Equals(chip.Email, user.Email, StringComparison.OrdinalIgnoreCase));
        }

        private void Search_ResultsChanged(object? sender, EventArgs e)
        {
            Options.Clear();
            AddOptions(Search.Results);

            // Like Classroom, the first match is ready for Enter
            HighlightedOption = Options.FirstOrDefault();
        }

        private void Search_MoreResultsLoaded(object? sender, PeopleLoadedEventArgs e) => AddOptions(e.People);

        private void AddOptions(IEnumerable<DirectoryUserModel> users)
        {
            string matchText = SearchText.Trim();

            foreach (DirectoryUserModel user in users)
            {
                if (_isLeftOut != null && _isLeftOut(user))
                {
                    continue;
                }

                PersonOptionViewModel option = new(user, new RelayCommand(() => ToggleUser(user)), _userPhotoStore, matchText);
                option.IsSelected = FindChip(user) != null;
                Options.Add(option);
            }

            OnPropertyChanged(nameof(HasNoOptions));

            // If most of a page was left out there may be nothing to scroll, so fetch more straight away
            if (Options.Count < PageSize)
            {
                Search.LoadMore();
            }
        }

        private void Search_PropertyChanged(object? sender, PropertyChangedEventArgs e) => OnPropertyChanged(nameof(HasNoOptions));
    }
}
