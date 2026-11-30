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
    /// One teacher or student in the side sheet.
    /// </summary>
    public partial class ClassroomMemberViewModel : ObservableObject
    {
        private readonly Func<ClassroomMemberViewModel, Task> _removeAsync;
        private readonly Func<ClassroomMemberViewModel, Task> _makeOwnerAsync;
        private readonly Action _selectionChanged;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(Name), nameof(Email))]
        public partial ClassroomMemberModel Member { get; set; }

        public string Name => string.IsNullOrEmpty(Member.Name) ? Member.Email : Member.Name;
        public string Email => Member.Email;
        public bool IsTeacher => Member.Role == ClassroomRole.Teacher;

        /// <summary>
        /// Null until it's loaded, or if they don't have one, so the avatar shows their letter.
        /// </summary>
        [ObservableProperty]
        public partial IImage? Photo { get; private set; }

        /// <summary>
        /// Ticked to be removed with other students in one go. Teachers can't be ticked, as in Classroom.
        /// </summary>
        [ObservableProperty]
        public partial bool IsSelected { get; set; }

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(CanRemove), nameof(CanMakeOwner))]
        [NotifyCanExecuteChangedFor(nameof(RemoveCommand), nameof(MakeOwnerCommand))]
        public partial bool IsOwner { get; set; }

        /// <summary>
        /// Waiting for Google to remove them or make them the owner.
        /// </summary>
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsShowingSpinner), nameof(CanRemove), nameof(CanMakeOwner))]
        [NotifyCanExecuteChangedFor(nameof(RemoveCommand), nameof(MakeOwnerCommand))]
        public partial bool IsBusy { get; set; }

        /// <summary>
        /// Being removed along with other ticked students. The actions row shows the progress then, so the row
        /// is only greyed out, without a spinner of its own.
        /// </summary>
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsShowingSpinner))]
        public partial bool IsInBulkRemoval { get; set; }

        public bool IsShowingSpinner => IsBusy && IsInBulkRemoval == false;

        /// <summary>
        /// Why Google refused the last change to this person.
        /// </summary>
        [ObservableProperty]
        public partial string? ErrorMessage { get; set; }

        // The owner can't be removed, ownership has to move to someone else first
        public bool CanRemove => IsOwner == false && IsBusy == false;
        public bool CanMakeOwner => IsTeacher && IsOwner == false && IsBusy == false;

        public ClassroomMemberViewModel(ClassroomMemberModel member, Func<ClassroomMemberViewModel, Task> removeAsync, Func<ClassroomMemberViewModel, Task> makeOwnerAsync, Action selectionChanged, UserPhotoStore userPhotoStore)
        {
            Member = member;
            _removeAsync = removeAsync;
            _makeOwnerAsync = makeOwnerAsync;
            _selectionChanged = selectionChanged;

            _ = LoadPhotoAsync(userPhotoStore);
        }

        partial void OnIsSelectedChanged(bool value) => _selectionChanged();

        private async Task LoadPhotoAsync(UserPhotoStore userPhotoStore)
        {
            Photo = await userPhotoStore.GetUserPhotoAsync(Email);
        }

        [RelayCommand(CanExecute = nameof(CanRemove))]
        private Task RemoveAsync() => _removeAsync(this);

        [RelayCommand(CanExecute = nameof(CanMakeOwner))]
        private Task MakeOwnerAsync() => _makeOwnerAsync(this);
    }
}
