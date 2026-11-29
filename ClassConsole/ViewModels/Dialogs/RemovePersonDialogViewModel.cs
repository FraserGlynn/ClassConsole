using ClassConsole.Models;
using ClassConsole.Resources;
using ClassConsole.Services.Google;
using ClassConsole.Stores;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace ClassConsole.ViewModels.Dialogs
{
    /// <summary>
    /// Takes one person out of every classroom, whether they're a teacher or a student there.
    /// Classrooms they weren't in count as done. Owners can't be removed, so those are refused.
    /// </summary>
    public class RemovePersonDialogViewModel : PersonActionDialogViewModel
    {
        private readonly ClassroomsStore _classroomsStore;

        public RemovePersonDialogViewModel(DialogNavigationStore dialogNavigationStore, ClassroomsStore classroomsStore, IClassroomInteraction classroomInteraction, IReadOnlyList<ClassroomModel> classrooms)
            : base(dialogNavigationStore, classroomInteraction, classrooms, Strings.RemovePersonDialog_Search)
        {
            _classroomsStore = classroomsStore;

            Title = Strings.RemovePersonDialog_Title;
            Message = string.Format(Strings.RemovePersonDialog_Message, DisplayText.Classrooms(classrooms.Count));
            ActionText = Strings.RemovePersonDialog_Action;
        }

        protected override async Task ActionAsync(ClassroomModel classroom, CancellationToken cancellationToken)
        {
            DirectoryUserModel person = Person!;

            // Saves asking Google when we already know it would refuse
            if (classroom.OwnerId == person.Id)
            {
                throw new ClassConsoleException(Strings.MemberError_CannotRemoveOwner);
            }

            // We don't know which they are in each classroom, so both are tried. Not being one counts as done.
            await _classroomsStore.RemoveMemberAsync(classroom, ToMember(person, ClassroomRole.Teacher), cancellationToken);
            await _classroomsStore.RemoveMemberAsync(classroom, ToMember(person, ClassroomRole.Student), cancellationToken);
        }

        protected override string GetResultText(int succeededCount) => string.Format(Strings.RemovePersonDialog_Result, PersonEmail, DisplayText.Classrooms(succeededCount));

        protected override string GetFailuresHeading(int failedCount) => string.Format(Strings.RemovePersonDialog_Failures, DisplayText.Classrooms(failedCount));

        private static ClassroomMemberModel ToMember(DirectoryUserModel person, ClassroomRole role)
        {
            return new ClassroomMemberModel
            {
                UserId = person.Id,
                Email = person.Email,
                Name = person.Name,
                Role = role
            };
        }
    }
}
