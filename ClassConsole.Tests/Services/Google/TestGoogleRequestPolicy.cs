using ClassConsole.Services.Google;
using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace ClassConsole.Tests.Services.Google
{
    /// <summary>
    /// Gives whatever answer it's set to, with no waiting between tries.
    /// </summary>
    public class TestGoogleRequestPolicy : IGoogleRequestPolicy
    {
        public bool ShouldRetry { get; set; } = true;

        public int MaxAttempts => 3;

        public TimeSpan RetryDelay => TimeSpan.Zero;

        public TimeSpan RetryJitter => TimeSpan.Zero;

        public Task<bool> ShouldRetryResponseAsync(HttpResponseMessage response, CancellationToken cancellationToken)
        {
            return Task.FromResult(ShouldRetry);
        }

        public bool ShouldRetryException(Exception exception)
        {
            return ShouldRetry;
        }
    }
}
