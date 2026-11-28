using ClassConsole.Models;
using ClassConsole.Resources;
using System;

namespace ClassConsole.Filtering
{
    public class SectionStartsWithFilter : LocalClassroomFilter
    {
        private readonly string _text;

        public override string Name => Strings.Filter_SectionStartsWith;
        public override string CriteriaString => "\"" + _text + "\"";

        public SectionStartsWithFilter(string text)
        {
            _text = text.Trim();
        }

        public override bool Filter(ClassroomModel classroom) => classroom.Section.StartsWith(_text, StringComparison.OrdinalIgnoreCase);
    }
}
