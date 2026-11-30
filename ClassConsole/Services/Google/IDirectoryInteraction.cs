using ClassConsole.Models;
using System.Threading;
using System.Threading.Tasks;

namespace ClassConsole.Services.Google
{
    /// <summary>
    /// The people in the organisation's directory. Errors are thrown as a ClassConsoleException that can be shown to the user.
    /// </summary>
    public interface IDirectoryInteraction
    {
        /// <summary>
        /// One page of people whose name or email starts with searchText, in email order, with at most maxResults on it.
        /// With no searchText it's everyone in the directory. Pass the last page's NextPageToken to get the page after it.
        /// </summary>
        Task<DirectoryUserPage> ListUsersAsync(string? searchText, int maxResults, string? pageToken, CancellationToken cancellationToken);

        /// <summary>
        /// The person's photo as image bytes, or null if they don't have one.
        /// </summary>
        Task<byte[]?> GetUserPhotoAsync(string email, CancellationToken cancellationToken);
    }
}
