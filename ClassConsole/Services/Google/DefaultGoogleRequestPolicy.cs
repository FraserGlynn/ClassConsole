using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace ClassConsole.Services.Google
{
    /// <summary>
    /// Retries the failures Google is likely to recover from on its own.
    /// </summary>
    public class DefaultGoogleRequestPolicy : IGoogleRequestPolicy
    {
        public virtual int MaxAttempts => 5;

        public virtual TimeSpan RetryDelay => TimeSpan.FromSeconds(2);

        public virtual TimeSpan RetryJitter => TimeSpan.FromSeconds(1);

        public virtual async Task<bool> ShouldRetryResponseAsync(HttpResponseMessage response, CancellationToken cancellationToken)
        {
            switch (response.StatusCode)
            {
                case HttpStatusCode.TooManyRequests:
                case HttpStatusCode.BadGateway:
                case HttpStatusCode.ServiceUnavailable:
                case HttpStatusCode.GatewayTimeout:
                    return true;

                case HttpStatusCode.Forbidden:
                    // Google sometimes uses a 403 instead of a 429 to say slow down
                    return await IsRateLimitResponseAsync(response, cancellationToken);

                case HttpStatusCode.BadRequest:
                    // Google finishes an ownership transfer in the background, and refuses to remove the previous owner until it has
                    string body = await response.Content.ReadAsStringAsync(cancellationToken);
                    return body.Contains("CannotRemoveCourseOwnerTransferIncomplete", StringComparison.Ordinal);

                default:
                    return false;
            }
        }

        public virtual bool ShouldRetryException(Exception exception)
        {
            if (exception is HttpRequestException || exception is IOException)
            {
                return true;
            }

            if (exception is TaskCanceledException taskCanceledException && taskCanceledException.InnerException is TimeoutException)
            {
                return true;
            }

            return false;
        }

        private static async Task<bool> IsRateLimitResponseAsync(HttpResponseMessage response, CancellationToken cancellationToken)
        {
            string body = await response.Content.ReadAsStringAsync(cancellationToken);

            return body.Contains("rateLimitExceeded", StringComparison.OrdinalIgnoreCase)
                || body.Contains("userRateLimitExceeded", StringComparison.OrdinalIgnoreCase)
                || body.Contains("RATE_LIMIT_EXCEEDED", StringComparison.OrdinalIgnoreCase);
        }
    }
}
