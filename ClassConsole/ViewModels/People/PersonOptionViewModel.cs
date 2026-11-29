using ClassConsole.Models;
using System.Windows.Input;

namespace ClassConsole.ViewModels.People
{
    /// <summary>
    /// Someone found by a search, shown in the people picker's menu.
    /// </summary>
    public class PersonOptionViewModel : BaseViewModel
    {
        public DirectoryUserModel User { get; }

        public string Name => string.IsNullOrEmpty(User.Name) ? User.Email : User.Name;
        public string Email => User.Email;

        public ICommand PickCommand { get; }

        public PersonOptionViewModel(DirectoryUserModel user, ICommand pickCommand)
        {
            User = user;
            PickCommand = pickCommand;
        }
    }
}
