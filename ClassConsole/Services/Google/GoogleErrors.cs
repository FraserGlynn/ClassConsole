using ClassConsole.Resources;
using Google;
using Google.Apis.Auth.OAuth2.Responses;
using System;
using System.Collections.Generic;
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
        /// <param name="scopes">The scopes the request signed in with, so a refused sign-in can say which ones need granting.</param>
        public static ClassConsoleException ToClassConsoleException(Exception exception, string adminEmail, IEnumerable<string>? scopes = null)
        {
            if (exception is ClassConsoleException classConsoleException)
            {
                return classConsoleException;
            }

            string message = GetMessage(exception, adminEmail, scopes);
            return new ClassConsoleException(message, exception);
        }

        private static string GetMessage(Exception exception, string adminEmail, IEnumerable<string>? scopes)
        {
            if (exception is TokenResponseException tokenException)
            {
                return GetSignInMessage(tokenException, adminEmail, scopes);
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
        private static string GetSignInMessage(TokenResponseException exception, string adminEmail, IEnumerable<string>? scopes)
        {
            switch (exception.Error?.Error)
            {
                case "unauthorized_client":
                case "access_denied":
                    if (scopes != null)
                    {
                        return string.Format(Strings.GoogleError_ScopesNotGranted, string.Join(Environment.NewLine, scopes));
                    }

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

            if (exception.HttpStatusCode == HttpStatusCode.NotFound)
            {
                return Strings.GoogleError_ClassroomNotFound;
            }

            string? reasonMessage = GetReasonMessage(exception);
            if (reasonMessage != null)
            {
                return reasonMessage;
            }

            return string.Format(Strings.GoogleError_Other, exception.Error?.Message ?? exception.Message);
        }

        // Google puts the reason a change was refused at the start of its message, e.g. "@CourseNotModifiable The course is not modifiable"
        private static string? GetReasonMessage(GoogleApiException exception)
        {
            string message = exception.Error?.Message ?? string.Empty;

            if (message.Contains("CourseNotModifiable", StringComparison.Ordinal))
            {
                return Strings.GoogleError_CourseNotModifiable;
            }

            if (message.Contains("CourseTitleCannotContainUrl", StringComparison.Ordinal))
            {
                return Strings.GoogleError_CourseTitleCannotContainUrl;
            }

            if (message.Contains("InactiveCourseOwner", StringComparison.Ordinal))
            {
                return Strings.GoogleError_InactiveCourseOwner;
            }

            if (message.Contains("IneligibleOwner", StringComparison.Ordinal))
            {
                return Strings.GoogleError_IneligibleOwner;
            }

            if (message.Contains("CourseTeacherLimitReached", StringComparison.Ordinal))
            {
                return Strings.GoogleError_CourseTeacherLimitReached;
            }

            if (message.Contains("CourseMemberLimitReached", StringComparison.Ordinal))
            {
                return Strings.GoogleError_CourseMemberLimitReached;
            }

            if (message.Contains("UserGroupsMembershipLimitReached", StringComparison.Ordinal))
            {
                return Strings.GoogleError_UserGroupsMembershipLimitReached;
            }

            return null;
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
