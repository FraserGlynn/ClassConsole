using ClassConsole.Services.Updates;
using Xunit;

namespace ClassConsole.Tests.Services.Updates
{
    public class ReleaseNotesTextTests
    {
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("  \n ")]
        [InlineData("##\n\n#")]
        public void FromMarkdown_NothingToShow_ReturnsNull(string? markdown)
        {
            string? text = ReleaseNotesText.FromMarkdown(markdown);

            Assert.Null(text);
        }

        [Fact]
        public void FromMarkdown_Headings_LoseTheirHashes()
        {
            string? text = ReleaseNotesText.FromMarkdown("## What's Changed");

            Assert.Equal("What's Changed", text);
        }

        [Theory]
        [InlineData("- Faster loading")]
        [InlineData("* Faster loading")]
        public void FromMarkdown_ListItems_BecomeBullets(string markdown)
        {
            string? text = ReleaseNotesText.FromMarkdown(markdown);

            Assert.Equal("•  Faster loading", text);
        }

        [Fact]
        public void FromMarkdown_BoldAndLinks_KeepJustTheText()
        {
            string? text = ReleaseNotesText.FromMarkdown("**Fixed** the [sign in](https://github.com/x/y/pull/1) error");

            Assert.Equal("Fixed the sign in error", text);
        }

        [Fact]
        public void FromMarkdown_EscapedCharacters_AreUnescaped()
        {
            string? text = ReleaseNotesText.FromMarkdown(@"Show \*all\* of the\_classrooms");

            Assert.Equal("Show *all* of the_classrooms", text);
        }

        [Fact]
        public void FromMarkdown_WindowsLineEndingsAndBlankLines_AreTidied()
        {
            string? text = ReleaseNotesText.FromMarkdown("## Fixes\r\n\r\n\r\n\r\n- One\r\n- Two\r\n\r\n");

            Assert.Equal("Fixes\n\n•  One\n•  Two", text);
        }
    }
}
