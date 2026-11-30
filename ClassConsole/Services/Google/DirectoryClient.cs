using Google;
using Google.Apis.Admin.Directory.directory_v1;
using Google.Apis.Admin.Directory.directory_v1.Data;
using System;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

namespace ClassConsole.Services.Google
{
    public class DirectoryClient : IDirectoryClient
    {
        // Google's own name for the organisation the admin belongs to
        private const string MyCustomer = "my_customer";

        private readonly GoogleServiceProvider _googleServiceProvider;

        public DirectoryClient(GoogleServiceProvider googleServiceProvider)
        {
            _googleServiceProvider = googleServiceProvider;
        }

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

        public async Task<Users> ListUsersAsync(string? searchText, int maxResults, string? pageToken, CancellationToken cancellationToken)
        {
            UsersResource.ListRequest request = _googleServiceProvider.GetDirectoryService().Users.List();
            request.Customer = MyCustomer;
            request.Query = string.IsNullOrWhiteSpace(searchText) ? null : BuildQuery(searchText);
            request.MaxResults = maxResults;
            request.PageToken = pageToken;
            request.OrderBy = UsersResource.ListRequest.OrderByEnum.Email;
            request.Fields = "users(id,primaryEmail,name/fullName),nextPageToken";

            return await request.ExecuteAsync(cancellationToken);
        }

        public async Task<UserPhoto?> GetUserPhotoAsync(string userKey, CancellationToken cancellationToken)
        {
            UsersResource.PhotosResource.GetRequest request = _googleServiceProvider.GetDirectoryService().Users.Photos.Get(userKey);
            request.Fields = "photoData";

            try
            {
                return await request.ExecuteAsync(cancellationToken);
            }
            catch (GoogleApiException ex) when (ex.HttpStatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }
        }

        // A single word with no field name is matched against the start of the first name, last name and email.
        // Anything with an @ is searched as an email so "jo@sch" still finds "jo@school.org". Google can't match the
        // start of a full name, so "Jo Sm" searches the first word against first names and the last word against
        // last names. Middle words are left out, so "Mary Ann Sm" still finds Mary Ann Smith. Quotes would break
        // the query, so they're taken out.
        public static string BuildQuery(string text)
        {
            string cleanText = text.Replace("'", string.Empty).Replace("\"", string.Empty).Trim();

            if (cleanText.Contains('@'))
            {
                return "email:" + cleanText + "*";
            }

            string[] words = cleanText.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (words.Length > 1)
            {
                return "givenName:" + words[0] + "* familyName:" + words[words.Length - 1] + "*";
            }

            return cleanText;
        }
    }
}
