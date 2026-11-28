using Google.Apis.Http;
using Serilog;
using System;
using System.Threading.Tasks;

namespace ClassConsole.Services.Google
{
    /// <summary>
    /// Plugs IGoogleRequestPolicy into Google's client library. Only retries are logged here, so whoever
    /// handles a failure can decide whether it's an error.
    /// </summary>
    public class GoogleRetryHandler : IHttpUnsuccessfulResponseHandler, IHttpExceptionHandler
    {
        private static readonly ILogger _logger = Log.ForContext<GoogleRetryHandler>();

        private readonly IGoogleRequestPolicy _requestPolicy;

        public GoogleRetryHandler(IGoogleRequestPolicy requestPolicy)
        {
            _requestPolicy = requestPolicy;
        }

        public async Task<bool> HandleResponseAsync(HandleUnsuccessfulResponseArgs args)
        {
            if (args.SupportsRetry == false)
            {
                return false;
            }

            if (await _requestPolicy.ShouldRetryResponseAsync(args.Response, args.CancellationToken) == false)
            {
                return false;
            }

            TimeSpan delay = args.Response.Headers.RetryAfter?.Delta ?? GetRetryDelay(args.CurrentFailedTry);
            _logger.Warning("{Method} {Uri} returned {StatusCode} on attempt {Attempt}, trying again in {DelaySeconds:N1} seconds",
                args.Request.Method, args.Request.RequestUri, (int)args.Response.StatusCode, args.CurrentFailedTry, delay.TotalSeconds);

            await Task.Delay(delay, args.CancellationToken);
            return true;
        }

        public async Task<bool> HandleExceptionAsync(HandleExceptionArgs args)
        {
            if (args.SupportsRetry == false || args.CancellationToken.IsCancellationRequested)
            {
                return false;
            }

            if (_requestPolicy.ShouldRetryException(args.Exception) == false)
            {
                return false;
            }

            TimeSpan delay = GetRetryDelay(args.CurrentFailedTry);
            _logger.Warning(args.Exception, "{Method} {Uri} failed on attempt {Attempt}, trying again in {DelaySeconds:N1} seconds",
                args.Request.Method, args.Request.RequestUri, args.CurrentFailedTry, delay.TotalSeconds);

            await Task.Delay(delay, args.CancellationToken);
            return true;
        }

        private TimeSpan GetRetryDelay(int attempt)
        {
            TimeSpan delay = TimeSpan.FromMilliseconds(_requestPolicy.RetryDelay.TotalMilliseconds * Math.Pow(2, attempt - 1));
            return delay + TimeSpan.FromMilliseconds(Random.Shared.Next((int)_requestPolicy.RetryJitter.TotalMilliseconds + 1));
        }
    }
}
