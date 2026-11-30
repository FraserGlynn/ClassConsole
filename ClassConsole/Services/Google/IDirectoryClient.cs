using Google.Apis.Admin.Directory.directory_v1.Data;
using System.Threading;
using System.Threading.Tasks;

namespace ClassConsole.Services.Google
{
    /// <summary>
    /// Calls to the Admin SDK Directory API. Errors come back as Google's own exceptions.
    /// </summary>
    public interface IDirectoryClient
    {
        /// <summary>
        /// Returns null if the user doesn't exist, e.g. they've been deleted.
        /// </summary>
        Task<string?> GetUserEmailAsync(string userKey, CancellationToken cancellationToken);

        /// <summary>
        /// One page of users in the admin's own organisation whose name or email starts with searchText, in email order,
        /// up to maxResults of them. With no searchText it's everyone. Pass the page token Google sent back for the next page.
        /// </summary>
        Task<Users> ListUsersAsync(string? searchText, int maxResults, string? pageToken, CancellationToken cancellationToken);

        /// <summary>
        /// Returns null if the user has no photo.
        /// </summary>
        Task<UserPhoto?> GetUserPhotoAsync(string userKey, CancellationToken cancellationToken);
    }
}
