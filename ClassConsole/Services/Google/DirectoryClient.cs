using Google;
using Google.Apis.Admin.Directory.directory_v1;
using Google.Apis.Admin.Directory.directory_v1.Data;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

namespace ClassConsole.Services.Google
{
    public class DirectoryClient
    {
        private readonly GoogleServiceProvider _googleServiceProvider;

        public DirectoryClient(GoogleServiceProvider googleServiceProvider)
        {
            _googleServiceProvider = googleServiceProvider;
        }

        /// <summary>
        /// Returns null if the user doesn't exist, e.g. they've been deleted.
        /// </summary>
        public async Task<string?> GetUserEmailAsync(string userKey, CancellationToken cancellationToken)
        {
            UsersResource.GetRequest request = _googleServiceProvider.GetDirectoryService().Users.Get(userKey);
            request.Fields = "primaryEmail";

            try
            {
                User user = await request.ExecuteAsync(cancellationToken);
                return user.PrimaryEmail;
            }
            catch (GoogleApiException ex) when (ex.HttpStatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }
        }
    }
}
