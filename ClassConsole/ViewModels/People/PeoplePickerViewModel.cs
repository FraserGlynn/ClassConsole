using ClassConsole.Commands;
using ClassConsole.Models;
using ClassConsole.Services.Google;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Input;

namespace ClassConsole.ViewModels.People
{
    /// <summary>
    /// A search field that finds people in the directory. Picking someone hands them to whoever made the picker
    /// and empties the field, ready for the next person.
    /// </summary>
    public class PeoplePickerViewModel : BaseViewModel
    {
        // Enough to find someone while typing without a long list
        private const int MaxResults = 10;

        private readonly Action<DirectoryUserModel> _picked;

        public PeopleSearchViewModel Search { get; }

        public string Placeholder { get; }

        public string SearchText
        {
            get => Get(string.Empty);
            set
            {
                if (Set(value))
                {
                    ErrorMessage = null;
                    Search.Search(value);
                    IsMenuOpen = string.IsNullOrWhiteSpace(value) == false;
                    OnPropertyChanged(nameof(IsTooShortToSearch));
                }
            }
        }

        public bool IsTooShortToSearch => SearchText.Trim().Length < PeopleSearchViewModel.MinimumSearchLength;

        public IReadOnlyList<PersonOptionViewModel> Options
        {
            get => Get<IReadOnlyList<PersonOptionViewModel>>(new List<PersonOptionViewModel>());
            private set => Set(value);
        }

        public bool IsMenuOpen
        {
            get => Get<bool>();
            set => Set(value);
        }

        /// <summary>
        /// Set by whoever made the picker when they can't take the person picked, e.g. they're already in the classroom.
        /// </summary>
        public string? ErrorMessage
        {
            get => Get<string?>();
            set => Set(value);
        }

        public ICommand PickFirstCommand { get; }

        public PeoplePickerViewModel(IDirectoryInteraction directoryInteraction, string placeholder, Action<DirectoryUserModel> picked)
        {
            _picked = picked;
            Placeholder = placeholder;

            Search = new PeopleSearchViewModel(directoryInteraction, MaxResults, isListingWhenEmpty: false);
            Search.ResultsChanged += Search_ResultsChanged;

            PickFirstCommand = new RelayCommand(PickFirst);
        }

        public override void Dispose()
        {
            Search.ResultsChanged -= Search_ResultsChanged;
            Search.Dispose();
            base.Dispose();
        }

        private void Pick(DirectoryUserModel user)
        {
            SearchText = string.Empty;
            IsMenuOpen = false;
            _picked(user);
        }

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
                .Select(user => new PersonOptionViewModel(user, new RelayCommand(() => Pick(user))))
                .ToList();
        }
    }
}
