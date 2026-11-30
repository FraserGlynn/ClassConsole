using ClassConsole.Models;
using ClassConsole.Services.Settings;
using System;
using System.Collections.Generic;
using System.Linq;

namespace ClassConsole.Filtering
{
    /// <summary>
    /// Holds the filter chips and the state filter, so the filter bar and the list work
    /// from the same filters.
    /// </summary>
    public class ClassroomFilterManager
    {
        private readonly ISettingsService _settingsService;
        private readonly List<IClassroomFilter> _filters = new();

        // Matches runs for every classroom, so the local filters are picked out once rather than on every call
        private List<LocalClassroomFilter> _localFilters = new();

        public IReadOnlyList<IClassroomFilter> Filters => _filters;

        // Kept apart from the chips as it has its own chip that can't be removed
        public StateFilter StateFilter { get; private set; }

        public event EventHandler<FiltersChangedEventArgs>? FiltersChanged;

        public ClassroomFilterManager(ISettingsService settingsService)
        {
            _settingsService = settingsService;
            StateFilter = new StateFilter(_settingsService.Current.IncludedStates);
        }

        /// <summary>
        /// A teacher or student filter replaces any already there, as Google only takes one of each.
        /// </summary>
        public void Add(IClassroomFilter filter)
        {
            if (filter is TeacherFilter)
            {
                _filters.RemoveAll(existing => existing is TeacherFilter);
            }

            if (filter is StudentFilter)
            {
                _filters.RemoveAll(existing => existing is StudentFilter);
            }

            _filters.Add(filter);
            RaiseFiltersChanged(filter.IsLocal == false);
        }

        public void Remove(IClassroomFilter filter)
        {
            if (_filters.Remove(filter))
            {
                RaiseFiltersChanged(filter.IsLocal == false);
            }
        }

        /// <summary>
        /// Removes the chips. The state filter stays as it is.
        /// </summary>
        public void Clear()
        {
            bool hadExternalFilters = _filters.Any(filter => filter.IsLocal == false);

            _filters.Clear();
            RaiseFiltersChanged(hadExternalFilters);
        }

        public void SetStates(IEnumerable<ClassroomState> states)
        {
            List<ClassroomState> newStates = states.Distinct().ToList();
            if (newStates.Count == 0 || newStates.OrderBy(state => state).SequenceEqual(StateFilter.States.OrderBy(state => state)))
            {
                return;
            }

            StateFilter = new StateFilter(newStates);
            _settingsService.Update(settings => settings.IncludedStates = newStates.ToList());
            RaiseFiltersChanged(true);
        }

        public ClassroomQuery BuildQuery()
        {
            ClassroomQuery query = new();
            StateFilter.AddToQuery(query);

            foreach (ExternalClassroomFilter filter in _filters.OfType<ExternalClassroomFilter>())
            {
                filter.AddToQuery(query);
            }

            return query;
        }

        public bool Matches(ClassroomModel classroom)
        {
            foreach (LocalClassroomFilter filter in _localFilters)
            {
                if (filter.Filter(classroom) == false)
                {
                    return false;
                }
            }

            return true;
        }

        private void RaiseFiltersChanged(bool isQueryChanged)
        {
            _localFilters = _filters.OfType<LocalClassroomFilter>().ToList();
            FiltersChanged?.Invoke(this, new FiltersChangedEventArgs(isQueryChanged));
        }
    }
}
