using ClassConsole.Models;
using ClassConsole.Services;
using ClassConsole.Services.Google;
using ClassConsole.Services.Settings;
using ClassConsole.Services.Updates;
using ClassConsole.Stores;
using System;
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
        private readonly IDirectoryInteraction _directoryInteraction;
        private readonly UserPhotoStore _userPhotoStore;
        private readonly IUpdateService _updateService;

        public DialogFactory(DialogNavigationStore dialogNavigationStore, ISettingsService settingsService, GoogleServiceProvider googleServiceProvider, IFileDialogService fileDialogService, ClassroomsStore classroomsStore, IDirectoryInteraction directoryInteraction, UserPhotoStore userPhotoStore, IUpdateService updateService)
        {
            _dialogNavigationStore = dialogNavigationStore;
            _settingsService = settingsService;
            _googleServiceProvider = googleServiceProvider;
            _fileDialogService = fileDialogService;
            _classroomsStore = classroomsStore;
            _directoryInteraction = directoryInteraction;
            _userPhotoStore = userPhotoStore;
            _updateService = updateService;
        }

        public SettingsDialogViewModel CreateSettingsDialog()
        {
            return new SettingsDialogViewModel(_dialogNavigationStore, _settingsService, _googleServiceProvider, _fileDialogService, _updateService);
        }

        public UpdateAvailableDialogViewModel CreateUpdateAvailableDialog()
        {
            return new UpdateAvailableDialogViewModel(_dialogNavigationStore, _updateService);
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
            return new AddPeopleDialogViewModel(_dialogNavigationStore, _classroomsStore, _directoryInteraction, _userPhotoStore, classrooms);
        }

        public RemovePeopleDialogViewModel CreateRemovePeopleDialog(IReadOnlyList<ClassroomModel> classrooms)
        {
            return new RemovePeopleDialogViewModel(_dialogNavigationStore, _classroomsStore, _directoryInteraction, _userPhotoStore, classrooms);
        }

        public TransferOwnershipDialogViewModel CreateTransferOwnershipDialog(IReadOnlyList<ClassroomModel> classrooms)
        {
            return new TransferOwnershipDialogViewModel(_dialogNavigationStore, _classroomsStore, _directoryInteraction, _userPhotoStore, classrooms);
        }

        /// <summary>
        /// Adds teachers or students to one classroom. added is called for each person as soon as Google has added them.
        /// </summary>
        public AddClassroomMembersDialogViewModel CreateAddMembersDialog(ClassroomModel classroom, ClassroomRole role, IReadOnlyList<ClassroomMemberModel> currentMembers, Action<ClassroomMemberModel> added)
        {
            return new AddClassroomMembersDialogViewModel(_dialogNavigationStore, _classroomsStore, _directoryInteraction, _userPhotoStore, classroom, role, currentMembers, added);
        }

        public ConfirmDialogViewModel CreateConfirmDialog(string title, string message, string confirmText)
        {
            return new ConfirmDialogViewModel(_dialogNavigationStore, title, message, confirmText);
        }
    }
}
