using ClassConsole.Commands;
using ClassConsole.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Threading.Tasks;
using System.Windows.Input;

namespace ClassConsole.ViewModels.People
{
    /// <summary>
    /// One teacher or student in the side sheet.
    /// </summary>
    public partial class ClassroomMemberViewModel : BaseViewModel
    {
        private readonly AsyncRelayCommand _removeCommand;
        private readonly AsyncRelayCommand _makeOwnerCommand;
        private readonly Action _selectionChanged;

        public ClassroomMemberModel Member
        {
            get => Get<ClassroomMemberModel>();
            set
            {
                if (Set(value))
                {
                    OnPropertyChanged(nameof(Name));
                    OnPropertyChanged(nameof(Email));
                }
            }
        }

        public string Name => string.IsNullOrEmpty(Member.Name) ? Member.Email : Member.Name;
        public string Email => Member.Email;
        public bool IsTeacher => Member.Role == ClassroomRole.Teacher;

        /// <summary>
        /// Ticked to be removed with other students in one go. Teachers can't be ticked, as in Classroom.
        /// </summary>
        public bool IsSelected
        {
            get => Get<bool>();
            set
            {
                if (Set(value))
                {
                    _selectionChanged();
                }
            }
        }

        public bool IsOwner
        {
            get => Get<bool>();
            set
            {
                if (Set(value))
                {
                    Refresh();
                }
            }
        }

        /// <summary>
        /// Waiting for Google to remove them or make them the owner.
        /// </summary>
        public bool IsBusy
        {
            get => Get<bool>();
            set
            {
                if (Set(value))
                {
                    Refresh();
                }
            }
        }

        /// <summary>
        /// Being removed along with other ticked students. The actions row shows the progress then, so the row
        /// is only greyed out, without a spinner of its own.
        /// </summary>
        public bool IsInBulkRemoval
        {
            get => Get<bool>();
            set
            {
                if (Set(value))
                {
                    OnPropertyChanged(nameof(IsShowingSpinner));
                }
            }
        }

        public bool IsShowingSpinner => IsBusy && IsInBulkRemoval == false;

        /// <summary>
        /// Why Google refused the last change to this person.
        /// </summary>
        [ObservableProperty]
        public partial string? ErrorMessage { get; set; }

        // The owner can't be removed, ownership has to move to someone else first
        public bool CanRemove => IsOwner == false && IsBusy == false;
        public bool CanMakeOwner => IsTeacher && IsOwner == false && IsBusy == false;

        public ICommand RemoveCommand => _removeCommand;
        public ICommand MakeOwnerCommand => _makeOwnerCommand;

        public ClassroomMemberViewModel(ClassroomMemberModel member, Func<ClassroomMemberViewModel, Task> removeAsync, Func<ClassroomMemberViewModel, Task> makeOwnerAsync, Action selectionChanged)
        {
            Member = member;
            _selectionChanged = selectionChanged;

            _removeCommand = new AsyncRelayCommand(() => removeAsync(this), () => CanRemove);
            _makeOwnerCommand = new AsyncRelayCommand(() => makeOwnerAsync(this), () => CanMakeOwner);
        }

        private void Refresh()
        {
            OnPropertyChanged(nameof(IsShowingSpinner));
            OnPropertyChanged(nameof(CanRemove));
            OnPropertyChanged(nameof(CanMakeOwner));
            _removeCommand.RaiseCanExecuteChanged();
            _makeOwnerCommand.RaiseCanExecuteChanged();
        }
    }
}
