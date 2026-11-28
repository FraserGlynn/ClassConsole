using ClassConsole.Commands;
using ClassConsole.Resources;
using ClassConsole.Services;
using ClassConsole.Services.Google;
using ClassConsole.Services.Settings;
using ClassConsole.Stores;
using Serilog;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;

namespace ClassConsole.ViewModels
{
    public class ClassroomListViewModel : BaseViewModel
    {
        private static readonly ILogger _logger = Log.ForContext<ClassroomListViewModel>();

        // Each one is three calls to Google
        private const int MaxConcurrentDetailLoads = 5;

        private static readonly IReadOnlyList<ClassroomListItemViewModel> _noRows = new List<ClassroomListItemViewModel>();

        private readonly ClassroomsStore _classroomsStore;
        private readonly IClassroomInteraction _classroomInteraction;
        private readonly ISettingsService _settingsService;

        private readonly RelayCommand _firstPageCommand;
        private readonly RelayCommand _previousPageCommand;
        private readonly RelayCommand _nextPageCommand;
        private readonly RelayCommand _lastPageCommand;

        private List<ClassroomListItemViewModel> _rows = new();
        private CancellationTokenSource? _loadCancellation;
        private CancellationTokenSource? _detailsCancellation;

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

        public bool ShowError => IsLoading == false && ErrorMessage != null;
        public bool ShowNoClassrooms => IsLoading == false && ErrorMessage == null && _classroomsStore.HasLoaded && _rows.Count == 0;
        public bool ShowClassrooms => IsLoading == false && ErrorMessage == null && _rows.Count > 0;

        public IReadOnlyList<ClassroomListItemViewModel> PageRows
        {
            get => Get(_noRows);
            private set => Set(value);
        }

        public int CurrentPage
        {
            get => Get(1);
            private set => Set(value);
        }

        public int PageCount => Math.Max(1, (int)Math.Ceiling(_rows.Count / (double)PageSize));

        public string PageSummary
        {
            get
            {
                if (_rows.Count == 0)
                {
                    return string.Empty;
                }

                int first = ((CurrentPage - 1) * PageSize) + 1;
                int last = Math.Min(CurrentPage * PageSize, _rows.Count);
                return string.Format(Strings.Paging_Summary, first, last, _rows.Count);
            }
        }

        public IReadOnlyList<int> PageSizeOptions { get; } = new List<int> { 25, 50, 100 };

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
                OnPropertyChanged(nameof(PageSize));
                ShowPage(1);
            }
        }

        public AsyncRelayCommand LoadCommand { get; }
        public ICommand CancelLoadCommand { get; }
        public ICommand FirstPageCommand => _firstPageCommand;
        public ICommand PreviousPageCommand => _previousPageCommand;
        public ICommand NextPageCommand => _nextPageCommand;
        public ICommand LastPageCommand => _lastPageCommand;

        public ClassroomListViewModel(ClassroomsStore classroomsStore, IClassroomInteraction classroomInteraction, ISettingsService settingsService)
        {
            _classroomsStore = classroomsStore;
            _classroomInteraction = classroomInteraction;
            _settingsService = settingsService;

            LoadCommand = new AsyncRelayCommand(LoadAsync, () => _classroomInteraction.CanConnect);
            CancelLoadCommand = new RelayCommand(() => _loadCancellation?.Cancel());
            _firstPageCommand = new RelayCommand(() => ShowPage(1), () => CurrentPage > 1);
            _previousPageCommand = new RelayCommand(() => ShowPage(CurrentPage - 1), () => CurrentPage > 1);
            _nextPageCommand = new RelayCommand(() => ShowPage(CurrentPage + 1), () => CurrentPage < PageCount);
            _lastPageCommand = new RelayCommand(() => ShowPage(PageCount), () => CurrentPage < PageCount);

            _classroomsStore.ClassroomsChanged += ClassroomsStore_ClassroomsChanged;
            _classroomInteraction.ConnectionChanged += ClassroomInteraction_ConnectionChanged;
        }

        public override void Dispose()
        {
            _classroomsStore.ClassroomsChanged -= ClassroomsStore_ClassroomsChanged;
            _classroomInteraction.ConnectionChanged -= ClassroomInteraction_ConnectionChanged;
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
                await _classroomsStore.LoadAsync(_settingsService.Current.IncludedStates, progress, _loadCancellation.Token);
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
            _rows = _classroomsStore.Classrooms.Select(classroom => new ClassroomListItemViewModel(classroom)).ToList();
            ShowPage(1);
            RaiseDisplayChanged();
        }

        private void ClassroomInteraction_ConnectionChanged(object? sender, EventArgs e)
        {
            _loadCancellation?.Cancel();
            _classroomsStore.Clear();
            ErrorMessage = null;
            LoadCommand.RaiseCanExecuteChanged();

            if (_classroomInteraction.CanConnect)
            {
                LoadCommand.Execute(null);
            }
        }

        private void ShowPage(int pageNumber)
        {
            CurrentPage = Math.Clamp(pageNumber, 1, PageCount);
            PageRows = _rows.Skip((CurrentPage - 1) * PageSize).Take(PageSize).ToList();

            OnPropertyChanged(nameof(PageCount));
            OnPropertyChanged(nameof(PageSummary));
            _firstPageCommand.RaiseCanExecuteChanged();
            _previousPageCommand.RaiseCanExecuteChanged();
            _nextPageCommand.RaiseCanExecuteChanged();
            _lastPageCommand.RaiseCanExecuteChanged();

            // Anything still loading for the last page isn't needed any more
            _detailsCancellation?.Cancel();
            _detailsCancellation = new CancellationTokenSource();

            // Not awaited so the page shows straight away, LoadPageDetailsAsync handles its own errors
            _ = LoadPageDetailsAsync(PageRows, _detailsCancellation.Token);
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
            OnPropertyChanged(nameof(ShowClassrooms));
        }
    }
}
