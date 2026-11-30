#if DEBUG
using ClassConsole.Models;
using ClassConsole.Services.Google;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ClassConsole.Services.Demo
{
    /// <summary>
    /// The made-up directory for testing without Google. Debug builds only, start the app with --demo.
    /// </summary>
    public class DemoDirectoryInteraction : IDirectoryInteraction
    {
        // The page token is just where the page starts in the matching people
        public async Task<DirectoryUserPage> ListUsersAsync(string? searchText, int maxResults, string? pageToken, CancellationToken cancellationToken)
        {
            await Task.Delay(Random.Shared.Next(300, 800), cancellationToken);

            string text = searchText?.Trim() ?? string.Empty;
            int start = pageToken == null ? 0 : int.Parse(pageToken);

            List<DirectoryUserModel> matches = DemoDirectory.Users
                .Where(user => text.Length == 0 || Matches(user, text))
                .ToList();

            int end = start + maxResults;

            return new DirectoryUserPage
            {
                Users = matches.Skip(start).Take(maxResults).ToList(),
                NextPageToken = end < matches.Count ? end.ToString() : null
            };
        }

        // Demo people don't have photos, so they all show their letter
        public Task<byte[]?> GetUserPhotoAsync(string email, CancellationToken cancellationToken)
        {
            return Task.FromResult<byte[]?>(null);
        }

        // Like Google, the start of the email or of any word in the name
        private static bool Matches(DirectoryUserModel user, string text)
        {
            return user.Email.StartsWith(text, StringComparison.OrdinalIgnoreCase)
                || user.Name.StartsWith(text, StringComparison.OrdinalIgnoreCase)
                || user.Name.Split(' ').Any(word => word.StartsWith(text, StringComparison.OrdinalIgnoreCase));
        }
    }
}
#endif
