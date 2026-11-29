using ClassConsole.Models;
using ClassConsole.Services;
using ClassConsole.Services.Google;
using ClassConsole.Services.Settings;
using ClassConsole.Stores;
using System.Collections.Generic;

namespace ClassConsole.ViewModels.Dialogs
{
    /// <summary>
    /// Makes a fresh view model every time a dialog opens.
    /// </summary>
    public class DialogFactory
    {
        private readonly DialogNavigationStore _dialogNavigationStore;
        private readonly ISettingsService _settingsService;
        private readonly GoogleServiceProvider _googleServiceProvider;
        private readonly IFileDialogService _fileDialogService;
        private readonly ClassroomsStore _classroomsStore;
        private readonly IClassroomInteraction _classroomInteraction;

        public DialogFactory(DialogNavigationStore dialogNavigationStore, ISettingsService settingsService, GoogleServiceProvider googleServiceProvider, IFileDialogService fileDialogService, ClassroomsStore classroomsStore, IClassroomInteraction classroomInteraction)
        {
            _dialogNavigationStore = dialogNavigationStore;
            _settingsService = settingsService;
            _googleServiceProvider = googleServiceProvider;
            _fileDialogService = fileDialogService;
            _classroomsStore = classroomsStore;
            _classroomInteraction = classroomInteraction;
        }

        public SettingsDialogViewModel CreateSettingsDialog()
        {
            return new SettingsDialogViewModel(_dialogNavigationStore, _settingsService, _googleServiceProvider, _fileDialogService);
        }

        public BulkEditDialogViewModel CreateBulkEditDialog(IReadOnlyList<ClassroomModel> classrooms)
        {
            return new BulkEditDialogViewModel(_dialogNavigationStore, _classroomsStore, classrooms);
        }

        public ArchiveClassroomsDialogViewModel CreateArchiveDialog(IReadOnlyList<ClassroomModel> classrooms)
        {
            return new ArchiveClassroomsDialogViewModel(_dialogNavigationStore, _classroomsStore, classrooms);
        }

        public ActivateClassroomsDialogViewModel CreateActivateDialog(IReadOnlyList<ClassroomModel> classrooms)
        {
            return new ActivateClassroomsDialogViewModel(_dialogNavigationStore, _classroomsStore, classrooms);
        }

        public DeleteClassroomsDialogViewModel CreateDeleteDialog(IReadOnlyList<ClassroomModel> classrooms)
        {
            return new DeleteClassroomsDialogViewModel(_dialogNavigationStore, _classroomsStore, classrooms);
        }

        public AddPeopleDialogViewModel CreateAddPeopleDialog(IReadOnlyList<ClassroomModel> classrooms)
        {
            return new AddPeopleDialogViewModel(_dialogNavigationStore, _classroomsStore, _classroomInteraction, classrooms);
        }

        public RemovePersonDialogViewModel CreateRemovePersonDialog(IReadOnlyList<ClassroomModel> classrooms)
        {
            return new RemovePersonDialogViewModel(_dialogNavigationStore, _classroomsStore, _classroomInteraction, classrooms);
        }

        public TransferOwnershipDialogViewModel CreateTransferOwnershipDialog(IReadOnlyList<ClassroomModel> classrooms)
        {
            return new TransferOwnershipDialogViewModel(_dialogNavigationStore, _classroomsStore, _classroomInteraction, classrooms);
        }

        public ConfirmDialogViewModel CreateConfirmDialog(string title, string message, string confirmText)
        {
            return new ConfirmDialogViewModel(_dialogNavigationStore, title, message, confirmText);
        }
    }
}
