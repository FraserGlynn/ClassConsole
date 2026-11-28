using ClassConsole.Models;
using ClassConsole.Resources;
using System;

namespace ClassConsole.ViewModels
{
    public class ClassroomListItemViewModel : BaseViewModel
    {
        public ClassroomModel Classroom { get; }

        public string Name => Classroom.Name;
        public string Section => Classroom.Section;
        public string State => GetStateName(Classroom.State);
        public string Created => FormatDate(Classroom.CreatedOn);
        public string Updated => FormatDate(Classroom.UpdatedOn);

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

        public ClassroomListItemViewModel(ClassroomModel classroom)
        {
            Classroom = classroom;
        }

        public void RefreshDetails()
        {
            OnPropertyChanged(nameof(Owner));
            OnPropertyChanged(nameof(Teachers));
            OnPropertyChanged(nameof(Students));
        }

        private static string FormatDate(DateTimeOffset? date)
        {
            if (date == null)
            {
                return string.Empty;
            }

            // Uses the computer's own date format, e.g. 28/11/2026 in the UK
            return date.Value.LocalDateTime.ToString("d");
        }

        private static string GetStateName(ClassroomState state)
        {
            switch (state)
            {
                case ClassroomState.Active:
                    return Strings.ClassroomState_Active;
                case ClassroomState.Archived:
                    return Strings.ClassroomState_Archived;
                case ClassroomState.Provisioned:
                    return Strings.ClassroomState_Provisioned;
                case ClassroomState.Declined:
                    return Strings.ClassroomState_Declined;
                case ClassroomState.Suspended:
                    return Strings.ClassroomState_Suspended;
                default:
                    return Strings.ClassroomState_Unknown;
            }
        }
    }
}
