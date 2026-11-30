using ClassConsole.Models;
using CommunityToolkit.Mvvm.ComponentModel;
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

        public ICommand AddAsTeacherCommand { get; }
        public ICommand AddAsStudentCommand { get; }

        [ObservableProperty]
        public partial bool IsTeacherHighlighted { get; set; }

        [ObservableProperty]
        public partial bool IsStudentHighlighted { get; set; }

        public PersonFilterSuggestionViewModel(DirectoryUserModel user, ICommand addAsTeacherCommand, ICommand addAsStudentCommand)
        {
            Name = string.IsNullOrEmpty(user.Name) ? user.Email : user.Name;
            Email = user.Email;
            AddAsTeacherCommand = addAsTeacherCommand;
            AddAsStudentCommand = addAsStudentCommand;
        }
    }
}
