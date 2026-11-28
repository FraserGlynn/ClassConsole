using ClassConsole.Models;
using ClassConsole.Resources;
using ClassConsole.Stores;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ClassConsole.ViewModels.Dialogs
{
    /// <summary>
    /// Google Classroom only lets you delete archived classrooms, so any still active are archived first.
    /// </summary>
    public class DeleteClassroomsDialogViewModel : ClassroomActionDialogViewModel
    {
        private readonly ClassroomsStore _classroomsStore;

        public DeleteClassroomsDialogViewModel(DialogNavigationStore dialogNavigationStore, ClassroomsStore classroomsStore, IReadOnlyList<ClassroomModel> classrooms)
            : base(dialogNavigationStore, classrooms)
        {
            _classroomsStore = classroomsStore;

            Title = Strings.DeleteDialog_Title;
            Message = string.Format(Strings.DeleteDialog_Message, DisplayText.Classrooms(classrooms.Count));
            ActionText = Strings.DeleteDialog_Action;

            if (classrooms.Any(classroom => classroom.State == ClassroomState.Active))
            {
                Message += " " + Strings.DeleteDialog_ArchiveFirst;
                ActionText = Strings.DeleteDialog_ArchiveAndDeleteAction;
            }
        }

        protected override async Task ActionAsync(ClassroomModel classroom, CancellationToken cancellationToken)
        {
            if (classroom.State == ClassroomState.Active)
            {
                ClassroomChanges changes = new() { State = ClassroomState.Archived };
                await _classroomsStore.UpdateClassroomAsync(classroom, changes, cancellationToken);
            }

            await _classroomsStore.DeleteClassroomAsync(classroom, cancellationToken);
        }

        protected override string GetResultText(int succeededCount) => string.Format(Strings.DeleteDialog_Result, DisplayText.Classrooms(succeededCount));

        protected override string GetFailuresHeading(int failedCount) => string.Format(Strings.DeleteDialog_Failures, DisplayText.Classrooms(failedCount));
    }
}
