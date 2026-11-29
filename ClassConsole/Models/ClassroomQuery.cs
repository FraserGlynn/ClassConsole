using System.Collections.Generic;

namespace ClassConsole.Models
{
    /// <summary>
    /// What gets asked of Google when loading classrooms, built up by the external filters.
    /// Google only takes one teacher and one student per request.
    /// </summary>
    public class ClassroomQuery
    {
        public List<ClassroomState> States { get; } = new();
        public string? TeacherEmail { get; set; }
        public string? StudentEmail { get; set; }
    }
}
