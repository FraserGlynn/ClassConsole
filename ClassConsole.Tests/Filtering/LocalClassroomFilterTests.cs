using ClassConsole.Filtering;
using ClassConsole.Models;
using Xunit;

namespace ClassConsole.Tests.Filtering
{
    public class LocalClassroomFilterTests
    {
        private static readonly ClassroomModel _classroom = new() { Name = "Year 7 Maths", Section = "Set 2" };

        [Theory]
        [InlineData("Maths", true)]
        [InlineData("maths", true)]
        [InlineData("  Maths  ", true)]
        [InlineData("English", false)]
        public void NameContains_Filter_MatchesIgnoringCaseAndSpaces(string text, bool expected)
        {
            NameContainsFilter filter = new(text);

            Assert.Equal(expected, filter.Filter(_classroom));
        }

        [Theory]
        [InlineData("year 7", true)]
        [InlineData("Maths", false)]
        public void NameStartsWith_Filter_MatchesOnlyTheStart(string text, bool expected)
        {
            NameStartsWithFilter filter = new(text);

            Assert.Equal(expected, filter.Filter(_classroom));
        }

        [Theory]
        [InlineData("2", true)]
        [InlineData("SET", true)]
        [InlineData("3", false)]
        public void SectionContains_Filter_MatchesIgnoringCase(string text, bool expected)
        {
            SectionContainsFilter filter = new(text);

            Assert.Equal(expected, filter.Filter(_classroom));
        }

        [Theory]
        [InlineData("set", true)]
        [InlineData("2", false)]
        public void SectionStartsWith_Filter_MatchesOnlyTheStart(string text, bool expected)
        {
            SectionStartsWithFilter filter = new(text);

            Assert.Equal(expected, filter.Filter(_classroom));
        }

        [Fact]
        public void NameContains_CriteriaString_IsTrimmedAndQuoted()
        {
            NameContainsFilter filter = new("  maths ");

            Assert.Equal("\"maths\"", filter.CriteriaString);
        }
    }
}
