using Avalonia.Threading;
using ClassConsole.Filtering;
using ClassConsole.Models;
using ClassConsole.Resources;
using ClassConsole.Stores;
using ClassConsole.ViewModels.Dialogs;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Collections.Generic;
using System.Linq;

namespace ClassConsole.ViewModels
{
    /// <summary>
    /// Takes over the top app bar while classrooms are selected. Only selected classrooms that match the filters
    /// are counted or acted on, so nothing happens to a classroom you can't see.
    /// </summary>
    public partial class SelectionBarViewModel : ObservableObject, IDisposable
    {
        private readonly ClassroomsStore _classroomsStore;
        private readonly SelectedClassroomsStore _selectedClassroomsStore;
        private readonly ClassroomFilterManager _filterManager;
        private readonly DialogNavigationStore _dialogNavigationStore;
        private readonly DialogFactory _dialogFactory;

        private List<ClassroomModel> _selectedClassrooms = new();
        private bool _hasAnyToArchive;
        private bool _hasAnyToActivate;
        private bool _isRefreshQueued;

        public bool HasSelection => _selectedClassrooms.Count > 0;

        public string SelectedText => string.Format(Strings.SelectionBar_Selected, _selectedClassrooms.Count);

        public SelectionBarViewModel(ClassroomsStore classroomsStore, SelectedClassroomsStore selectedClassroomsStore, ClassroomFilterManager filterManager, DialogNavigationStore dialogNavigationStore, DialogFactory dialogFactory)
        {
            _classroomsStore = classroomsStore;
            _selectedClassroomsStore = selectedClassroomsStore;
            _filterManager = filterManager;
            _dialogNavigationStore = dialogNavigationStore;
            _dialogFactory = dialogFactory;

            _selectedClassroomsStore.SelectionChanged += Selection_Changed;
            _filterManager.FiltersChanged += Selection_Changed;
            _classroomsStore.ClassroomsChanged += Selection_Changed;
            _classroomsStore.ClassroomUpdated += Selection_Changed;
            _classroomsStore.ClassroomRemoved += Selection_Changed;
        }

        public void Dispose()
        {
            _selectedClassroomsStore.SelectionChanged -= Selection_Changed;
            _filterManager.FiltersChanged -= Selection_Changed;
            _classroomsStore.ClassroomsChanged -= Selection_Changed;
            _classroomsStore.ClassroomUpdated -= Selection_Changed;
            _classroomsStore.ClassroomRemoved -= Selection_Changed;
        }

        [RelayCommand(CanExecute = nameof(HasSelection))]
        private void Edit() => _dialogNavigationStore.Open(_dialogFactory.CreateBulkEditDialog(_selectedClassrooms));

        [RelayCommand(CanExecute = nameof(CanArchive))]
        private void Archive() => _dialogNavigationStore.Open(_dialogFactory.CreateArchiveDialog(GetToArchive()));

        [RelayCommand(CanExecute = nameof(CanActivate))]
        private void Activate() => _dialogNavigationStore.Open(_dialogFactory.CreateActivateDialog(GetToActivate()));

        [RelayCommand(CanExecute = nameof(HasSelection))]
        private void Delete() => _dialogNavigationStore.Open(_dialogFactory.CreateDeleteDialog(_selectedClassrooms));

        [RelayCommand(CanExecute = nameof(HasSelection))]
        private void AddPeople() => _dialogNavigationStore.Open(_dialogFactory.CreateAddPeopleDialog(_selectedClassrooms));

        [RelayCommand(CanExecute = nameof(HasSelection))]
        private void RemovePeople() => _dialogNavigationStore.Open(_dialogFactory.CreateRemovePeopleDialog(_selectedClassrooms));

        [RelayCommand(CanExecute = nameof(HasSelection))]
        private void TransferOwnership() => _dialogNavigationStore.Open(_dialogFactory.CreateTransferOwnershipDialog(_selectedClassrooms));

        [RelayCommand]
        private void ClearSelection() => _selectedClassroomsStore.Clear();

        private bool CanArchive() => _hasAnyToArchive;

        private bool CanActivate() => _hasAnyToActivate;

        // Classrooms already in the state are left out
        private List<ClassroomModel> GetToArchive() => _selectedClassrooms.Where(classroom => classroom.State != ClassroomState.Archived).ToList();

        private List<ClassroomModel> GetToActivate() => _selectedClassrooms.Where(classroom => classroom.State != ClassroomState.Active).ToList();

        // A bulk action changes classrooms one after another, so this waits for a quiet moment and refreshes once
        private void Selection_Changed(object? sender, EventArgs e)
        {
            if (_isRefreshQueued)
            {
                return;
            }

            _isRefreshQueued = true;
            Dispatcher.UIThread.Post(Refresh, DispatcherPriority.Background);
        }

        private void Refresh()
        {
            _isRefreshQueued = false;

            _selectedClassrooms = _classroomsStore.Classrooms
                .Where(classroom => _selectedClassroomsStore.IsSelected(classroom.Id) && _filterManager.Matches(classroom))
                .ToList();

            _hasAnyToArchive = _selectedClassrooms.Any(classroom => classroom.State != ClassroomState.Archived);
            _hasAnyToActivate = _selectedClassrooms.Any(classroom => classroom.State != ClassroomState.Active);

            OnPropertyChanged(nameof(HasSelection));
            OnPropertyChanged(nameof(SelectedText));
            EditCommand.NotifyCanExecuteChanged();
            ArchiveCommand.NotifyCanExecuteChanged();
            ActivateCommand.NotifyCanExecuteChanged();
            DeleteCommand.NotifyCanExecuteChanged();
            AddPeopleCommand.NotifyCanExecuteChanged();
            RemovePeopleCommand.NotifyCanExecuteChanged();
            TransferOwnershipCommand.NotifyCanExecuteChanged();
        }
    }
}
