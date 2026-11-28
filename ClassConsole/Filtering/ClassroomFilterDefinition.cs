using System;

namespace ClassConsole.Filtering
{
    public class ClassroomFilterDefinition
    {
        public string Name { get; }

        /// <summary>
        /// Makes the filter from what's been typed in the search box.
        /// </summary>
        public Func<string, IClassroomFilter> CreateFilter { get; }

        public ClassroomFilterDefinition(string name, Func<string, IClassroomFilter> createFilter)
        {
            Name = name;
            CreateFilter = createFilter;
        }
    }
}
