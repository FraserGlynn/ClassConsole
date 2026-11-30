using Avalonia.Media;
using Avalonia.Media.Imaging;
using ClassConsole.Services.Google;
using Serilog;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace ClassConsole.Stores
{
    /// <summary>
    /// People's photos, fetched once each and kept until the app closes.
    /// </summary>
    public class UserPhotoStore
    {
        private static readonly ILogger _logger = Log.ForContext<UserPhotoStore>();

        // Enough to fill a classroom's list quickly without flooding Google with requests
        private const int MaxConcurrent = 4;

        private readonly IDirectoryInteraction _directoryInteraction;
        private readonly Func<byte[], IImage> _decode;
        private readonly SemaphoreSlim _semaphore = new(MaxConcurrent);
        private readonly Dictionary<string, Task<IImage?>> _photos = new(StringComparer.OrdinalIgnoreCase);
        private readonly object _lock = new();

        public UserPhotoStore(IDirectoryInteraction directoryInteraction) : this(directoryInteraction, DecodeBitmap)
        {
        }

        // Tests can't make a real Bitmap without Avalonia running, so they pass their own decode
        public UserPhotoStore(IDirectoryInteraction directoryInteraction, Func<byte[], IImage> decode)
        {
            _directoryInteraction = directoryInteraction;
            _decode = decode;
        }

        /// <summary>
        /// Null if they don't have a photo, or it couldn't be fetched. Never throws.
        /// </summary>
        public Task<IImage?> GetUserPhotoAsync(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                return Task.FromResult<IImage?>(null);
            }

            // Everyone asking for the same person shares one request
            lock (_lock)
            {
                if (_photos.TryGetValue(email, out Task<IImage?>? existing))
                {
                    return existing;
                }

                Task<IImage?> photo = FetchAsync(email);
                _photos[email] = photo;
                return photo;
            }
        }

        // Failures are kept like "no photo", so the letter stays and we don't keep asking Google for the rest of the session
        private async Task<IImage?> FetchAsync(string email)
        {
            await _semaphore.WaitAsync();
            try
            {
                byte[]? bytes = await _directoryInteraction.GetUserPhotoAsync(email, CancellationToken.None);
                if (bytes == null)
                {
                    return null;
                }

                return await Task.Run(() => _decode(bytes));
            }
            catch (Exception ex)
            {
                _logger.Debug(ex, "Couldn't get the photo for {Email}", email);
                return null;
            }
            finally
            {
                _semaphore.Release();
            }
        }

        private static IImage DecodeBitmap(byte[] bytes)
        {
            using (MemoryStream stream = new(bytes))
            {
                return new Bitmap(stream);
            }
        }
    }
}
