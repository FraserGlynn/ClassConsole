using ClassConsole.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;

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
        /// Picked out with Backspace, ready to be removed by pressing it again.
        /// </summary>
        [ObservableProperty]
        public partial bool IsHighlighted { get; set; }

        public PersonChipViewModel(DirectoryUserModel user, Action<PersonChipViewModel> remove)
        {
            User = user;
            _remove = remove;
        }

        [RelayCommand]
        private void Remove() => _remove(this);
    }
}
