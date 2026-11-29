using ClassConsole.Models;
using ClassConsole.Resources;

namespace ClassConsole.Filtering
{
    /// <summary>
    /// Only classrooms this person is a student in. Google takes one student per request, so there can only be one of these.
    /// </summary>
    public class StudentFilter : ExternalClassroomFilter
    {
        public DirectoryUserModel Student { get; }

        public override string Name => Strings.Filter_Student;
        public override string CriteriaString => Student.Email;

        public StudentFilter(DirectoryUserModel student)
        {
            Student = student;
        }

        public override void AddToQuery(ClassroomQuery query) => query.StudentEmail = Student.Email;
    }
}
