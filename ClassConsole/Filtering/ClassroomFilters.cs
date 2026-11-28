using ClassConsole.Resources;
using System.Collections.Generic;

namespace ClassConsole.Filtering
{
    /// <summary>
    /// The filters offered in the search box's menu.
    /// </summary>
    public static class ClassroomFilters
    {
        public static IReadOnlyList<ClassroomFilterDefinition> All { get; } = new List<ClassroomFilterDefinition>
        {
            new ClassroomFilterDefinition(Strings.Filter_NameContains, text => new NameContainsFilter(text)),
            new ClassroomFilterDefinition(Strings.Filter_NameStartsWith, text => new NameStartsWithFilter(text)),
            new ClassroomFilterDefinition(Strings.Filter_SectionContains, text => new SectionContainsFilter(text)),
            new ClassroomFilterDefinition(Strings.Filter_SectionStartsWith, text => new SectionStartsWithFilter(text))
        };
    }
}
