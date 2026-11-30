using ClassConsole.Services.Google;
using Xunit;

namespace ClassConsole.Tests.Services.Google
{
    public class DirectoryClientTests
    {
        [Theory]
        [InlineData("jo", "jo")]
        [InlineData(" jo ", "jo")]
        [InlineData("jo@sch", "email:jo@sch*")]
        [InlineData("Jo Sm", "givenName:Jo* familyName:Sm*")]
        [InlineData("Jo  Sm", "givenName:Jo* familyName:Sm*")]
        [InlineData("Mary Ann Sm", "givenName:Mary* familyName:Sm*")]
        [InlineData("O'Brien Jo", "givenName:OBrien* familyName:Jo*")]
        public void BuildQuery_Text_IsTurnedIntoAGoogleQuery(string text, string expected)
        {
            string query = DirectoryClient.BuildQuery(text);

            Assert.Equal(expected, query);
        }
    }
}
