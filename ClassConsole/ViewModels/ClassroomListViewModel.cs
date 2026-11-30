using Avalonia.Collections;
using Avalonia.Threading;
using ClassConsole.Filtering;
using ClassConsole.Models;
using ClassConsole.Resources;
using ClassConsole.Services;
using ClassConsole.Services.Google;
using ClassConsole.Services.Settings;
using ClassConsole.Stores;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Serilog;
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ClassConsole.ViewModels
{
    public partial class ClassroomListViewModel : ObservableObject, IDisposable
    {
        private static readonly ILogger _logger = Log.ForContext<ClassroomListViewModel>();

        // Each one is three calls to Google
        private const int MaxConcurrentDetailLoads = 5;

        private readonly ClassroomsStore _classroomsStore;
        private readonly SelectedClassroomsStore _selectedClassroomsStore;
        private readonly IClassroomInteraction _classroomInteraction;
        private readonly ISettingsService _settingsService;
        private readonly ClassroomFilterManager _filterManager;

        private List<ClassroomListItemViewModel> _allRows = new();
        private List<ClassroomListItemViewModel> _pageRows = new();

        // Every row that matches the filters, on any page. Only worked out again when the rows or filters change.
        private List<ClassroomListItemViewModel> _matchingRows = new();
        private CancellationTokenSource? _loadCancellation;
        private CancellationTokenSource? _detailsCancellation;
        private bool _isRefreshQueued;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(ShowError), nameof(ShowNoClassrooms), nameof(ShowNoMatches), nameof(ShowClassrooms))]
        public partial bool IsLoading { get; private set; }

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(LoadingText))]
        public partial int LoadedCount { get; private set; }

        public string LoadingText
        {
            get
            {
                if (LoadedCount == 0)
                {
                    return Strings.ClassroomList_Loading;
                }

                return string.Format(Strings.ClassroomList_LoadedCount, LoadedCount);
            }
        }

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(ShowError), nameof(ShowNoClassrooms), nameof(ShowNoMatches), nameof(ShowClassrooms))]
        public partial string? ErrorMessage { get; private set; }

        /// <summary>
        /// The classroom shown in the side sheet. Its row is the grid's selected row, and nothing else is.
        /// </summary>
        [ObservableProperty]
        public partial ClassroomModel? OpenClassroom { get; set; }

        /// <summary>
        /// The open classroom's row if it's on this page, which should be the only selected row.
        /// </summary>
        public ClassroomListItemViewModel? OpenRow
        {
            get
            {
                if (OpenClassroom == null)
                {
                    return null;
                }

                // Matched by id, as a reload makes new classroom models
                return Rows.Cast<ClassroomListItemViewModel>().FirstOrDefault(row => row.Classroom.Id == OpenClassroom.Id);
            }
        }

        /// <summary>
        /// Pages, filters and sorts every classroom. Sorting from the grid's headers covers every page.
        /// </summary>
        [ObservableProperty]
        public partial DataGridCollectionView Rows { get; private set; }

        private int MatchingCount => Rows.TotalItemCount;

        public bool ShowError => IsLoading == false && ErrorMessage != null;
        public bool ShowNoClassrooms => IsLoading == false && ErrorMessage == null && _classroomsStore.HasLoaded && _allRows.Count == 0;
        public bool ShowNoMatches => IsLoading == false && ErrorMessage == null && _allRows.Count > 0 && MatchingCount == 0;
        public bool ShowClassrooms => IsLoading == false && ErrorMessage == null && MatchingCount > 0;

        public int CurrentPage => Rows.PageIndex + 1;

        public int PageCount => Math.Max(1, (int)Math.Ceiling(MatchingCount / (double)PageSize));

        public string PageSummary
        {
            get
            {
                if (MatchingCount == 0)
                {
                    return string.Empty;
                }

                int first = ((CurrentPage - 1) * PageSize) + 1;
                int last = Math.Min(CurrentPage * PageSize, MatchingCount);
                return string.Format(Strings.Paging_Summary, first, last, MatchingCount);
            }
        }

        /// <summary>
        /// The header checkbox. Null when only some of the matching classrooms are selected.
        /// </summary>
        public bool? IsAllSelected
        {
            get
            {
                int selectedCount = _matchingRows.Count(row => row.IsSelected);

                if (selectedCount == 0)
                {
                    return false;
                }

                if (selectedCount == _matchingRows.Count)
                {
                    return true;
                }

                return null;
            }
            set
            {
                IEnumerable<string> matchingIds = _matchingRows.Select(row => row.Classroom.Id);

                if (value == true)
                {
                    _selectedClassroomsStore.Select(matchingIds);
                }
                else
                {
                    _selectedClassroomsStore.Deselect(matchingIds);
                }

                OnPropertyChanged();
            }
        }

        private static readonly int[] _pageSizes = { 25, 50, 100 };

        [ObservableProperty]
        public partial IReadOnlyList<PageSizeOptionViewModel> PageSizeOptions { get; private set; } = Array.Empty<PageSizeOptionViewModel>();

        [ObservableProperty]
        public partial bool IsPageSizeMenuOpen { get; set; }

        public int PageSize
        {
            get
            {
                return _settingsService.Current.PageSize;
            }
            set
            {
                if (value == PageSize || value < 1)
                {
                    return;
                }

                _settingsService.Update(settings => settings.PageSize = value);
                Rows.PageSize = value;
                OnPropertyChanged(nameof(PageSize));
            }
        }

        /// <summary>
        /// Raised when a row is clicked, to show that classroom's details.
        /// </summary>
        public event EventHandler<ClassroomEventArgs>? ClassroomOpened;

        public ClassroomListViewModel(ClassroomsStore classroomsStore, SelectedClassroomsStore selectedClassroomsStore, IClassroomInteraction classroomInteraction, ISettingsService settingsService, ClassroomFilterManager filterManager)
        {
            _classroomsStore = classroomsStore;
            _selectedClassroomsStore = selectedClassroomsStore;
            _classroomInteraction = classroomInteraction;
            _settingsService = settingsService;
            _filterManager = filterManager;

            Rows = new DataGridCollectionView(_allRows);

            _classroomsStore.ClassroomsChanged += ClassroomsStore_ClassroomsChanged;
            _classroomsStore.ClassroomUpdated += ClassroomsStore_ClassroomUpdated;
            _classroomsStore.ClassroomRemoved += ClassroomsStore_ClassroomRemoved;
            _selectedClassroomsStore.SelectionChanged += SelectedClassroomsStore_SelectionChanged;
            _classroomInteraction.ConnectionChanged += ClassroomInteraction_ConnectionChanged;
            _filterManager.FiltersChanged += FilterManager_FiltersChanged;
        }

        public void Dispose()
        {
            _classroomsStore.ClassroomsChanged -= ClassroomsStore_ClassroomsChanged;
            _classroomsStore.ClassroomUpdated -= ClassroomsStore_ClassroomUpdated;
            _classroomsStore.ClassroomRemoved -= ClassroomsStore_ClassroomRemoved;
            _selectedClassroomsStore.SelectionChanged -= SelectedClassroomsStore_SelectionChanged;
            _classroomInteraction.ConnectionChanged -= ClassroomInteraction_ConnectionChanged;
            _filterManager.FiltersChanged -= FilterManager_FiltersChanged;
            UnsubscribeFromRows(Rows);
            _loadCancellation?.Cancel();
            _detailsCancellation?.Cancel();
        }

        partial void OnOpenClassroomChanged(ClassroomModel? value) => SyncOpenRow();

        partial void OnIsPageSizeMenuOpenChanged(bool value)
        {
            if (value)
            {
                // Made afresh each time so the current size is the one shown selected
                PageSizeOptions = _pageSizes.Select(size => new PageSizeOptionViewModel(size, size == PageSize, PickPageSize)).ToList();
            }
        }

        // A filter change can start a new load while the last one is still finishing, so only the newest load updates what's shown
        [RelayCommand(CanExecute = nameof(CanLoad))]
        private async Task LoadAsync()
        {
            // Stops any load still running. Its own finally block tidies up after it.
            _loadCancellation?.Cancel();

            CancellationTokenSource cancellation = new();
            _loadCancellation = cancellation;

            ErrorMessage = null;
            LoadedCount = 0;
            IsLoading = true;

            // Progress reports back on the UI thread so this is safe
            Progress<int> progress = new(count =>
            {
                if (cancellation == _loadCancellation)
                {
                    LoadedCount = count;
                }
            });

            try
            {
                await _classroomsStore.LoadAsync(_filterManager.BuildQuery(), progress, cancellation.Token);
                _logger.Information("Loaded {Count} classrooms", _classroomsStore.Classrooms.Count);
            }
            catch (OperationCanceledException) when (cancellation == _loadCancellation)
            {
                // Only Cancel being pressed gets here, not a newer load taking over
                ErrorMessage = Strings.ClassroomList_LoadCancelled;
            }
            catch (OperationCanceledException)
            {
                // A newer load has taken over, so everything's left to it
            }
            catch (ClassConsoleException ex) when (cancellation == _loadCancellation)
            {
                _logger.Error(ex, "Couldn't load classrooms");
                ErrorMessage = ex.Message;
            }
            catch (ClassConsoleException ex)
            {
                _logger.Warning(ex, "A load that had been replaced failed");
            }
            finally
            {
                if (cancellation == _loadCancellation)
                {
                    IsLoading = false;
                    _loadCancellation = null;
                }

                cancellation.Dispose();
            }
        }

        private bool CanLoad() => _classroomInteraction.CanConnect;

        [RelayCommand]
        private void CancelLoad() => _loadCancellation?.Cancel();

        [RelayCommand(CanExecute = nameof(CanMoveBack))]
        private void FirstPage() => Rows.MoveToFirstPage();

        [RelayCommand(CanExecute = nameof(CanMoveBack))]
        private void PreviousPage() => Rows.MoveToPreviousPage();

        [RelayCommand(CanExecute = nameof(CanMoveForward))]
        private void NextPage() => Rows.MoveToNextPage();

        [RelayCommand(CanExecute = nameof(CanMoveForward))]
        private void LastPage() => Rows.MoveToLastPage();

        private bool CanMoveBack() => CurrentPage > 1;

        private bool CanMoveForward() => CurrentPage < PageCount;

        // Named so it doesn't clash with OpenClassroom
        [RelayCommand]
        private void OpenClassroomRow(ClassroomListItemViewModel row)
        {
            ClassroomOpened?.Invoke(this, new ClassroomEventArgs(row.Classroom));
        }

        private void ClassroomsStore_ClassroomsChanged(object? sender, EventArgs e)
        {
            _allRows = _classroomsStore.Classrooms.Select(classroom => new ClassroomListItemViewModel(classroom, _selectedClassroomsStore)).ToList();

            DataGridCollectionView oldRows = Rows;
            UnsubscribeFromRows(oldRows);

            DataGridCollectionView newRows = new(_allRows)
            {
                PageSize = PageSize,
                Filter = row => _filterManager.Matches(((ClassroomListItemViewModel)row).Classroom)
            };

            // Keeping the sort the same after a reload
            foreach (DataGridSortDescription sortDescription in oldRows.SortDescriptions)
            {
                newRows.SortDescriptions.Add(sortDescription);
            }

            newRows.CollectionChanged += Rows_CollectionChanged;
            newRows.PageChanged += Rows_PageChanged;
            newRows.SortDescriptions.CollectionChanged += SortDescriptions_CollectionChanged;

            Rows = newRows;
            RefreshMatchingRows();
            PageContentsChanged();
        }

        private void ClassroomsStore_ClassroomUpdated(object? sender, ClassroomEventArgs e)
        {
            ClassroomListItemViewModel? row = _allRows.Find(row => row.Classroom == e.Classroom);
            row?.Refresh();

            // The change might mean it sorts differently or no longer matches the filters
            QueueRefresh();
        }

        private void ClassroomsStore_ClassroomRemoved(object? sender, ClassroomEventArgs e)
        {
            _allRows.RemoveAll(row => row.Classroom == e.Classroom);
            _matchingRows.RemoveAll(row => row.Classroom == e.Classroom);
            _selectedClassroomsStore.Deselect(new[] { e.Classroom.Id });
            QueueRefresh();
        }

        private void SelectedClassroomsStore_SelectionChanged(object? sender, EventArgs e)
        {
            foreach (ClassroomListItemViewModel row in _pageRows)
            {
                row.RefreshSelection();
            }

            OnPropertyChanged(nameof(IsAllSelected));
        }

        // A bulk action changes classrooms one after another, so this waits for a quiet moment and refreshes once
        private void QueueRefresh()
        {
            if (_isRefreshQueued)
            {
                return;
            }

            _isRefreshQueued = true;
            Dispatcher.UIThread.Post(() =>
            {
                _isRefreshQueued = false;
                Rows.Refresh();
                RefreshMatchingRows();
                PageContentsChanged();
            }, DispatcherPriority.Background);
        }

        private void PickPageSize(int size)
        {
            PageSize = size;
            IsPageSizeMenuOpen = false;
        }

        // Selects the open classroom's row, or no row when the side sheet is closed or the row isn't on this page
        private void SyncOpenRow()
        {
            ClassroomListItemViewModel? openRow = OpenRow;
            if (Rows.CurrentItem == openRow)
            {
                return;
            }

            if (openRow == null)
            {
                Rows.MoveCurrentToPosition(-1);
            }
            else
            {
                Rows.MoveCurrentTo(openRow);
            }
        }

        private void RefreshMatchingRows()
        {
            _matchingRows = _allRows.Where(row => _filterManager.Matches(row.Classroom)).ToList();
        }

        private void ClassroomInteraction_ConnectionChanged(object? sender, EventArgs e)
        {
            _loadCancellation?.Cancel();
            _selectedClassroomsStore.Clear();
            _classroomsStore.Clear();
            ErrorMessage = null;
            LoadCommand.NotifyCanExecuteChanged();

            if (_classroomInteraction.CanConnect)
            {
                LoadCommand.Execute(null);
            }
        }

        private void FilterManager_FiltersChanged(object? sender, FiltersChangedEventArgs e)
        {
            if (e.IsQueryChanged)
            {
                // Runs even while a load is still going, as LoadAsync cancels the old one
                LoadCommand.Execute(null);
                return;
            }

            Rows.Refresh();
            RefreshMatchingRows();
            Rows.MoveToFirstPage();
            PageContentsChanged();
        }

        private void Rows_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e) => PageContentsChanged();

        private void Rows_PageChanged(object? sender, EventArgs e) => PageContentsChanged();

        // Sorting starts again from the first page
        private void SortDescriptions_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e) => Rows.MoveToFirstPage();

        private void UnsubscribeFromRows(DataGridCollectionView rows)
        {
            rows.CollectionChanged -= Rows_CollectionChanged;
            rows.PageChanged -= Rows_PageChanged;
            rows.SortDescriptions.CollectionChanged -= SortDescriptions_CollectionChanged;
        }

        private void PageContentsChanged()
        {
            OnPropertyChanged(nameof(CurrentPage));
            OnPropertyChanged(nameof(PageCount));
            OnPropertyChanged(nameof(PageSummary));
            OnPropertyChanged(nameof(IsAllSelected));
            RaiseDisplayChanged();

            FirstPageCommand.NotifyCanExecuteChanged();
            PreviousPageCommand.NotifyCanExecuteChanged();
            NextPageCommand.NotifyCanExecuteChanged();
            LastPageCommand.NotifyCanExecuteChanged();

            // The view picks the first row as "current" on every change, which the grid shows as selected
            SyncOpenRow();

            // Only the rows on the current page are listed when the view is paged
            List<ClassroomListItemViewModel> pageRows = Rows.Cast<ClassroomListItemViewModel>().ToList();
            if (pageRows.SequenceEqual(_pageRows))
            {
                return;
            }

            _pageRows = pageRows;

            // Anything still loading for the last page isn't needed any more
            _detailsCancellation?.Cancel();
            _detailsCancellation = new CancellationTokenSource();

            // Not awaited so the page shows straight away, LoadPageDetailsAsync handles its own errors
            _ = LoadPageDetailsAsync(pageRows, _detailsCancellation.Token);
        }

        private async Task LoadPageDetailsAsync(IReadOnlyList<ClassroomListItemViewModel> rows, CancellationToken cancellationToken)
        {
            List<ClassroomListItemViewModel> rowsWithoutDetails = rows.Where(row => row.Classroom.HasDetails == false).ToList();
            if (rowsWithoutDetails.Count == 0)
            {
                return;
            }

            try
            {
                using (SemaphoreService semaphore = new(MaxConcurrentDetailLoads))
                {
                    await semaphore.RunAsync(rowsWithoutDetails, async row =>
                    {
                        try
                        {
                            await _classroomInteraction.LoadDetailsAsync(row.Classroom, cancellationToken);
                            row.RefreshDetails();
                        }
                        catch (ClassConsoleException ex)
                        {
                            _logger.Warning(ex, "Couldn't load details for classroom {ClassroomId}", row.Classroom.Id);
                            row.DetailsFailed();
                        }
                    }, cancellationToken);
                }
            }
            catch (OperationCanceledException)
            {
                // The page changed before everything loaded, which is fine
            }
        }

        private void RaiseDisplayChanged()
        {
            OnPropertyChanged(nameof(ShowError));
            OnPropertyChanged(nameof(ShowNoClassrooms));
            OnPropertyChanged(nameof(ShowNoMatches));
            OnPropertyChanged(nameof(ShowClassrooms));
        }
    }
}
