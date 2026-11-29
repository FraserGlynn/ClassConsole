using Google;
using Google.Apis.Admin.Directory.directory_v1;
using Google.Apis.Admin.Directory.directory_v1.Data;
using System.Collections.Generic;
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

        public async Task<List<User>> SearchUsersAsync(string text, int maxResults, CancellationToken cancellationToken)
        {
            UsersResource.ListRequest request = _googleServiceProvider.GetDirectoryService().Users.List();
            request.Customer = MyCustomer;
            request.Query = BuildQuery(text);
            request.MaxResults = maxResults;
            request.OrderBy = UsersResource.ListRequest.OrderByEnum.Email;
            request.Fields = "users(id,primaryEmail,name/fullName)";

            Users response = await request.ExecuteAsync(cancellationToken);
            return response.UsersValue != null ? new List<User>(response.UsersValue) : new List<User>();
        }

        // A single word with no field name is matched against the start of the first name, last name and email.
        // Anything with an @ is searched as an email so "jo@sch" still finds "jo@school.org", and more than one
        // word is searched as a full name, e.g. "Jo Sm". Quotes would break the query, so they're taken out.
        private static string BuildQuery(string text)
        {
            string cleanText = text.Replace("'", string.Empty).Replace("\"", string.Empty).Trim();

            if (cleanText.Contains('@'))
            {
                return "email:" + cleanText + "*";
            }

            if (cleanText.Contains(' '))
            {
                return "name:'" + cleanText + "'*";
            }

            return cleanText;
        }
    }
}
