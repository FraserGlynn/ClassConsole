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

        public async Task RunAsync<TItem>(IEnumerable<TItem> items, Func<TItem, Task> processItem, CancellationToken cancellationToken = default)
        {
            IEnumerable<Task> tasks = items.Select(async item =>
            {
                await _semaphore.WaitAsync(cancellationToken);
                try
                {
                    await processItem(item);
                }
                finally
                {
                    _semaphore.Release();
                }
            });

            await Task.WhenAll(tasks);
        }

        public void Dispose()
        {
            _semaphore.Dispose();
        }
    }
}
