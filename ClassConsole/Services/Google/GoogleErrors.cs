using ClassConsole.Resources;
using Google;
using Google.Apis.Auth.OAuth2.Responses;
using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;

namespace ClassConsole.Services.Google
{
    /// <summary>
    /// Turns Google's errors into messages the user can act on. The original is kept as the inner exception.
    /// </summary>
    public static class GoogleErrors
    {
        public static ClassConsoleException ToClassConsoleException(Exception exception, string adminEmail)
        {
            if (exception is ClassConsoleException classConsoleException)
            {
                return classConsoleException;
            }

            string message = GetMessage(exception, adminEmail);
            return new ClassConsoleException(message, exception);
        }

        private static string GetMessage(Exception exception, string adminEmail)
        {
            if (exception is TokenResponseException tokenException)
            {
                return GetSignInMessage(tokenException, adminEmail);
            }

            if (exception is GoogleApiException apiException)
            {
                return GetApiMessage(apiException, adminEmail);
            }

            if (exception is HttpRequestException || exception is IOException || exception is TaskCanceledException)
            {
                return Strings.GoogleError_NoConnection;
            }

            return string.Format(Strings.GoogleError_Other, exception.Message);
        }

        // Errors from signing in as the service account, before any classroom request is made
        private static string GetSignInMessage(TokenResponseException exception, string adminEmail)
        {
            switch (exception.Error?.Error)
            {
                case "unauthorized_client":
                case "access_denied":
                    return string.Format(Strings.GoogleError_DelegationNotAuthorised, adminEmail);

                case "invalid_grant":
                    return string.Format(Strings.GoogleError_InvalidGrant, adminEmail);

                default:
                    return string.Format(Strings.GoogleError_Other, exception.Error?.ErrorDescription ?? exception.Message);
            }
        }

        private static string GetApiMessage(GoogleApiException exception, string adminEmail)
        {
            if (exception.HttpStatusCode == HttpStatusCode.Forbidden)
            {
                if (IsApiNotEnabled(exception))
                {
                    return string.Format(Strings.GoogleError_ApiNotEnabled, GetApiName(exception.ServiceName));
                }

                return string.Format(Strings.GoogleError_PermissionDenied, adminEmail);
            }

            if (exception.HttpStatusCode == HttpStatusCode.Unauthorized)
            {
                return string.Format(Strings.GoogleError_InvalidGrant, adminEmail);
            }

            return string.Format(Strings.GoogleError_Other, exception.Error?.Message ?? exception.Message);
        }

        private static bool IsApiNotEnabled(GoogleApiException exception)
        {
            bool hasReason = exception.Error?.Errors?.Any(error => error.Reason == "accessNotConfigured") == true;
            string content = exception.Error?.ErrorResponseContent ?? string.Empty;

            return hasReason
                || content.Contains("SERVICE_DISABLED", StringComparison.Ordinal)
                || content.Contains("has not been used in project", StringComparison.OrdinalIgnoreCase);
        }

        private static string GetApiName(string serviceName)
        {
            switch (serviceName)
            {
                case "classroom":
                    return "Google Classroom API";
                case "admin":
                    return "Admin SDK API";
                default:
                    return serviceName + " API";
            }
        }
    }
}
