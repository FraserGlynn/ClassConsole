using ClassConsole.Models;
using ClassConsole.Resources;
using System;

namespace ClassConsole.Filtering
{
    public class NameStartsWithFilter : LocalClassroomFilter
    {
        private readonly string _text;

        public override string Name => Strings.Filter_NameStartsWith;
        public override string CriteriaString => "\"" + _text + "\"";

        public NameStartsWithFilter(string text)
        {
            _text = text.Trim();
        }

        public override bool Filter(ClassroomModel classroom) => classroom.Name.StartsWith(_text, StringComparison.OrdinalIgnoreCase);
    }
}
