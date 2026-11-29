using ClassConsole.Models;
using ClassConsole.Resources;
using ClassConsole.Services.Google;
using ClassConsole.Stores;
using ClassConsole.ViewModels.People;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ClassConsole.ViewModels.Dialogs
{
    /// <summary>
    /// Adds the same people, as teachers or as students, to every classroom. Anyone already in a classroom is left as they are.
    /// </summary>
    public class AddPeopleDialogViewModel : ClassroomActionDialogViewModel
    {
        private readonly ClassroomsStore _classroomsStore;

        public PeoplePickerViewModel Picker { get; }

        public ObservableCollection<PersonChipViewModel> People { get; } = new();

        public bool HasPeople => People.Count > 0;

        public bool IsAddingTeachers
        {
            get => Get(true);
            set
            {
                if (Set(value))
                {
                    OnPropertyChanged(nameof(IsAddingStudents));
                    UpdateMessage();
                }
            }
        }

        public bool IsAddingStudents
        {
            get => IsAddingTeachers == false;
            set => IsAddingTeachers = value == false;
        }

        private ClassroomRole Role => IsAddingTeachers ? ClassroomRole.Teacher : ClassroomRole.Student;

        public AddPeopleDialogViewModel(DialogNavigationStore dialogNavigationStore, ClassroomsStore classroomsStore, IClassroomInteraction classroomInteraction, IReadOnlyList<ClassroomModel> classrooms)
            : base(dialogNavigationStore, classrooms)
        {
            _classroomsStore = classroomsStore;

            Picker = new PeoplePickerViewModel(classroomInteraction, Strings.AddPeopleDialog_Search, AddPerson);

            Title = Strings.AddPeopleDialog_Title;
            ActionText = Strings.AddPeopleDialog_Action;
            UpdateMessage();
        }

        public override void Dispose()
        {
            Picker.Dispose();
            base.Dispose();
        }

        protected override bool CanRun() => People.Count > 0;

        // Everyone is tried even if one fails, and the classroom only counts as failed if someone couldn't be added
        protected override async Task ActionAsync(ClassroomModel classroom, CancellationToken cancellationToken)
        {
            List<string> errors = new();

            foreach (PersonChipViewModel person in People.ToList())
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

        private void AddPerson(DirectoryUserModel user)
        {
            bool isAlreadyPicked = People.Any(person => string.Equals(person.Email, user.Email, StringComparison.OrdinalIgnoreCase));
            if (isAlreadyPicked)
            {
                return;
            }

            People.Add(new PersonChipViewModel(user, RemovePerson));
            PeopleChanged();
        }

        private void RemovePerson(PersonChipViewModel person)
        {
            People.Remove(person);
            PeopleChanged();
        }

        private void PeopleChanged()
        {
            OnPropertyChanged(nameof(HasPeople));
            RaiseCanRunChanged();
        }

        private void UpdateMessage()
        {
            string message = IsAddingTeachers ? Strings.AddPeopleDialog_MessageTeachers : Strings.AddPeopleDialog_MessageStudents;
            Message = string.Format(message, DisplayText.Classrooms(Classrooms.Count));
        }
    }
}
