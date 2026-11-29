using ClassConsole.Models;
using ClassConsole.Services.Google;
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
    /// </summary>
    public class PeopleSearchViewModel : BaseViewModel
    {
        private static readonly ILogger _logger = Log.ForContext<PeopleSearchViewModel>();

        public const int MinimumSearchLength = 2;
        private static readonly TimeSpan _typingPause = TimeSpan.FromMilliseconds(300);

        private readonly IClassroomInteraction _classroomInteraction;

        private CancellationTokenSource? _searchCancellation;

        public IReadOnlyList<DirectoryUserModel> Results
        {
            get => Get<IReadOnlyList<DirectoryUserModel>>(new List<DirectoryUserModel>());
            private set
            {
                if (Set(value))
                {
                    OnPropertyChanged(nameof(HasNoResults));
                    ResultsChanged?.Invoke(this, EventArgs.Empty);
                }
            }
        }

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
        public bool HasNoResults => HasSearched && IsSearching == false && ErrorMessage == null && Results.Count == 0;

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

        public event EventHandler? ResultsChanged;

        public PeopleSearchViewModel(IClassroomInteraction classroomInteraction)
        {
            _classroomInteraction = classroomInteraction;
        }

        public override void Dispose()
        {
            _searchCancellation?.Cancel();
            base.Dispose();
        }

        /// <summary>
        /// Starts a new search, or clears the results if there's too little text to search for.
        /// </summary>
        public void Search(string text)
        {
            string searchText = text.Trim();
            if (searchText.Length < MinimumSearchLength)
            {
                Clear();
                return;
            }

            _searchCancellation?.Cancel();
            _searchCancellation = new CancellationTokenSource();

            // Not awaited, SearchAfterPauseAsync handles its own errors
            _ = SearchAfterPauseAsync(searchText, _searchCancellation.Token);
        }

        public void Clear()
        {
            _searchCancellation?.Cancel();
            _searchCancellation = null;

            Results = new List<DirectoryUserModel>();
            IsSearching = false;
            ErrorMessage = null;
            HasSearched = false;
        }

        private async Task SearchAfterPauseAsync(string text, CancellationToken cancellationToken)
        {
            try
            {
                await Task.Delay(_typingPause, cancellationToken);

                IsSearching = true;
                List<DirectoryUserModel> results = await _classroomInteraction.SearchUsersAsync(text, cancellationToken);

                Results = results;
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
                Results = new List<DirectoryUserModel>();
                ErrorMessage = ex.Message;
                HasSearched = true;
                IsSearching = false;
            }
        }
    }
}
