using ClassConsole.Models;
using Google.Apis.Admin.Directory.directory_v1.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ClassConsole.Services.Google
{
    public class DirectoryInteraction : IDirectoryInteraction
    {
        private readonly GoogleServiceProvider _googleServiceProvider;
        private readonly IDirectoryClient _directoryClient;

        public DirectoryInteraction(GoogleServiceProvider googleServiceProvider, IDirectoryClient directoryClient)
        {
            _googleServiceProvider = googleServiceProvider;
            _directoryClient = directoryClient;
        }

        public async Task<DirectoryUserPage> ListUsersAsync(string? searchText, int maxResults, string? pageToken, CancellationToken cancellationToken)
        {
            try
            {
                Users response = await _directoryClient.ListUsersAsync(searchText, maxResults, pageToken, cancellationToken);

                return new DirectoryUserPage
                {
                    Users = response.UsersValue?.Select(ToDirectoryUser).ToList() ?? new List<DirectoryUserModel>(),
                    NextPageToken = string.IsNullOrEmpty(response.NextPageToken) ? null : response.NextPageToken
                };
            }
            catch (Exception ex) when (cancellationToken.IsCancellationRequested == false)
            {
                throw GoogleErrors.ToClassConsoleException(ex, _googleServiceProvider.AdminEmail, GoogleScopes.Directory);
            }
        }

        private static DirectoryUserModel ToDirectoryUser(User user)
        {
            return new DirectoryUserModel
            {
                Id = user.Id ?? string.Empty,
                Email = user.PrimaryEmail ?? string.Empty,
                Name = user.Name?.FullName ?? string.Empty
            };
        }
    }
}
