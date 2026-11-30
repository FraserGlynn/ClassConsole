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

        public async Task<byte[]?> GetUserPhotoAsync(string email, CancellationToken cancellationToken)
        {
            try
            {
                UserPhoto? photo = await _directoryClient.GetUserPhotoAsync(email, cancellationToken);
                if (string.IsNullOrEmpty(photo?.PhotoData))
                {
                    return null;
                }

                return DecodeWebSafeBase64(photo.PhotoData);
            }
            catch (Exception ex) when (cancellationToken.IsCancellationRequested == false)
            {
                throw GoogleErrors.ToClassConsoleException(ex, _googleServiceProvider.AdminEmail, GoogleScopes.Directory);
            }
        }

        // Google sends the photo as URL-safe base64, which uses - and _ in place of + and /, and sometimes leaves off the = padding
        private static byte[] DecodeWebSafeBase64(string text)
        {
            string base64 = text.Replace('-', '+').Replace('_', '/');
            int remainder = base64.Length % 4;
            if (remainder > 0)
            {
                base64 += new string('=', 4 - remainder);
            }

            return Convert.FromBase64String(base64);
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
