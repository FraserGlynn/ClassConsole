using ClassConsole.Services.Google;
using Google.Apis.Admin.Directory.directory_v1.Data;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace ClassConsole.Tests.Services.Google
{
    /// <summary>
    /// Looks people up from the emails set on it, and counts the lookups.
    /// </summary>
    public class TestDirectoryClient : IDirectoryClient
    {
        public Dictionary<string, string> Emails { get; } = new();

        // Set this to make every lookup fail
        public Exception? LookupException { get; set; }

        public int LookupCount { get; private set; }

        public Task<string?> GetUserEmailAsync(string userKey, CancellationToken cancellationToken)
        {
            LookupCount++;

            if (LookupException != null)
            {
                throw LookupException;
            }

            if (Emails.TryGetValue(userKey, out string? email))
            {
                return Task.FromResult<string?>(email);
            }

            return Task.FromResult<string?>(null);
        }

        public Task<Users> ListUsersAsync(string? searchText, int maxResults, string? pageToken, CancellationToken cancellationToken)
        {
            return Task.FromResult(new Users { UsersValue = new List<User>() });
        }

        // People missing from here have no photo
        public Dictionary<string, UserPhoto> Photos { get; } = new();

        public Task<UserPhoto?> GetUserPhotoAsync(string userKey, CancellationToken cancellationToken)
        {
            Photos.TryGetValue(userKey, out UserPhoto? photo);
            return Task.FromResult(photo);
        }
    }
}
