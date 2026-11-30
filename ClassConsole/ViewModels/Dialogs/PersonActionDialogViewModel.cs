using ClassConsole.Models;
using ClassConsole.Services.Google;
using ClassConsole.Stores;
using ClassConsole.ViewModels.People;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.Generic;

namespace ClassConsole.ViewModels.Dialogs
{
    /// <summary>
    /// A bulk action that needs one person picking first, e.g. making them the owner.
    /// </summary>
    public abstract partial class PersonActionDialogViewModel : ClassroomActionDialogViewModel
    {
        public PeoplePickerViewModel Picker { get; }

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(HasPerson), nameof(PersonName), nameof(PersonEmail))]
        public partial DirectoryUserModel? Person { get; private set; }

        public bool HasPerson => Person != null;
        public string PersonName => string.IsNullOrEmpty(Person?.Name) ? Person?.Email ?? string.Empty : Person.Name;
        public string PersonEmail => Person?.Email ?? string.Empty;

        protected PersonActionDialogViewModel(DialogNavigationStore dialogNavigationStore, IDirectoryInteraction directoryInteraction, IReadOnlyList<ClassroomModel> classrooms, string pickerPlaceholder)
            : base(dialogNavigationStore, classrooms)
        {
            Picker = new PeoplePickerViewModel(directoryInteraction, pickerPlaceholder, user => Person = user);
        }

        public override void Dispose()
        {
            Picker.Dispose();
            base.Dispose();
        }

        protected override bool CanRun() => Person != null;

        partial void OnPersonChanged(DirectoryUserModel? value) => RaiseCanRunChanged();

        [RelayCommand]
        private void ClearPerson() => Person = null;
    }
}
