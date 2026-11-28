using ClassConsole.Models;
using ClassConsole.Resources;
using System;

namespace ClassConsole.Filtering
{
    public class SectionContainsFilter : LocalClassroomFilter
    {
        private readonly string _text;

        public override string Name => Strings.Filter_SectionContains;
        public override string CriteriaString => "\"" + _text + "\"";

        public SectionContainsFilter(string text)
        {
            _text = text.Trim();
        }

        public override bool Filter(ClassroomModel classroom) => classroom.Section.Contains(_text, StringComparison.OrdinalIgnoreCase);
    }
}
