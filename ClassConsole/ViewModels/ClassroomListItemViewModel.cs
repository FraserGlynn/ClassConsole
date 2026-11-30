using ClassConsole.Models;
using ClassConsole.Resources;
using ClassConsole.Stores;
using CommunityToolkit.Mvvm.ComponentModel;
using System;

namespace ClassConsole.ViewModels
{
    public class ClassroomListItemViewModel : ObservableObject
    {
        private readonly SelectedClassroomsStore _selectedClassroomsStore;

        private bool _haveDetailsFailed;

        public ClassroomModel Classroom { get; }

        public bool IsSelected
        {
            get
            {
                return _selectedClassroomsStore.IsSelected(Classroom.Id);
            }
            set
            {
                if (value)
                {
                    _selectedClassroomsStore.Select(new[] { Classroom.Id });
                }
                else
                {
                    _selectedClassroomsStore.Deselect(new[] { Classroom.Id });
                }
            }
        }

        public string Name => Classroom.Name;
        public string Section => Classroom.Section;
        public string State => ClassroomStateNames.GetName(Classroom.State);
        public string Created => DisplayText.Date(Classroom.CreatedOn);
        public string Updated => DisplayText.Date(Classroom.UpdatedOn);

        // Picks the colour of the state badge
        public bool IsActive => Classroom.State == ClassroomState.Active;
        public bool IsArchived => Classroom.State == ClassroomState.Archived;

        // So the date columns sort by date rather than by the text shown
        public DateTimeOffset? CreatedOn => Classroom.CreatedOn;
        public DateTimeOffset? UpdatedOn => Classroom.UpdatedOn;

        public string Owner
        {
            get
            {
                if (Classroom.HasDetails == false)
                {
                    return string.Empty;
                }

                return Classroom.OwnerEmail ?? Strings.ClassroomList_OwnerUnknown;
            }
        }

        public string Teachers => Classroom.TeacherCount?.ToString("N0") ?? string.Empty;
        public string Students => Classroom.StudentCount?.ToString("N0") ?? string.Empty;

        /// <summary>
        /// Shows placeholders in the owner and count cells until they've loaded. If loading fails they're left blank.
        /// </summary>
        public bool IsLoadingDetails => Classroom.HasDetails == false && _haveDetailsFailed == false;

        public ClassroomListItemViewModel(ClassroomModel classroom, SelectedClassroomsStore selectedClassroomsStore)
        {
            Classroom = classroom;
            _selectedClassroomsStore = selectedClassroomsStore;
        }

        public void RefreshDetails()
        {
            OnPropertyChanged(nameof(Owner));
            OnPropertyChanged(nameof(Teachers));
            OnPropertyChanged(nameof(Students));
            OnPropertyChanged(nameof(IsLoadingDetails));
        }

        public void DetailsFailed()
        {
            _haveDetailsFailed = true;
            OnPropertyChanged(nameof(IsLoadingDetails));
        }

        public void RefreshSelection() => OnPropertyChanged(nameof(IsSelected));

        /// <summary>
        /// For when the classroom has been changed.
        /// </summary>
        public void Refresh()
        {
            OnPropertyChanged(nameof(Name));
            OnPropertyChanged(nameof(Section));
            OnPropertyChanged(nameof(State));
            OnPropertyChanged(nameof(IsActive));
            OnPropertyChanged(nameof(IsArchived));
            OnPropertyChanged(nameof(Updated));
            OnPropertyChanged(nameof(UpdatedOn));
            RefreshDetails();
        }
    }
}
