namespace ClassConsole.Models
{
    /// <summary>
    /// The changes to make to a classroom. Anything left null isn't changed, an empty string clears it.
    /// </summary>
    public class ClassroomChanges
    {
        public string? Name { get; set; }
        public string? Section { get; set; }
        public string? Room { get; set; }
        public string? Heading { get; set; }
        public string? Description { get; set; }
        public ClassroomState? State { get; set; }

        public bool HasChanges => Name != null || Section != null || Room != null || Heading != null || Description != null || State != null;
    }
}
