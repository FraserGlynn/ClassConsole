using Avalonia.Media;
using ClassConsole.Models;
using ClassConsole.Stores;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Threading.Tasks;

namespace ClassConsole.ViewModels.People
{
    /// <summary>
    /// Someone picked in a dialog, shown as an input chip that can be removed.
    /// </summary>
    public partial class PersonChipViewModel : ObservableObject
    {
        private readonly Action<PersonChipViewModel> _remove;

        public DirectoryUserModel User { get; }

        public string Text => string.IsNullOrEmpty(User.Name) ? User.Email : User.Name;
        public string Email => User.Email;

        /// <summary>
        /// Null until it's loaded, or if they don't have one, so the avatar shows their letter.
        /// </summary>
        [ObservableProperty]
        public partial IImage? Photo { get; private set; }

        /// <summary>
        /// Picked out with Backspace, ready to be removed by pressing it again.
        /// </summary>
        [ObservableProperty]
        public partial bool IsHighlighted { get; set; }

        public PersonChipViewModel(DirectoryUserModel user, Action<PersonChipViewModel> remove, UserPhotoStore userPhotoStore)
        {
            User = user;
            _remove = remove;

            _ = LoadPhotoAsync(userPhotoStore);
        }

        [RelayCommand]
        private void Remove() => _remove(this);

        private async Task LoadPhotoAsync(UserPhotoStore userPhotoStore)
        {
            Photo = await userPhotoStore.GetUserPhotoAsync(Email);
        }
    }
}
