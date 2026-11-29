using ClassConsole.Commands;
using ClassConsole.Models;
using ClassConsole.Services.Google;
using ClassConsole.Stores;
using ClassConsole.ViewModels.People;
using System.Collections.Generic;
using System.Windows.Input;

namespace ClassConsole.ViewModels.Dialogs
{
    /// <summary>
    /// A bulk action that needs one person picking first, e.g. removing them or making them the owner.
    /// </summary>
    public abstract class PersonActionDialogViewModel : ClassroomActionDialogViewModel
    {
        public PeoplePickerViewModel Picker { get; }

        public DirectoryUserModel? Person
        {
            get => Get<DirectoryUserModel?>();
            private set
            {
                if (Set(value))
                {
                    OnPropertyChanged(nameof(HasPerson));
                    OnPropertyChanged(nameof(PersonName));
                    OnPropertyChanged(nameof(PersonEmail));
                    RaiseCanRunChanged();
                }
            }
        }

        public bool HasPerson => Person != null;
        public string PersonName => string.IsNullOrEmpty(Person?.Name) ? Person?.Email ?? string.Empty : Person.Name;
        public string PersonEmail => Person?.Email ?? string.Empty;

        public ICommand ClearPersonCommand { get; }

        protected PersonActionDialogViewModel(DialogNavigationStore dialogNavigationStore, IClassroomInteraction classroomInteraction, IReadOnlyList<ClassroomModel> classrooms, string pickerPlaceholder)
            : base(dialogNavigationStore, classrooms)
        {
            Picker = new PeoplePickerViewModel(classroomInteraction, pickerPlaceholder, user => Person = user);
            ClearPersonCommand = new RelayCommand(() => Person = null);
        }

        public override void Dispose()
        {
            Picker.Dispose();
            base.Dispose();
        }

        protected override bool CanRun() => Person != null;
    }
}
