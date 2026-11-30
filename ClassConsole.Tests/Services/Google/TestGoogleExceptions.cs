using Google;
using Google.Apis.Requests;
using System.Collections.Generic;
using System.Net;

namespace ClassConsole.Tests.Services.Google
{
    /// <summary>
    /// Makes the errors Google's client library throws.
    /// </summary>
    public static class TestGoogleExceptions
    {
        public static GoogleApiException Create(HttpStatusCode statusCode, string message = "", string? reason = null)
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
