using System.Collections.Generic;

namespace ClassConsole.Models
{
    /// <summary>
    /// What gets asked of Google when loading classrooms, built up by the external filters.
    /// </summary>
    public class ClassroomQuery
    {
        public List<ClassroomState> States { get; } = new();
    }
}
