using ClassConsole.Models;
using ClassConsole.Services.Google;
using CommunityToolkit.Mvvm.ComponentModel;
using Serilog;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace ClassConsole.ViewModels.People
{
    /// <summary>
    /// Searches the directory as someone types. It waits for a short pause in typing before asking Google,
    /// and an older search that's still running is cancelled so its results can't replace newer ones.
    /// If it lists when empty, an empty search shows the first people in the directory rather than nobody.
    /// Results come a page at a time, and LoadMore adds the next page on the end.
    /// </summary>
    public partial class PeopleSearchViewModel : BaseViewModel
    {
        private static readonly ILogger _logger = Log.ForContext<PeopleSearchViewModel>();

        public const int MinimumSearchLength = 2;
        private static readonly TimeSpan _typingPause = TimeSpan.FromMilliseconds(300);

        private readonly IDirectoryInteraction _directoryInteraction;
        private readonly int _pageSize;
        private readonly bool _isListingWhenEmpty;

        private readonly List<DirectoryUserModel> _results = new();
        private CancellationTokenSource? _searchCancellation;
        private string _searchText = string.Empty;
        private string? _nextPageToken;

        public IReadOnlyList<DirectoryUserModel> Results => _results;

        public bool IsSearching
        {
            get => Get<bool>();
            private set
            {
                if (Set(value))
                {
                    OnPropertyChanged(nameof(HasNoResults));
                }
            }
        }

        [ObservableProperty]
        public partial bool IsLoadingMore { get; private set; }

        /// <summary>
        /// There's another page that LoadMore would fetch.
        /// </summary>
        public bool HasMore => _nextPageToken != null;

        public string? ErrorMessage
        {
            get => Get<string?>();
            private set
            {
                if (Set(value))
                {
                    OnPropertyChanged(nameof(HasNoResults));
                }
            }
        }

        /// <summary>
        /// A search finished and found nobody.
        /// </summary>
        public bool HasNoResults => HasSearched && IsSearching == false && ErrorMessage == null && _results.Count == 0;

        private bool HasSearched
        {
            get => Get<bool>();
            set
            {
                if (Set(value))
                {
                    OnPropertyChanged(nameof(HasNoResults));
                }
            }
        }

        /// <summary>
        /// Raised when the results are replaced by a new search.
        /// </summary>
        public event EventHandler? ResultsChanged;

        /// <summary>
        /// Raised when LoadMore adds a page on the end. The event holds just the new people.
        /// </summary>
        public event EventHandler<PeopleLoadedEventArgs>? MoreResultsLoaded;

        public PeopleSearchViewModel(IDirectoryInteraction directoryInteraction, int pageSize, bool isListingWhenEmpty)
        {
            _directoryInteraction = directoryInteraction;
            _pageSize = pageSize;
            _isListingWhenEmpty = isListingWhenEmpty;
        }

        public override void Dispose()
        {
            _searchCancellation?.Cancel();
            base.Dispose();
        }

        /// <summary>
        /// Starts a new search, or clears the results if there's too little text to search for (unless it lists when empty).
        /// </summary>
        public void Search(string text)
        {
            string searchText = text.Trim();
            bool isTooShort = _isListingWhenEmpty == false && searchText.Length < MinimumSearchLength;
            if (isTooShort)
            {
                Clear();
                return;
            }

            StartNewRequest();

            // Not awaited, SearchAfterPauseAsync handles its own errors
            _ = SearchAfterPauseAsync(searchText, _searchCancellation!.Token);
        }

        /// <summary>
        /// Fetches the next page, if there is one and nothing else is loading.
        /// </summary>
        public void LoadMore()
        {
            if (HasMore == false || IsSearching || IsLoadingMore || _searchCancellation == null)
            {
                return;
            }

            // Not awaited, LoadMoreAsync handles its own errors. A new search cancels it.
            _ = LoadMoreAsync(_nextPageToken!, _searchCancellation.Token);
        }

        public void Clear()
        {
            _searchCancellation?.Cancel();
            _searchCancellation = null;

            ReplaceResults(new DirectoryUserPage());
            IsSearching = false;
            IsLoadingMore = false;
            ErrorMessage = null;
            HasSearched = false;
        }

        // Cancels whatever's still loading, so an old page can't land in the new results
        private void StartNewRequest()
        {
            _searchCancellation?.Cancel();
            _searchCancellation = new CancellationTokenSource();
            IsLoadingMore = false;
        }

        private async Task SearchAfterPauseAsync(string text, CancellationToken cancellationToken)
        {
            try
            {
                await Task.Delay(_typingPause, cancellationToken);

                IsSearching = true;
                DirectoryUserPage page = await _directoryInteraction.ListUsersAsync(text, _pageSize, null, cancellationToken);

                _searchText = text;
                ReplaceResults(page);
                ErrorMessage = null;
                HasSearched = true;
                IsSearching = false;
            }
            catch (OperationCanceledException)
            {
                // More was typed, so a newer search has taken over
            }
            catch (ClassConsoleException ex)
            {
                _logger.Warning(ex, "Couldn't search the directory");
                ReplaceResults(new DirectoryUserPage());
                ErrorMessage = ex.Message;
                HasSearched = true;
                IsSearching = false;
            }
        }

        private async Task LoadMoreAsync(string pageToken, CancellationToken cancellationToken)
        {
            IsLoadingMore = true;

            try
            {
                DirectoryUserPage page = await _directoryInteraction.ListUsersAsync(_searchText, _pageSize, pageToken, cancellationToken);

                _results.AddRange(page.Users);
                _nextPageToken = page.NextPageToken;
                OnPropertyChanged(nameof(HasMore));
                MoreResultsLoaded?.Invoke(this, new PeopleLoadedEventArgs(page.Users));
            }
            catch (OperationCanceledException)
            {
                // A new search started, so these aren't wanted any more
                return;
            }
            catch (ClassConsoleException ex)
            {
                // What's already loaded stays, and scrolling to the bottom again tries again
                _logger.Warning(ex, "Couldn't load more people from the directory");
            }

            IsLoadingMore = false;
        }

        private void ReplaceResults(DirectoryUserPage page)
        {
            _results.Clear();
            _results.AddRange(page.Users);
            _nextPageToken = page.NextPageToken;

            OnPropertyChanged(nameof(HasMore));
            OnPropertyChanged(nameof(HasNoResults));
            ResultsChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
