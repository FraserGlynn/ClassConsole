using ClassConsole.Models;
using ClassConsole.Resources;
using ClassConsole.Services.Google;
using ClassConsole.Stores;
using CommunityToolkit.Mvvm.ComponentModel;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace ClassConsole.ViewModels.Dialogs
{
    /// <summary>
    /// Makes one person the owner of every classroom, e.g. when a teacher leaves. They're added as a teacher first
    /// if they aren't one already. The previous owner stays on as a teacher unless they're to be removed too.
    /// </summary>
    public partial class TransferOwnershipDialogViewModel : PersonActionDialogViewModel
    {
        private readonly ClassroomsStore _classroomsStore;

        [ObservableProperty]
        public partial bool IsRemovingPreviousOwner { get; set; }

        public TransferOwnershipDialogViewModel(DialogNavigationStore dialogNavigationStore, ClassroomsStore classroomsStore, IDirectoryInteraction directoryInteraction, UserPhotoStore userPhotoStore, IReadOnlyList<ClassroomModel> classrooms)
            : base(dialogNavigationStore, directoryInteraction, userPhotoStore, classrooms, Strings.TransferOwnershipDialog_Search)
        {
            _classroomsStore = classroomsStore;

            Title = Strings.TransferOwnershipDialog_Title;
            Message = string.Format(Strings.TransferOwnershipDialog_Message, DisplayText.Classrooms(classrooms.Count));
            ActionText = Strings.TransferOwnershipDialog_Action;
        }

        protected override async Task ActionAsync(ClassroomModel classroom, CancellationToken cancellationToken)
        {
            string previousOwnerId = classroom.OwnerId;
            string previousOwnerEmail = classroom.OwnerEmail ?? string.Empty;

            ClassroomMemberModel newOwner = await _classroomsStore.TransferOwnershipAsync(classroom, Person!.Email, cancellationToken);

            if (IsRemovingPreviousOwner && previousOwnerId != newOwner.UserId)
            {
                ClassroomMemberModel previousOwner = new()
                {
                    UserId = previousOwnerId,
                    Email = previousOwnerEmail,
                    Role = ClassroomRole.Teacher
                };

                // The transfer has already happened by now, so the message must say it was only the removal that failed
                try
                {
                    await _classroomsStore.RemoveMemberAsync(classroom, previousOwner, cancellationToken);
                }
                catch (ClassConsoleException ex)
                {
                    throw new ClassConsoleException(string.Format(Strings.TransferOwnershipDialog_PreviousOwnerNotRemoved, ex.Message), ex);
                }
            }
        }

        protected override string GetResultText(int succeededCount) => string.Format(Strings.TransferOwnershipDialog_Result, PersonEmail, DisplayText.Classrooms(succeededCount));

        protected override string GetFailuresHeading(int failedCount) => string.Format(Strings.TransferOwnershipDialog_Failures, DisplayText.Classrooms(failedCount));
    }
}
