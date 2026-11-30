using ClassConsole.Services.Google;
using ClassConsole.Services.Settings;
using ClassConsole.Tests.Services.Settings;
using Google.Apis.Admin.Directory.directory_v1.Data;
using System;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace ClassConsole.Tests.Services.Google
{
    public class DirectoryInteractionTests : IDisposable
    {
        private readonly TestSettingsService _settingsService = new(new UserSettings { AdminEmail = "admin@school.org" });
        private readonly TestDirectoryClient _directoryClient = new();
        private readonly GoogleServiceProvider _googleServiceProvider;
        private readonly DirectoryInteraction _directoryInteraction;

        public DirectoryInteractionTests()
        {
            _googleServiceProvider = new GoogleServiceProvider(_settingsService, new TestGoogleRequestPolicy());
            _directoryInteraction = new DirectoryInteraction(_googleServiceProvider, _directoryClient);
        }

        public void Dispose()
        {
            _googleServiceProvider.Dispose();
        }

        private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

        [Theory]
        [InlineData("-_-_", new byte[] { 0xFB, 0xFF, 0xBF })]
        [InlineData("-_8", new byte[] { 0xFB, 0xFF })]
        [InlineData("-_8=", new byte[] { 0xFB, 0xFF })]
        public async Task GetUserPhotoAsync_WebSafeBase64_IsDecoded(string photoData, byte[] expected)
        {
            _directoryClient.Photos["jo@school.org"] = new UserPhoto { PhotoData = photoData };

            byte[]? photo = await _directoryInteraction.GetUserPhotoAsync("jo@school.org", CancellationToken);

            Assert.Equal(expected, photo);
        }

        [Fact]
        public async Task GetUserPhotoAsync_NoPhoto_ReturnsNull()
        {
            byte[]? photo = await _directoryInteraction.GetUserPhotoAsync("jo@school.org", CancellationToken);

            Assert.Null(photo);
        }
    }
}
