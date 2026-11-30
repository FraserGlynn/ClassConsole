using Avalonia.Media;
using ClassConsole.Models;
using ClassConsole.Stores;
using CommunityToolkit.Mvvm.ComponentModel;
using System.Threading.Tasks;
using System.Windows.Input;

namespace ClassConsole.ViewModels.Filtering
{
    /// <summary>
    /// Someone found while typing in the search box, who can be turned into a teacher or student filter.
    /// </summary>
    public partial class PersonFilterSuggestionViewModel : ObservableObject
    {
        public string Name { get; }
        public string Email { get; }

        // Null until it's loaded, or if they don't have one, so the avatar shows their letter.
        [ObservableProperty]
        public partial IImage? Photo { get; private set; }

        public ICommand AddAsTeacherCommand { get; }
        public ICommand AddAsStudentCommand { get; }

        [ObservableProperty]
        public partial bool IsTeacherHighlighted { get; set; }

        [ObservableProperty]
        public partial bool IsStudentHighlighted { get; set; }

        public PersonFilterSuggestionViewModel(DirectoryUserModel user, ICommand addAsTeacherCommand, ICommand addAsStudentCommand, UserPhotoStore userPhotoStore)
        {
            Name = string.IsNullOrEmpty(user.Name) ? user.Email : user.Name;
            Email = user.Email;
            AddAsTeacherCommand = addAsTeacherCommand;
            AddAsStudentCommand = addAsStudentCommand;

            _ = LoadPhotoAsync(userPhotoStore);
        }

        private async Task LoadPhotoAsync(UserPhotoStore userPhotoStore)
        {
            Photo = await userPhotoStore.GetUserPhotoAsync(Email);
        }
    }
}
