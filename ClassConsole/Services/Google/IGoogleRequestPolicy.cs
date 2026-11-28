using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace ClassConsole.Services.Google
{
    /// <summary>
    /// Decides whether a failed request to Google is worth trying again.
    /// </summary>
    public interface IGoogleRequestPolicy
    {
        /// <summary>
        /// Including the first attempt.
        /// </summary>
        int MaxAttempts { get; }

        /// <summary>
        /// Doubles on each retry, unless Google asks for a particular wait.
        /// </summary>
        TimeSpan RetryDelay { get; }

        /// <summary>
        /// Added at random to each wait so requests that failed together don't all retry together.
        /// </summary>
        TimeSpan RetryJitter { get; }

        Task<bool> ShouldRetryResponseAsync(HttpResponseMessage response, CancellationToken cancellationToken);

        bool ShouldRetryException(Exception exception);
    }
}
