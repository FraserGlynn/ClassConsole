using Avalonia.Collections;
using Avalonia.Threading;
using ClassConsole.Commands;
using ClassConsole.Filtering;
using ClassConsole.Models;
using ClassConsole.Resources;
using ClassConsole.Services;
using ClassConsole.Services.Google;
using ClassConsole.Services.Settings;
using ClassConsole.Stores;
using CommunityToolkit.Mvvm.ComponentModel;
using Serilog;
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;

namespace ClassConsole.ViewModels
{
    public partial class ClassroomListViewModel : BaseViewModel
    {
        private static readonly ILogger _logger = Log.ForContext<ClassroomListViewModel>();

        // Each one is three calls to Google
        private const int MaxConcurrentDetailLoads = 5;

        private readonly ClassroomsStore _classroomsStore;
        private readonly SelectedClassroomsStore _selectedClassroomsStore;
        private readonly IClassroomInteraction _classroomInteraction;
        private readonly ISettingsService _settingsService;
        private readonly ClassroomFilterManager _filterManager;

        private readonly RelayCommand _firstPageCommand;
        private readonly RelayCommand _previousPageCommand;
        private readonly RelayCommand _nextPageCommand;
        private readonly RelayCommand _lastPageCommand;

        private List<ClassroomListItemViewModel> _allRows = new();
        private List<ClassroomListItemViewModel> _pageRows = new();
        private CancellationTokenSource? _loadCancellation;
        private CancellationTokenSource? _detailsCancellation;
        private bool _isRefreshQueued;

        public bool IsLoading
        {
            get => Get<bool>();
            private set
            {
                if (Set(value))
                {
                    RaiseDisplayChanged();
                }
            }
        }

        public int LoadedCount
        {
            get => Get<int>();
            private set
            {
                if (Set(value))
                {
                    OnPropertyChanged(nameof(LoadingText));
                }
            }
        }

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

        public string? ErrorMessage
        {
            get => Get<string?>();
            private set
            {
                if (Set(value))
                {
                    RaiseDisplayChanged();
                }
            }
        }

        /// <summary>
        /// The classroom shown in the side sheet. Its row is the grid's selected row, and nothing else is.
        /// </summary>
        public ClassroomModel? OpenClassroom
        {
            get => Get<ClassroomModel?>();
            set
            {
                if (Set(value))
                {
                    SyncOpenRow();
                }
            }
        }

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
                List<ClassroomListItemViewModel> matchingRows = GetMatchingRows();
                int selectedCount = matchingRows.Count(row => row.IsSelected);

                if (selectedCount == 0)
                {
                    return false;
                }

                if (selectedCount == matchingRows.Count)
                {
                    return true;
                }

                return null;
            }
            set
            {
                IEnumerable<string> matchingIds = GetMatchingRows().Select(row => row.Classroom.Id);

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

        public IReadOnlyList<PageSizeOptionViewModel> PageSizeOptions
        {
            get => Get<IReadOnlyList<PageSizeOptionViewModel>>(Array.Empty<PageSizeOptionViewModel>());
            private set => Set(value);
        }

        public bool IsPageSizeMenuOpen
        {
            get => Get<bool>();
            set
            {
                if (Set(value) && value)
                {
                    // Made afresh each time so the current size is the one shown selected
                    PageSizeOptions = _pageSizes.Select(size => new PageSizeOptionViewModel(size, size == PageSize, PickPageSize)).ToList();
                }
            }
        }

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

        public AsyncRelayCommand LoadCommand { get; }
        public ICommand CancelLoadCommand { get; }
        public ICommand FirstPageCommand => _firstPageCommand;
        public ICommand PreviousPageCommand => _previousPageCommand;
        public ICommand NextPageCommand => _nextPageCommand;
        public ICommand LastPageCommand => _lastPageCommand;
        public ICommand OpenClassroomCommand { get; }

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

            LoadCommand = new AsyncRelayCommand(LoadAsync, () => _classroomInteraction.CanConnect);
            CancelLoadCommand = new RelayCommand(() => _loadCancellation?.Cancel());
            _firstPageCommand = new RelayCommand(() => Rows.MoveToFirstPage(), () => CurrentPage > 1);
            _previousPageCommand = new RelayCommand(() => Rows.MoveToPreviousPage(), () => CurrentPage > 1);
            _nextPageCommand = new RelayCommand(() => Rows.MoveToNextPage(), () => CurrentPage < PageCount);
            _lastPageCommand = new RelayCommand(() => Rows.MoveToLastPage(), () => CurrentPage < PageCount);
            OpenClassroomCommand = new RelayCommand(RaiseClassroomOpened);

            _classroomsStore.ClassroomsChanged += ClassroomsStore_ClassroomsChanged;
            _classroomsStore.ClassroomUpdated += ClassroomsStore_ClassroomUpdated;
            _classroomsStore.ClassroomRemoved += ClassroomsStore_ClassroomRemoved;
            _selectedClassroomsStore.SelectionChanged += SelectedClassroomsStore_SelectionChanged;
            _classroomInteraction.ConnectionChanged += ClassroomInteraction_ConnectionChanged;
            _filterManager.FiltersChanged += FilterManager_FiltersChanged;
        }

        public override void Dispose()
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
            base.Dispose();
        }

        private async Task LoadAsync()
        {
            _loadCancellation = new CancellationTokenSource();
            ErrorMessage = null;
            LoadedCount = 0;
            IsLoading = true;

            // Progress reports back on the UI thread so this is safe
            Progress<int> progress = new(count => LoadedCount = count);

            try
            {
                await _classroomsStore.LoadAsync(_filterManager.BuildQuery(), progress, _loadCancellation.Token);
                _logger.Information("Loaded {Count} classrooms", _classroomsStore.Classrooms.Count);
            }
            catch (OperationCanceledException)
            {
                ErrorMessage = Strings.ClassroomList_LoadCancelled;
            }
            catch (ClassConsoleException ex)
            {
                _logger.Error(ex, "Couldn't load classrooms");
                ErrorMessage = ex.Message;
            }
            finally
            {
                IsLoading = false;
            }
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
                PageContentsChanged();
            }, DispatcherPriority.Background);
        }

        private void PickPageSize(int size)
        {
            PageSize = size;
            IsPageSizeMenuOpen = false;
        }

        private void RaiseClassroomOpened(object? parameter)
        {
            if (parameter is ClassroomListItemViewModel row)
            {
                ClassroomOpened?.Invoke(this, new ClassroomEventArgs(row.Classroom));
            }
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

        private List<ClassroomListItemViewModel> GetMatchingRows()
        {
            return _allRows.Where(row => _filterManager.Matches(row.Classroom)).ToList();
        }

        private void ClassroomInteraction_ConnectionChanged(object? sender, EventArgs e)
        {
            _loadCancellation?.Cancel();
            _selectedClassroomsStore.Clear();
            _classroomsStore.Clear();
            ErrorMessage = null;
            LoadCommand.RaiseCanExecuteChanged();

            if (_classroomInteraction.CanConnect)
            {
                LoadCommand.Execute(null);
            }
        }

        private void FilterManager_FiltersChanged(object? sender, FiltersChangedEventArgs e)
        {
            if (e.IsQueryChanged)
            {
                _loadCancellation?.Cancel();
                LoadCommand.Execute(null);
                return;
            }

            Rows.Refresh();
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

            _firstPageCommand.RaiseCanExecuteChanged();
            _previousPageCommand.RaiseCanExecuteChanged();
            _nextPageCommand.RaiseCanExecuteChanged();
            _lastPageCommand.RaiseCanExecuteChanged();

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
