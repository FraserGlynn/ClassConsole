namespace ClassConsole.Models
{
    public enum ClassroomState
    {
        Active,
        Archived,
        Provisioned,
        Declined,
        Suspended,

        // Anything Google sends that we don't recognise
        Unknown
    }
}
