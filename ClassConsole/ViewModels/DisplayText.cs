using ClassConsole.Resources;
using System;

namespace ClassConsole.ViewModels
{
    /// <summary>
    /// Formatting shared by more than one view model.
    /// </summary>
    public static class DisplayText
    {
        /// <summary>
        /// "1 classroom" or "12 classrooms".
        /// </summary>
        public static string Classrooms(int count)
        {
            if (count == 1)
            {
                return string.Format(Strings.Count_Classroom, count);
            }

            return string.Format(Strings.Count_Classrooms, count);
        }

        /// <summary>
        /// "1 person" or "12 people".
        /// </summary>
        public static string People(int count)
        {
            if (count == 1)
            {
                return string.Format(Strings.Count_Person, count);
            }

            return string.Format(Strings.Count_People, count);
        }

        /// <summary>
        /// The date in the computer's short date format, or an empty string when there's no date.
        /// </summary>
        public static string Date(DateTimeOffset? date)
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
