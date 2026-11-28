using ClassConsole.Models;

namespace ClassConsole.Filtering
{
    public abstract class LocalClassroomFilter : IClassroomFilter
    {
        public bool IsLocal => true;

        public abstract string Name { get; }
        public abstract string CriteriaString { get; }
        public string Description => Name + " " + CriteriaString;

        public abstract bool Filter(ClassroomModel classroom);
    }
}
