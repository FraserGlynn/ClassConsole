using ClassConsole.Resources;
using ClassConsole.Services.Google;
using Google;
using Google.Apis.Auth.OAuth2.Responses;
using Google.Apis.Requests;
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Xunit;

namespace ClassConsole.Tests.Services.Google
{
    public class GoogleErrorsTests
    {
        private const string AdminEmail = "admin@school.org";

        [Fact]
        public void ToClassConsoleException_AlreadyConverted_IsReturnedAsItIs()
        {
            ClassConsoleException original = new("Already explained");

            ClassConsoleException converted = GoogleErrors.ToClassConsoleException(original, AdminEmail);

            Assert.Same(original, converted);
        }

        [Fact]
        public void ToClassConsoleException_AnyError_KeepsTheOriginalAsInnerException()
        {
            InvalidOperationException original = new("Something broke");

            ClassConsoleException converted = GoogleErrors.ToClassConsoleException(original, AdminEmail);

            Assert.Same(original, converted.InnerException);
        }

        [Theory]
        [InlineData("unauthorized_client")]
        [InlineData("access_denied")]
        public void ToClassConsoleException_SignInRefusedWithScopes_ListsTheScopes(string error)
        {
            List<string> scopes = new() { "scope.one", "scope.two" };

            ClassConsoleException converted = GoogleErrors.ToClassConsoleException(CreateTokenException(error), AdminEmail, scopes);

            Assert.Equal(string.Format(Strings.GoogleError_ScopesNotGranted, "scope.one" + Environment.NewLine + "scope.two"), converted.Message);
        }

        [Fact]
        public void ToClassConsoleException_SignInRefusedWithoutScopes_SaysDelegationIsNotAuthorised()
        {
            ClassConsoleException converted = GoogleErrors.ToClassConsoleException(CreateTokenException("unauthorized_client"), AdminEmail);

            Assert.Equal(string.Format(Strings.GoogleError_DelegationNotAuthorised, AdminEmail), converted.Message);
        }

        [Fact]
        public void ToClassConsoleException_InvalidGrant_SaysSo()
        {
            ClassConsoleException converted = GoogleErrors.ToClassConsoleException(CreateTokenException("invalid_grant"), AdminEmail);

            Assert.Equal(string.Format(Strings.GoogleError_InvalidGrant, AdminEmail), converted.Message);
        }

        [Fact]
        public void ToClassConsoleException_OtherSignInError_UsesGooglesDescription()
        {
            TokenResponseException exception = CreateTokenException("server_error", "Something went wrong");

            ClassConsoleException converted = GoogleErrors.ToClassConsoleException(exception, AdminEmail);

            Assert.Equal(string.Format(Strings.GoogleError_Other, "Something went wrong"), converted.Message);
        }

        [Fact]
        public void ToClassConsoleException_ApiNotEnabled_NamesTheApi()
        {
            GoogleApiException exception = CreateApiException(HttpStatusCode.Forbidden, "Classroom API has not been used in project 123", "accessNotConfigured");

            ClassConsoleException converted = GoogleErrors.ToClassConsoleException(exception, AdminEmail);

            Assert.Equal(string.Format(Strings.GoogleError_ApiNotEnabled, "Google Classroom API"), converted.Message);
        }

        [Fact]
        public void ToClassConsoleException_ApiNotEnabledInResponseContent_NamesTheApi()
        {
            GoogleApiException exception = new("admin", "Forbidden")
            {
                HttpStatusCode = HttpStatusCode.Forbidden,
                Error = new RequestError { ErrorResponseContent = """{ "error": { "status": "SERVICE_DISABLED" } }""" }
            };

            ClassConsoleException converted = GoogleErrors.ToClassConsoleException(exception, AdminEmail);

            Assert.Equal(string.Format(Strings.GoogleError_ApiNotEnabled, "Admin SDK API"), converted.Message);
        }

        [Fact]
        public void ToClassConsoleException_OtherForbidden_SaysPermissionDenied()
        {
            GoogleApiException exception = CreateApiException(HttpStatusCode.Forbidden, "The caller does not have permission", "forbidden");

            ClassConsoleException converted = GoogleErrors.ToClassConsoleException(exception, AdminEmail);

            Assert.Equal(string.Format(Strings.GoogleError_PermissionDenied, AdminEmail), converted.Message);
        }

        [Fact]
        public void ToClassConsoleException_Unauthorized_SaysInvalidGrant()
        {
            GoogleApiException exception = CreateApiException(HttpStatusCode.Unauthorized, "Unauthorized");

            ClassConsoleException converted = GoogleErrors.ToClassConsoleException(exception, AdminEmail);

            Assert.Equal(string.Format(Strings.GoogleError_InvalidGrant, AdminEmail), converted.Message);
        }

        [Fact]
        public void ToClassConsoleException_NotFound_SaysTheClassroomIsGone()
        {
            GoogleApiException exception = CreateApiException(HttpStatusCode.NotFound, "Requested entity was not found.");

            ClassConsoleException converted = GoogleErrors.ToClassConsoleException(exception, AdminEmail);

            Assert.Equal(Strings.GoogleError_ClassroomNotFound, converted.Message);
        }

        public static TheoryData<string, string> ReasonMessages => new()
        {
            { "@CourseNotModifiable The course is not modifiable", Strings.GoogleError_CourseNotModifiable },
            { "@CourseTitleCannotContainUrl The title can't contain a URL", Strings.GoogleError_CourseTitleCannotContainUrl },
            { "@InactiveCourseOwner The owner is inactive", Strings.GoogleError_InactiveCourseOwner },
            { "@IneligibleOwner The owner isn't eligible", Strings.GoogleError_IneligibleOwner },
            { "@CourseTeacherLimitReached Too many teachers", Strings.GoogleError_CourseTeacherLimitReached },
            { "@CourseMemberLimitReached Too many members", Strings.GoogleError_CourseMemberLimitReached },
            { "@UserGroupsMembershipLimitReached Too many groups", Strings.GoogleError_UserGroupsMembershipLimitReached }
        };

        [Theory]
        [MemberData(nameof(ReasonMessages))]
        public void ToClassConsoleException_RefusedWithAReason_ExplainsTheReason(string googleMessage, string expected)
        {
            GoogleApiException exception = CreateApiException(HttpStatusCode.BadRequest, googleMessage);

            ClassConsoleException converted = GoogleErrors.ToClassConsoleException(exception, AdminEmail);

            Assert.Equal(expected, converted.Message);
        }

        [Fact]
        public void ToClassConsoleException_UnknownApiError_UsesGooglesMessage()
        {
            GoogleApiException exception = CreateApiException(HttpStatusCode.BadRequest, "Something unexpected");

            ClassConsoleException converted = GoogleErrors.ToClassConsoleException(exception, AdminEmail);

            Assert.Equal(string.Format(Strings.GoogleError_Other, "Something unexpected"), converted.Message);
        }

        public static TheoryData<Exception> ConnectionErrors => new()
        {
            new HttpRequestException(),
            new IOException(),
            new TaskCanceledException()
        };

        [Theory]
        [MemberData(nameof(ConnectionErrors))]
        public void ToClassConsoleException_ConnectionError_SaysThereIsNoConnection(Exception exception)
        {
            ClassConsoleException converted = GoogleErrors.ToClassConsoleException(exception, AdminEmail);

            Assert.Equal(Strings.GoogleError_NoConnection, converted.Message);
        }

        [Fact]
        public void ToClassConsoleException_OtherError_UsesItsMessage()
        {
            ClassConsoleException converted = GoogleErrors.ToClassConsoleException(new InvalidOperationException("Something broke"), AdminEmail);

            Assert.Equal(string.Format(Strings.GoogleError_Other, "Something broke"), converted.Message);
        }

        private static TokenResponseException CreateTokenException(string error, string? description = null)
        {
            return new TokenResponseException(new TokenErrorResponse { Error = error, ErrorDescription = description }, HttpStatusCode.BadRequest);
        }

        private static GoogleApiException CreateApiException(HttpStatusCode statusCode, string message, string? reason = null)
        {
            RequestError error = new() { Code = (int)statusCode, Message = message };
            if (reason != null)
            {
                error.Errors = new List<SingleError> { new SingleError { Reason = reason } };
            }

            return new GoogleApiException("classroom", message) { HttpStatusCode = statusCode, Error = error };
        }
    }
}
