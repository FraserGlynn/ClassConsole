using System.Collections.Generic;

namespace ClassConsole.Models
{
    /// <summary>
    /// One page of people from the directory. NextPageToken fetches the page after, and is null on the last page.
    /// </summary>
    public class DirectoryUserPage
    {
        public List<DirectoryUserModel> Users { get; set; } = new();
        public string? NextPageToken { get; set; }
    }
}
