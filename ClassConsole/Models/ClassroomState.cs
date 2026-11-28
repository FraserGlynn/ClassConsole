namespace ClassConsole.Models
{
    /// <summary>
    /// The states a classroom can be in, matching Google Classroom's course states.
    /// </summary>
    public enum ClassroomState
    {
        Active,
        Archived,
        Provisioned,
        Declined,
        Suspended
    }
}
