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
        public string State => ClassroomStateNames.GetName(Classroom.State);
        public string Created => FormatDate(Classroom.CreatedOn);
        public string Updated => FormatDate(Classroom.UpdatedOn);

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
    }
}
