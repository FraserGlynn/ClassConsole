using ClassConsole.Models;
using ClassConsole.Resources;
using ClassConsole.Services.Google;
using ClassConsole.Stores;
using ClassConsole.ViewModels.People;
using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ClassConsole.ViewModels.Dialogs
{
    /// <summary>
    /// Adds the same people, as teachers or as students, to every classroom. Anyone already in a classroom is left as they are.
    /// </summary>
    public partial class AddPeopleDialogViewModel : ClassroomActionDialogViewModel
    {
        private readonly ClassroomsStore _classroomsStore;

        public PeopleMultiPickerViewModel People { get; }

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsAddingStudents))]
        public partial bool IsAddingTeachers { get; set; } = true;

        public bool IsAddingStudents
        {
            get => IsAddingTeachers == false;
            set => IsAddingTeachers = value == false;
        }

        private ClassroomRole Role => IsAddingTeachers ? ClassroomRole.Teacher : ClassroomRole.Student;

        public AddPeopleDialogViewModel(DialogNavigationStore dialogNavigationStore, ClassroomsStore classroomsStore, IDirectoryInteraction directoryInteraction, UserPhotoStore userPhotoStore, IReadOnlyList<ClassroomModel> classrooms)
            : base(dialogNavigationStore, classrooms)
        {
            _classroomsStore = classroomsStore;

            People = new PeopleMultiPickerViewModel(directoryInteraction, userPhotoStore, Strings.AddPeopleDialog_Search);
            People.SelectionChanged += People_SelectionChanged;

            Title = Strings.AddPeopleDialog_Title;
            ActionText = Strings.AddPeopleDialog_Action;
            UpdateMessage();
        }

        public override void Dispose()
        {
            People.SelectionChanged -= People_SelectionChanged;
            People.Dispose();
            base.Dispose();
        }

        protected override bool CanRun() => People.HasSelection;

        // Everyone is tried even if one fails, and the classroom only counts as failed if someone couldn't be added
        protected override async Task ActionAsync(ClassroomModel classroom, CancellationToken cancellationToken)
        {
            List<string> errors = new();

            foreach (PersonChipViewModel person in People.SelectedPeople.ToList())
            {
                try
                {
                    await _classroomsStore.AddMemberAsync(classroom, person.Email, Role, cancellationToken);
                }
                catch (ClassConsoleException ex)
                {
                    errors.Add(person.Email + ": " + ex.Message);
                }
            }

            if (errors.Count > 0)
            {
                throw new ClassConsoleException(string.Join(Environment.NewLine, errors));
            }
        }

        protected override string GetResultText(int succeededCount) => string.Format(Strings.AddPeopleDialog_Result, DisplayText.Classrooms(succeededCount));

        protected override string GetFailuresHeading(int failedCount) => string.Format(Strings.AddPeopleDialog_Failures, DisplayText.Classrooms(failedCount));

        partial void OnIsAddingTeachersChanged(bool value) => UpdateMessage();

        private void People_SelectionChanged(object? sender, EventArgs e) => RaiseCanRunChanged();

        private void UpdateMessage()
        {
            string message = IsAddingTeachers ? Strings.AddPeopleDialog_MessageTeachers : Strings.AddPeopleDialog_MessageStudents;
            Message = string.Format(message, DisplayText.Classrooms(Classrooms.Count));
        }
    }
}
