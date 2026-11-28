using System;

namespace ClassConsole.Models
{
    /// <summary>
    /// Owner email and the counts need extra calls to Google, so they're filled in later.
    /// </summary>
    public class ClassroomModel
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Section { get; set; } = string.Empty;
        public string Room { get; set; } = string.Empty;
        public string Heading { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public ClassroomState State { get; set; }
        public string OwnerId { get; set; } = string.Empty;
        public DateTimeOffset? CreatedOn { get; set; }
        public DateTimeOffset? UpdatedOn { get; set; }

        public string? OwnerEmail { get; set; }
        public int? TeacherCount { get; set; }
        public int? StudentCount { get; set; }
        public bool HasDetails { get; set; }
    }
}
