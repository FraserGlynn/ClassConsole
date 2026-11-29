namespace ClassConsole.Models
{
    /// <summary>
    /// Someone in the organisation's directory, found by searching for them.
    /// </summary>
    public class DirectoryUserModel
    {
        public string Id { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
    }
}
