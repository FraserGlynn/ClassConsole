using ClassConsole.Models;
using ClassConsole.Resources;
using System;

namespace ClassConsole.Filtering
{
    public class NameContainsFilter : LocalClassroomFilter
    {
        private readonly string _text;

        public override string Name => Strings.Filter_NameContains;
        public override string CriteriaString => "\"" + _text + "\"";

        public NameContainsFilter(string text)
        {
            _text = text.Trim();
        }

        public override bool Filter(ClassroomModel classroom) => classroom.Name.Contains(_text, StringComparison.OrdinalIgnoreCase);
    }
}
