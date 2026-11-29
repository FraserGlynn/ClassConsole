using ClassConsole.Commands;
using ClassConsole.Models;
using System;
using System.Windows.Input;

namespace ClassConsole.ViewModels.People
{
    /// <summary>
    /// Someone picked in a dialog, shown as an input chip that can be removed.
    /// </summary>
    public class PersonChipViewModel : BaseViewModel
    {
        public DirectoryUserModel User { get; }

        public string Text => string.IsNullOrEmpty(User.Name) ? User.Email : User.Name;
        public string Email => User.Email;

        public ICommand RemoveCommand { get; }

        public PersonChipViewModel(DirectoryUserModel user, Action<PersonChipViewModel> remove)
        {
            User = user;
            RemoveCommand = new RelayCommand(() => remove(this));
        }
    }
}
