using ClassConsole.Models;
using ClassConsole.Resources;

namespace ClassConsole.Filtering
{
    /// <summary>
    /// Only classrooms this person teaches. Google takes one teacher per request, so there can only be one of these.
    /// </summary>
    public class TeacherFilter : ExternalClassroomFilter
    {
        public DirectoryUserModel Teacher { get; }

        public override string Name => Strings.Filter_Teacher;
        public override string CriteriaString => Teacher.Email;

        public TeacherFilter(DirectoryUserModel teacher)
        {
            Teacher = teacher;
        }

        public override void AddToQuery(ClassroomQuery query) => query.TeacherEmail = Teacher.Email;
    }
}
