using ClassConsole.Models;
using ClassConsole.Resources;
using ClassConsole.Services.Google;
using ClassConsole.Stores;
using ClassConsole.ViewModels.People;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ClassConsole.ViewModels.Dialogs
{
    /// <summary>
    /// Takes the same people out of every classroom, whether they're teachers or students there. Classrooms someone
    /// wasn't in count as done. Owners can't be removed, so those are refused.
    /// </summary>
    public class RemovePeopleDialogViewModel : ClassroomActionDialogViewModel
    {
        private readonly ClassroomsStore _classroomsStore;

        public PeopleMultiPickerViewModel People { get; }

        public RemovePeopleDialogViewModel(DialogNavigationStore dialogNavigationStore, ClassroomsStore classroomsStore, IDirectoryInteraction directoryInteraction, UserPhotoStore userPhotoStore, IReadOnlyList<ClassroomModel> classrooms)
            : base(dialogNavigationStore, classrooms)
        {
            _classroomsStore = classroomsStore;

            People = new PeopleMultiPickerViewModel(directoryInteraction, userPhotoStore, Strings.RemovePeopleDialog_Search);
            People.SelectionChanged += People_SelectionChanged;

            Title = Strings.RemovePeopleDialog_Title;
            Message = string.Format(Strings.RemovePeopleDialog_Message, DisplayText.Classrooms(classrooms.Count));
            ActionText = Strings.RemovePeopleDialog_Action;
        }

        public override void Dispose()
        {
            People.SelectionChanged -= People_SelectionChanged;
            People.Dispose();
            base.Dispose();
        }

        protected override bool CanRun() => People.HasSelection;

        // Everyone is tried even if one fails, and the classroom only counts as failed if someone couldn't be removed
        protected override async Task ActionAsync(ClassroomModel classroom, CancellationToken cancellationToken)
        {
            List<string> errors = new();

            foreach (PersonChipViewModel chip in People.SelectedPeople.ToList())
            {
                try
                {
                    await RemoveAsync(classroom, chip.User, cancellationToken);
                }
                catch (ClassConsoleException ex)
                {
                    errors.Add(chip.Email + ": " + ex.Message);
                }
            }

            if (errors.Count > 0)
            {
                throw new ClassConsoleException(string.Join(Environment.NewLine, errors));
            }
        }

        protected override string GetResultText(int succeededCount) => string.Format(Strings.RemovePeopleDialog_Result, DisplayText.Classrooms(succeededCount));

        protected override string GetFailuresHeading(int failedCount) => string.Format(Strings.RemovePeopleDialog_Failures, DisplayText.Classrooms(failedCount));

        private async Task RemoveAsync(ClassroomModel classroom, DirectoryUserModel person, CancellationToken cancellationToken)
        {
            // Saves asking Google when we already know it would refuse
            if (classroom.OwnerId == person.Id)
            {
                throw new ClassConsoleException(Strings.MemberError_CannotRemoveOwner);
            }

            // We don't know which they are in each classroom, so both are tried. Not being one counts as done.
            await _classroomsStore.RemoveMemberAsync(classroom, ToMember(person, ClassroomRole.Teacher), cancellationToken);
            await _classroomsStore.RemoveMemberAsync(classroom, ToMember(person, ClassroomRole.Student), cancellationToken);
        }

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

        private void People_SelectionChanged(object? sender, EventArgs e) => RaiseCanRunChanged();
    }
}
