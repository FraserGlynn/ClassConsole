using ClassConsole.Models;

namespace ClassConsole.Filtering
{
    public abstract class ExternalClassroomFilter : IClassroomFilter
    {
        public bool IsLocal => false;

        public abstract string Name { get; }
        public abstract string CriteriaString { get; }
        public string Description => Name + " " + CriteriaString;

        public abstract void AddToQuery(ClassroomQuery query);
    }
}
