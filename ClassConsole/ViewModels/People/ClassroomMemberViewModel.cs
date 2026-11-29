using ClassConsole.Commands;
using ClassConsole.Models;
using ClassConsole.Resources;
using System;
using System.Windows.Input;

namespace ClassConsole.ViewModels.People
{
    /// <summary>
    /// One teacher or student in the side sheet, with any change waiting to be saved.
    /// </summary>
    public class ClassroomMemberViewModel : BaseViewModel
    {
        private readonly RelayCommand _removeCommand;
        private readonly RelayCommand _undoCommand;
        private readonly RelayCommand _makeOwnerCommand;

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
        /// Picked to be added, but not saved yet.
        /// </summary>
        public bool IsPendingAdd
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

        public bool IsPendingRemoval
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

        public bool IsPendingOwner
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
        /// The owner can only be removed once someone else is going to take over.
        /// </summary>
        public bool CanRemoveOwner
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
        /// Why Google refused the last save of this change.
        /// </summary>
        public string? ErrorMessage
        {
            get => Get<string?>();
            set => Set(value);
        }

        public string? StatusText
        {
            get
            {
                if (IsPendingRemoval)
                {
                    return Strings.People_WillBeRemoved;
                }

                if (IsPendingOwner)
                {
                    return IsPendingAdd ? Strings.People_WillBeAddedAsOwner : Strings.People_WillBeOwner;
                }

                if (IsPendingAdd)
                {
                    return Strings.People_WillBeAdded;
                }

                if (IsOwner)
                {
                    return Strings.People_Owner;
                }

                return null;
            }
        }

        public bool HasPendingChange => IsPendingAdd || IsPendingRemoval || IsPendingOwner;

        public bool CanRemove => IsPendingRemoval == false && (IsOwner == false || CanRemoveOwner);
        public bool CanUndo => IsPendingRemoval || IsPendingOwner;
        public bool CanMakeOwner => IsTeacher && IsOwner == false && IsPendingOwner == false && IsPendingRemoval == false;

        public ICommand RemoveCommand => _removeCommand;
        public ICommand UndoCommand => _undoCommand;
        public ICommand MakeOwnerCommand => _makeOwnerCommand;

        public ClassroomMemberViewModel(ClassroomMemberModel member, Action<ClassroomMemberViewModel> remove, Action<ClassroomMemberViewModel> undo, Action<ClassroomMemberViewModel> makeOwner)
        {
            Member = member;

            _removeCommand = new RelayCommand(() => remove(this), () => CanRemove);
            _undoCommand = new RelayCommand(() => undo(this), () => CanUndo);
            _makeOwnerCommand = new RelayCommand(() => makeOwner(this), () => CanMakeOwner);
        }

        private void Refresh()
        {
            OnPropertyChanged(nameof(StatusText));
            OnPropertyChanged(nameof(HasPendingChange));
            OnPropertyChanged(nameof(CanRemove));
            OnPropertyChanged(nameof(CanUndo));
            OnPropertyChanged(nameof(CanMakeOwner));
            _removeCommand.RaiseCanExecuteChanged();
            _undoCommand.RaiseCanExecuteChanged();
            _makeOwnerCommand.RaiseCanExecuteChanged();
        }
    }
}
