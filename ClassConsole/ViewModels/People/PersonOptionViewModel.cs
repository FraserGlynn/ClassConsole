using Avalonia.Media;
using ClassConsole.Models;
using ClassConsole.Stores;
using CommunityToolkit.Mvvm.ComponentModel;
using System.Threading.Tasks;
using System.Windows.Input;

namespace ClassConsole.ViewModels.People
{
    /// <summary>
    /// Someone found by a search, shown in a people picker's list.
    /// </summary>
    public partial class PersonOptionViewModel : ObservableObject
    {
        public DirectoryUserModel User { get; }

        public string Name => string.IsNullOrEmpty(User.Name) ? User.Email : User.Name;
        public string Email => User.Email;

        /// <summary>
        /// Null until it's loaded, or if they don't have one, so the avatar shows their letter.
        /// </summary>
        [ObservableProperty]
        public partial IImage? Photo { get; private set; }

        /// <summary>
        /// What was searched for, so the matching part can be shown in bold.
        /// </summary>
        public string? MatchText { get; }

        /// <summary>
        /// Already picked, shown with a tick in the picker that takes more than one person.
        /// </summary>
        [ObservableProperty]
        public partial bool IsSelected { get; set; }

        public ICommand PickCommand { get; }

        public PersonOptionViewModel(DirectoryUserModel user, ICommand pickCommand, UserPhotoStore userPhotoStore, string? matchText = null)
        {
            User = user;
            PickCommand = pickCommand;
            MatchText = matchText;

            _ = LoadPhotoAsync(userPhotoStore);
        }

        private async Task LoadPhotoAsync(UserPhotoStore userPhotoStore)
        {
            Photo = await userPhotoStore.GetUserPhotoAsync(Email);
        }
    }
}
