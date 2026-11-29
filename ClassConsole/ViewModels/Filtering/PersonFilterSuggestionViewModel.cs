using ClassConsole.Models;
using System.Windows.Input;

namespace ClassConsole.ViewModels.Filtering
{
    /// <summary>
    /// Someone found while typing in the search box, who can be turned into a teacher or student filter.
    /// </summary>
    public class PersonFilterSuggestionViewModel : BaseViewModel
    {
        public string Name { get; }
        public string Email { get; }

        public ICommand AddAsTeacherCommand { get; }
        public ICommand AddAsStudentCommand { get; }

        public bool IsTeacherHighlighted
        {
            get => Get<bool>();
            set => Set(value);
        }

        public bool IsStudentHighlighted
        {
            get => Get<bool>();
            set => Set(value);
        }

        public PersonFilterSuggestionViewModel(DirectoryUserModel user, ICommand addAsTeacherCommand, ICommand addAsStudentCommand)
        {
            Name = string.IsNullOrEmpty(user.Name) ? user.Email : user.Name;
            Email = user.Email;
            AddAsTeacherCommand = addAsTeacherCommand;
            AddAsStudentCommand = addAsStudentCommand;
        }
    }
}
