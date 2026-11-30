using ClassConsole.Models;
using ClassConsole.Services.Google;
using ClassConsole.Stores;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Collections.Generic;
using System.Linq;

namespace ClassConsole.ViewModels.People
{
    /// <summary>
    /// A search field that finds people in the directory. Picking someone hands them to whoever made the picker
    /// and empties the field, ready for the next person.
    /// </summary>
    public partial class PeoplePickerViewModel : ObservableObject, IDisposable
    {
        // Enough to find someone while typing without a long list
        private const int MaxResults = 10;

        private readonly Action<DirectoryUserModel> _picked;
        private readonly UserPhotoStore _userPhotoStore;

        public PeopleSearchViewModel Search { get; }

        public string Placeholder { get; }

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsTooShortToSearch))]
        public partial string SearchText { get; set; } = string.Empty;

        public bool IsTooShortToSearch => SearchText.Trim().Length < PeopleSearchViewModel.MinimumSearchLength;

        [ObservableProperty]
        public partial IReadOnlyList<PersonOptionViewModel> Options { get; private set; } = new List<PersonOptionViewModel>();

        [ObservableProperty]
        public partial bool IsMenuOpen { get; set; }

        /// <summary>
        /// Set by whoever made the picker when they can't take the person picked, e.g. they're already in the classroom.
        /// </summary>
        [ObservableProperty]
        public partial string? ErrorMessage { get; set; }

        public PeoplePickerViewModel(IDirectoryInteraction directoryInteraction, UserPhotoStore userPhotoStore, string placeholder, Action<DirectoryUserModel> picked)
        {
            _picked = picked;
            _userPhotoStore = userPhotoStore;
            Placeholder = placeholder;

            Search = new PeopleSearchViewModel(directoryInteraction, MaxResults, isListingWhenEmpty: false);
            Search.ResultsChanged += Search_ResultsChanged;
        }

        public void Dispose()
        {
            Search.ResultsChanged -= Search_ResultsChanged;
            Search.Dispose();
        }

        partial void OnSearchTextChanged(string value)
        {
            ErrorMessage = null;
            Search.Search(value);
            IsMenuOpen = string.IsNullOrWhiteSpace(value) == false;
        }

        private void Pick(DirectoryUserModel user)
        {
            SearchText = string.Empty;
            IsMenuOpen = false;
            _picked(user);
        }

        [RelayCommand]
        private void PickFirst()
        {
            PersonOptionViewModel? first = Options.FirstOrDefault();
            if (first != null)
            {
                Pick(first.User);
            }
        }

        private void Search_ResultsChanged(object? sender, EventArgs e)
        {
            Options = Search.Results
                .Select(user => new PersonOptionViewModel(user, new RelayCommand(() => Pick(user)), _userPhotoStore))
                .ToList();
        }
    }
}
