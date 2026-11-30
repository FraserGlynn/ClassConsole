using ClassConsole.Services.Google;
using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Xunit;

namespace ClassConsole.Tests.Services.Google
{
    public class DefaultGoogleRequestPolicyTests
    {
        private readonly DefaultGoogleRequestPolicy _policy = new();

        [Theory]
        [InlineData(HttpStatusCode.TooManyRequests, true)]
        [InlineData(HttpStatusCode.BadGateway, true)]
        [InlineData(HttpStatusCode.ServiceUnavailable, true)]
        [InlineData(HttpStatusCode.GatewayTimeout, true)]
        [InlineData(HttpStatusCode.BadRequest, false)]
        [InlineData(HttpStatusCode.NotFound, false)]
        [InlineData(HttpStatusCode.Conflict, false)]
        [InlineData(HttpStatusCode.InternalServerError, false)]
        public async Task ShouldRetryResponseAsync_StatusCode_RetriesOnlyThoseLikelyToRecover(HttpStatusCode statusCode, bool expected)
        {
            using (HttpResponseMessage response = new(statusCode))
            {
                bool shouldRetry = await _policy.ShouldRetryResponseAsync(response, TestContext.Current.CancellationToken);

                Assert.Equal(expected, shouldRetry);
            }
        }

        [Theory]
        [InlineData("""{ "error": { "errors": [ { "reason": "rateLimitExceeded" } ] } }""", true)]
        [InlineData("""{ "error": { "errors": [ { "reason": "userRateLimitExceeded" } ] } }""", true)]
        [InlineData("""{ "error": { "status": "RATE_LIMIT_EXCEEDED" } }""", true)]
        [InlineData("""{ "error": { "errors": [ { "reason": "forbidden" } ] } }""", false)]
        public async Task ShouldRetryResponseAsync_Forbidden_RetriesOnlyRateLimits(string body, bool expected)
        {
            using (HttpResponseMessage response = new(HttpStatusCode.Forbidden) { Content = new StringContent(body) })
            {
                bool shouldRetry = await _policy.ShouldRetryResponseAsync(response, TestContext.Current.CancellationToken);

                Assert.Equal(expected, shouldRetry);
            }
        }

        [Theory]
        [InlineData("""{ "error": { "message": "@CannotRemoveCourseOwnerTransferIncomplete" } }""", true)]
        [InlineData("""{ "error": { "message": "Precondition check failed." } }""", false)]
        public async Task ShouldRetryResponseAsync_BadRequest_RetriesOnlyUnfinishedOwnershipTransfers(string body, bool expected)
        {
            using (HttpResponseMessage response = new(HttpStatusCode.BadRequest) { Content = new StringContent(body) })
            {
                bool shouldRetry = await _policy.ShouldRetryResponseAsync(response, TestContext.Current.CancellationToken);

                Assert.Equal(expected, shouldRetry);
            }
        }

        [Fact]
        public void ShouldRetryException_NetworkError_Retries()
        {
            Assert.True(_policy.ShouldRetryException(new HttpRequestException()));
            Assert.True(_policy.ShouldRetryException(new IOException()));
        }

        [Fact]
        public void ShouldRetryException_Timeout_Retries()
        {
            TaskCanceledException timeout = new("Timed out", new TimeoutException());

            Assert.True(_policy.ShouldRetryException(timeout));
        }

        [Fact]
        public void ShouldRetryException_Cancelled_DoesNotRetry()
        {
            Assert.False(_policy.ShouldRetryException(new TaskCanceledException()));
        }

        [Fact]
        public void ShouldRetryException_OtherError_DoesNotRetry()
        {
            Assert.False(_policy.ShouldRetryException(new InvalidOperationException()));
        }
    }
}
