namespace ClassConsole.Filtering
{
    public interface IClassroomFilter
    {
        string Name { get; }
        string CriteriaString { get; }

        /// <summary>
        /// What's shown on the filter's chip, e.g. Name contains "maths".
        /// </summary>
        string Description { get; }

        /// <summary>
        /// Local filters are checked against the classrooms already loaded. External ones change what's
        /// asked of Google, so changing them means loading again.
        /// </summary>
        bool IsLocal { get; }
    }
}
