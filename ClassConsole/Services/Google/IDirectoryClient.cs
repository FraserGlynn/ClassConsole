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
    }
}
