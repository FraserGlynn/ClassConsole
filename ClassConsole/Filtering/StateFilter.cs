using ClassConsole.Models;
using ClassConsole.Resources;
using System.Collections.Generic;
using System.Linq;

namespace ClassConsole.Filtering
{
    public class StateFilter : ExternalClassroomFilter
    {
        public IReadOnlyList<ClassroomState> States { get; }

        public override string Name => Strings.Filter_State;
        public override string CriteriaString => string.Join(", ", States.Select(ClassroomStateNames.GetName));

        public StateFilter(IEnumerable<ClassroomState> states)
        {
            States = states.Distinct().ToList();
        }

        public override void AddToQuery(ClassroomQuery query) => query.States.AddRange(States);
    }
}
