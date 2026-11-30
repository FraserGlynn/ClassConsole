using Avalonia.Media;
using ClassConsole.Models;
using ClassConsole.Services.Google;
using ClassConsole.Stores;
using ClassConsole.ViewModels.People;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace ClassConsole.ViewModels.Dialogs
{
    /// <summary>
    /// A bulk action that needs one person picking first, e.g. making them the owner.
    /// </summary>
    public abstract partial class PersonActionDialogViewModel : ClassroomActionDialogViewModel
    {
        private readonly UserPhotoStore _userPhotoStore;

        public PeoplePickerViewModel Picker { get; }

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(HasPerson), nameof(PersonName), nameof(PersonEmail))]
        public partial DirectoryUserModel? Person { get; private set; }

        public bool HasPerson => Person != null;
        public string PersonName => string.IsNullOrEmpty(Person?.Name) ? Person?.Email ?? string.Empty : Person.Name;
        public string PersonEmail => Person?.Email ?? string.Empty;

        [ObservableProperty]
        public partial IImage? PersonPhoto { get; private set; }

        protected PersonActionDialogViewModel(DialogNavigationStore dialogNavigationStore, IDirectoryInteraction directoryInteraction, UserPhotoStore userPhotoStore, IReadOnlyList<ClassroomModel> classrooms, string pickerPlaceholder)
            : base(dialogNavigationStore, classrooms)
        {
            _userPhotoStore = userPhotoStore;
            Picker = new PeoplePickerViewModel(directoryInteraction, userPhotoStore, pickerPlaceholder, user => Person = user);
        }

        public override void Dispose()
        {
            Picker.Dispose();
            base.Dispose();
        }

        protected override bool CanRun() => Person != null;

        partial void OnPersonChanged(DirectoryUserModel? value)
        {
            RaiseCanRunChanged();
            _ = LoadPersonPhotoAsync(value);
        }

        private async Task LoadPersonPhotoAsync(DirectoryUserModel? person)
        {
            PersonPhoto = null;
            if (person == null)
            {
                return;
            }

            IImage? photo = await _userPhotoStore.GetUserPhotoAsync(person.Email);

            // Someone else may have been picked while it loaded
            if (Person == person)
            {
                PersonPhoto = photo;
            }
        }

        [RelayCommand]
        private void ClearPerson() => Person = null;
    }
}
