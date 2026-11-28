using ClassConsole.Models;
using ClassConsole.Resources;
using ClassConsole.Stores;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace ClassConsole.ViewModels.Dialogs
{
    public class ArchiveClassroomsDialogViewModel : ClassroomActionDialogViewModel
    {
        private readonly ClassroomsStore _classroomsStore;

        public ArchiveClassroomsDialogViewModel(DialogNavigationStore dialogNavigationStore, ClassroomsStore classroomsStore, IReadOnlyList<ClassroomModel> classrooms)
            : base(dialogNavigationStore, classrooms)
        {
            _classroomsStore = classroomsStore;

            Title = Strings.ArchiveDialog_Title;
            Message = string.Format(Strings.ArchiveDialog_Message, DisplayText.Classrooms(classrooms.Count));
            ActionText = Strings.ArchiveDialog_Action;
        }

        protected override async Task ActionAsync(ClassroomModel classroom, CancellationToken cancellationToken)
        {
            ClassroomChanges changes = new() { State = ClassroomState.Archived };
            await _classroomsStore.UpdateClassroomAsync(classroom, changes, cancellationToken);
        }

        protected override string GetResultText(int succeededCount) => string.Format(Strings.ArchiveDialog_Result, DisplayText.Classrooms(succeededCount));

        protected override string GetFailuresHeading(int failedCount) => string.Format(Strings.ArchiveDialog_Failures, DisplayText.Classrooms(failedCount));
    }
}
