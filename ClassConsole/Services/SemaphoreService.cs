using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ClassConsole.Services
{
    /// <summary>
    /// Only runs so many at a time so we don't flood Google with requests.
    /// </summary>
    public class SemaphoreService : IDisposable
    {
        private readonly SemaphoreSlim _semaphore;

        public SemaphoreService(int maxConcurrent)
        {
            _semaphore = new SemaphoreSlim(maxConcurrent);
        }

        /// <summary>
        /// Throws OperationCanceledException once at the end if it was cancelled. Items still waiting for their turn are skipped.
        /// </summary>
        public async Task RunAsync<TItem>(IEnumerable<TItem> items, Func<TItem, Task> processItem, CancellationToken cancellationToken = default)
        {
            IEnumerable<Task> tasks = items.Select(async item =>
            {
                // Not cancelled here, as with thousands of items waiting that's thousands of exceptions at once,
                // which freezes the app. Each one checks when its turn comes instead.
                await _semaphore.WaitAsync();
                try
                {
                    if (cancellationToken.IsCancellationRequested)
                    {
                        return;
                    }

                    await processItem(item);
                }
                finally
                {
                    _semaphore.Release();
                }
            });

            await Task.WhenAll(tasks);
            cancellationToken.ThrowIfCancellationRequested();
        }

        public void Dispose()
        {
            _semaphore.Dispose();
        }
    }
}
