using ClassConsole.Models;
using ClassConsole.Services.Google;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace ClassConsole.Tests.Services.Google
{
    /// <summary>
    /// Hands out the photos set on it, and counts the requests for each email.
    /// </summary>
    public class TestDirectoryInteraction : IDirectoryInteraction
    {
        // People missing from here have no photo
        public Dictionary<string, byte[]> Photos { get; } = new();

        // Set this to make every photo request fail
        public Exception? PhotoException { get; set; }

        public List<string> PhotoRequests { get; } = new();

        public Task<DirectoryUserPage> ListUsersAsync(string? searchText, int maxResults, string? pageToken, CancellationToken cancellationToken)
        {
            return Task.FromResult(new DirectoryUserPage { Users = new List<DirectoryUserModel>() });
        }

        public Task<byte[]?> GetUserPhotoAsync(string email, CancellationToken cancellationToken)
        {
            PhotoRequests.Add(email);

            if (PhotoException != null)
            {
                throw PhotoException;
            }

            Photos.TryGetValue(email, out byte[]? photo);
            return Task.FromResult(photo);
        }
    }
}
