namespace ClassConsole.Models
{
    /// <summary>
    /// A teacher or student in one classroom.
    /// </summary>
    public class ClassroomMemberModel
    {
        public string UserId { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public ClassroomRole Role { get; set; }
    }
}
