namespace ClassConsole.Models
{
    /// <summary>
    /// A classroom that a bulk action couldn't be done to, and why.
    /// </summary>
    public class ActionFailure
    {
        public ClassroomModel Classroom { get; }
        public string ErrorMessage { get; }

        // Lots of classrooms share a name, so the section helps tell them apart
        public string ClassroomText
        {
            get
            {
                if (string.IsNullOrEmpty(Classroom.Section))
                {
                    return Classroom.Name;
                }

                return Classroom.Name + " (" + Classroom.Section + ")";
            }
        }

        public ActionFailure(ClassroomModel classroom, string errorMessage)
        {
            Classroom = classroom;
            ErrorMessage = errorMessage;
        }
    }
}
