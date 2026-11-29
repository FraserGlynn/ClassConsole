using ClassConsole.Commands;
using ClassConsole.Filtering;
using ClassConsole.Models;
using ClassConsole.Resources;
using ClassConsole.Stores;
using ClassConsole.ViewModels.Dialogs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Input;

namespace ClassConsole.ViewModels
{
    /// <summary>
    /// Takes over the top app bar while classrooms are selected. Only selected classrooms that match the filters
    /// are counted or acted on, so nothing happens to a classroom you can't see.
    /// </summary>
    public class SelectionBarViewModel : BaseViewModel
    {
        private readonly ClassroomsStore _classroomsStore;
        private readonly SelectedClassroomsStore _selectedClassroomsStore;
        private readonly ClassroomFilterManager _filterManager;
        private readonly DialogNavigationStore _dialogNavigationStore;
        private readonly DialogFactory _dialogFactory;

        private readonly RelayCommand _editCommand;
        private readonly RelayCommand _archiveCommand;
        private readonly RelayCommand _activateCommand;
        private readonly RelayCommand _deleteCommand;
        private readonly RelayCommand _addPeopleCommand;
        private readonly RelayCommand _removePersonCommand;
        private readonly RelayCommand _transferOwnershipCommand;

        private List<ClassroomModel> _selectedClassrooms = new();

        public bool HasSelection => _selectedClassrooms.Count > 0;

        public string SelectedText => string.Format(Strings.SelectionBar_Selected, _selectedClassrooms.Count);

        public ICommand EditCommand => _editCommand;
        public ICommand ArchiveCommand => _archiveCommand;
        public ICommand ActivateCommand => _activateCommand;
        public ICommand DeleteCommand => _deleteCommand;
        public ICommand AddPeopleCommand => _addPeopleCommand;
        public ICommand RemovePersonCommand => _removePersonCommand;
        public ICommand TransferOwnershipCommand => _transferOwnershipCommand;
        public ICommand ClearSelectionCommand { get; }

        public SelectionBarViewModel(ClassroomsStore classroomsStore, SelectedClassroomsStore selectedClassroomsStore, ClassroomFilterManager filterManager, DialogNavigationStore dialogNavigationStore, DialogFactory dialogFactory)
        {
            _classroomsStore = classroomsStore;
            _selectedClassroomsStore = selectedClassroomsStore;
            _filterManager = filterManager;
            _dialogNavigationStore = dialogNavigationStore;
            _dialogFactory = dialogFactory;

            _editCommand = new RelayCommand(Edit, () => HasSelection);
            _archiveCommand = new RelayCommand(Archive, () => GetToArchive().Count > 0);
            _activateCommand = new RelayCommand(Activate, () => GetToActivate().Count > 0);
            _deleteCommand = new RelayCommand(Delete, () => HasSelection);
            _addPeopleCommand = new RelayCommand(AddPeople, () => HasSelection);
            _removePersonCommand = new RelayCommand(RemovePerson, () => HasSelection);
            _transferOwnershipCommand = new RelayCommand(TransferOwnership, () => HasSelection);
            ClearSelectionCommand = new RelayCommand(_selectedClassroomsStore.Clear);

            _selectedClassroomsStore.SelectionChanged += Selection_Changed;
            _filterManager.FiltersChanged += Selection_Changed;
            _classroomsStore.ClassroomsChanged += Selection_Changed;
            _classroomsStore.ClassroomUpdated += Selection_Changed;
            _classroomsStore.ClassroomRemoved += Selection_Changed;
        }

        public override void Dispose()
        {
            _selectedClassroomsStore.SelectionChanged -= Selection_Changed;
            _filterManager.FiltersChanged -= Selection_Changed;
            _classroomsStore.ClassroomsChanged -= Selection_Changed;
            _classroomsStore.ClassroomUpdated -= Selection_Changed;
            _classroomsStore.ClassroomRemoved -= Selection_Changed;
            base.Dispose();
        }

        private void Edit() => _dialogNavigationStore.Open(_dialogFactory.CreateBulkEditDialog(_selectedClassrooms));

        private void Archive() => _dialogNavigationStore.Open(_dialogFactory.CreateArchiveDialog(GetToArchive()));

        private void Activate() => _dialogNavigationStore.Open(_dialogFactory.CreateActivateDialog(GetToActivate()));

        private void Delete() => _dialogNavigationStore.Open(_dialogFactory.CreateDeleteDialog(_selectedClassrooms));

        private void AddPeople() => _dialogNavigationStore.Open(_dialogFactory.CreateAddPeopleDialog(_selectedClassrooms));

        private void RemovePerson() => _dialogNavigationStore.Open(_dialogFactory.CreateRemovePersonDialog(_selectedClassrooms));

        private void TransferOwnership() => _dialogNavigationStore.Open(_dialogFactory.CreateTransferOwnershipDialog(_selectedClassrooms));

        // Classrooms already in the state are left out
        private List<ClassroomModel> GetToArchive() => _selectedClassrooms.Where(classroom => classroom.State != ClassroomState.Archived).ToList();

        private List<ClassroomModel> GetToActivate() => _selectedClassrooms.Where(classroom => classroom.State != ClassroomState.Active).ToList();

        private void Selection_Changed(object? sender, EventArgs e)
        {
            _selectedClassrooms = _classroomsStore.Classrooms
                .Where(classroom => _selectedClassroomsStore.IsSelected(classroom.Id) && _filterManager.Matches(classroom))
                .ToList();

            OnPropertyChanged(nameof(HasSelection));
            OnPropertyChanged(nameof(SelectedText));
            _editCommand.RaiseCanExecuteChanged();
            _archiveCommand.RaiseCanExecuteChanged();
            _activateCommand.RaiseCanExecuteChanged();
            _deleteCommand.RaiseCanExecuteChanged();
            _addPeopleCommand.RaiseCanExecuteChanged();
            _removePersonCommand.RaiseCanExecuteChanged();
            _transferOwnershipCommand.RaiseCanExecuteChanged();
        }
    }
}
