using Avalonia;
using Avalonia.Media;
using ClassConsole.Stores;
using ClassConsole.Tests.Services.Google;
using System;
using System.Threading.Tasks;
using Xunit;

namespace ClassConsole.Tests.Stores
{
    public class UserPhotoStoreTests
    {
        private readonly TestDirectoryInteraction _directoryInteraction = new();
        private readonly UserPhotoStore _userPhotoStore;

        public UserPhotoStoreTests()
        {
            _userPhotoStore = new UserPhotoStore(_directoryInteraction, bytes => new TestImage(bytes));
        }

        [Fact]
        public async Task GetUserPhotoAsync_Photo_IsDecoded()
        {
            byte[] bytes = { 1, 2, 3 };
            _directoryInteraction.Photos["jo@school.org"] = bytes;

            IImage? photo = await _userPhotoStore.GetUserPhotoAsync("jo@school.org");

            Assert.Same(bytes, Assert.IsType<TestImage>(photo).Bytes);
        }

        [Fact]
        public async Task GetUserPhotoAsync_NoPhoto_ReturnsNull()
        {
            IImage? photo = await _userPhotoStore.GetUserPhotoAsync("jo@school.org");

            Assert.Null(photo);
        }

        [Fact]
        public async Task GetUserPhotoAsync_SamePersonTwice_AsksGoogleOnce()
        {
            _directoryInteraction.Photos["jo@school.org"] = new byte[] { 1 };

            IImage? first = await _userPhotoStore.GetUserPhotoAsync("jo@school.org");
            IImage? second = await _userPhotoStore.GetUserPhotoAsync("Jo@School.org");

            Assert.Same(first, second);
            Assert.Single(_directoryInteraction.PhotoRequests);
        }

        [Fact]
        public async Task GetUserPhotoAsync_NoPhotoTwice_AsksGoogleOnce()
        {
            await _userPhotoStore.GetUserPhotoAsync("jo@school.org");
            await _userPhotoStore.GetUserPhotoAsync("jo@school.org");

            Assert.Single(_directoryInteraction.PhotoRequests);
        }

        [Fact]
        public async Task GetUserPhotoAsync_Failure_ReturnsNullAndIsNotRetried()
        {
            _directoryInteraction.PhotoException = new InvalidOperationException("Google said no");

            IImage? first = await _userPhotoStore.GetUserPhotoAsync("jo@school.org");
            IImage? second = await _userPhotoStore.GetUserPhotoAsync("jo@school.org");

            Assert.Null(first);
            Assert.Null(second);
            Assert.Single(_directoryInteraction.PhotoRequests);
        }

        [Theory]
        [InlineData("")]
        [InlineData(" ")]
        public async Task GetUserPhotoAsync_NoEmail_ReturnsNullWithoutAskingGoogle(string email)
        {
            IImage? photo = await _userPhotoStore.GetUserPhotoAsync(email);

            Assert.Null(photo);
            Assert.Empty(_directoryInteraction.PhotoRequests);
        }

        // Stands in for a Bitmap, which needs Avalonia running
        private class TestImage : IImage
        {
            public byte[] Bytes { get; }

            public Size Size => new(1, 1);

            public TestImage(byte[] bytes)
            {
                Bytes = bytes;
            }

            public void Draw(DrawingContext context, Rect sourceRect, Rect destRect)
            {
            }
        }
    }
}
