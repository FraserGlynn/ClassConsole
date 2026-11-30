using ClassConsole.Services.Google;
using Xunit;

namespace ClassConsole.Tests.Services.Google
{
    public class ServiceAccountKeyTests
    {
        private const string PrivateKey = "-----BEGIN PRIVATE KEY-----\nABC123\n-----END PRIVATE KEY-----\n";

        [Fact]
        public void TryRead_ServiceAccountKey_ReadsTheEmailAndKey()
        {
            string json = """{ "type": "service_account", "client_email": "app@project.iam.gserviceaccount.com", "private_key": "-----BEGIN PRIVATE KEY-----\nABC123\n-----END PRIVATE KEY-----\n" }""";

            ServiceAccountKey? key = ServiceAccountKey.TryRead(json);

            Assert.NotNull(key);
            Assert.Equal("app@project.iam.gserviceaccount.com", key.ClientEmail);
            Assert.Equal(PrivateKey, key.PrivateKey);
        }

        [Theory]
        [InlineData("""{ "type": "authorized_user", "client_email": "a@b.com", "private_key": "key" }""")]
        [InlineData("""{ "type": "service_account", "private_key": "key" }""")]
        [InlineData("""{ "type": "service_account", "client_email": "a@b.com", "private_key": " " }""")]
        [InlineData("""{ "type": "service_account", "client_email": 5, "private_key": "key" }""")]
        [InlineData("""[ "service_account" ]""")]
        [InlineData("not json")]
        [InlineData("")]
        public void TryRead_NotAServiceAccountKey_ReturnsNull(string json)
        {
            ServiceAccountKey? key = ServiceAccountKey.TryRead(json);

            Assert.Null(key);
        }

        [Fact]
        public void TryReadPrivateKey_WrittenOutNewLines_AreTurnedIntoRealOnes()
        {
            string pasted = "  -----BEGIN PRIVATE KEY-----\\nABC123\\n-----END PRIVATE KEY-----  ";

            string? privateKey = ServiceAccountKey.TryReadPrivateKey(pasted);

            Assert.Equal(PrivateKey, privateKey);
        }

        [Fact]
        public void TryReadPrivateKey_NoNewLineAtTheEnd_AddsOne()
        {
            string? privateKey = ServiceAccountKey.TryReadPrivateKey("-----BEGIN PRIVATE KEY-----\nABC123\n-----END PRIVATE KEY-----");

            Assert.Equal(PrivateKey, privateKey);
        }

        [Theory]
        [InlineData("ABC123")]
        [InlineData("-----BEGIN PRIVATE KEY-----\nABC123")]
        [InlineData("ABC123\n-----END PRIVATE KEY-----")]
        public void TryReadPrivateKey_NotAPrivateKey_ReturnsNull(string text)
        {
            string? privateKey = ServiceAccountKey.TryReadPrivateKey(text);

            Assert.Null(privateKey);
        }
    }
}
