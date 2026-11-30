using ClassConsole.Services.Google;
using Google.Apis.Http;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace ClassConsole.Tests.Services.Google
{
    public class GoogleRetryHandlerTests
    {
        private readonly TestGoogleRequestPolicy _requestPolicy = new();
        private readonly GoogleRetryHandler _retryHandler;

        public GoogleRetryHandlerTests()
        {
            _retryHandler = new GoogleRetryHandler(_requestPolicy);
        }

        [Fact]
        public async Task HandleResponseAsync_PolicySaysRetry_Retries()
        {
            bool retried = await _retryHandler.HandleResponseAsync(CreateResponseArgs(currentFailedTry: 1));

            Assert.True(retried);
        }

        [Fact]
        public async Task HandleResponseAsync_PolicySaysNo_DoesNotRetry()
        {
            _requestPolicy.ShouldRetry = false;

            bool retried = await _retryHandler.HandleResponseAsync(CreateResponseArgs(currentFailedTry: 1));

            Assert.False(retried);
        }

        [Fact]
        public async Task HandleResponseAsync_OutOfTries_DoesNotRetry()
        {
            bool retried = await _retryHandler.HandleResponseAsync(CreateResponseArgs(currentFailedTry: 3));

            Assert.False(retried);
        }

        [Fact]
        public async Task HandleExceptionAsync_PolicySaysRetry_Retries()
        {
            bool retried = await _retryHandler.HandleExceptionAsync(CreateExceptionArgs(currentFailedTry: 1, CancellationToken.None));

            Assert.True(retried);
        }

        [Fact]
        public async Task HandleExceptionAsync_PolicySaysNo_DoesNotRetry()
        {
            _requestPolicy.ShouldRetry = false;

            bool retried = await _retryHandler.HandleExceptionAsync(CreateExceptionArgs(currentFailedTry: 1, CancellationToken.None));

            Assert.False(retried);
        }

        [Fact]
        public async Task HandleExceptionAsync_OutOfTries_DoesNotRetry()
        {
            bool retried = await _retryHandler.HandleExceptionAsync(CreateExceptionArgs(currentFailedTry: 3, CancellationToken.None));

            Assert.False(retried);
        }

        [Fact]
        public async Task HandleExceptionAsync_Cancelled_DoesNotRetry()
        {
            using (CancellationTokenSource cancellation = new())
            {
                cancellation.Cancel();

                bool retried = await _retryHandler.HandleExceptionAsync(CreateExceptionArgs(currentFailedTry: 1, cancellation.Token));

                Assert.False(retried);
            }
        }

        private static HandleUnsuccessfulResponseArgs CreateResponseArgs(int currentFailedTry)
        {
            return new HandleUnsuccessfulResponseArgs
            {
                Request = new HttpRequestMessage(HttpMethod.Get, "https://classroom.googleapis.com/v1/courses"),
                Response = new HttpResponseMessage(HttpStatusCode.ServiceUnavailable),
                TotalTries = 3,
                CurrentFailedTry = currentFailedTry,
                CancellationToken = CancellationToken.None
            };
        }

        private static HandleExceptionArgs CreateExceptionArgs(int currentFailedTry, CancellationToken cancellationToken)
        {
            return new HandleExceptionArgs
            {
                Request = new HttpRequestMessage(HttpMethod.Get, "https://classroom.googleapis.com/v1/courses"),
                Exception = new HttpRequestException(),
                TotalTries = 3,
                CurrentFailedTry = currentFailedTry,
                CancellationToken = cancellationToken
            };
        }
    }
}
