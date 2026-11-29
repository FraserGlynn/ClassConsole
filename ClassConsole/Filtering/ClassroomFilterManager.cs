using ClassConsole.Models;
using ClassConsole.Services.Settings;
using System;
using System.Collections.Generic;
using System.Linq;

namespace ClassConsole.Filtering
{
    /// <summary>
    /// Holds the search text, the filter chips and the state filter, so the filter bar and the list work
    /// from the same filters.
    /// </summary>
    public class ClassroomFilterManager
    {
        private readonly ISettingsService _settingsService;
        private readonly List<IClassroomFilter> _filters = new();

        public IReadOnlyList<IClassroomFilter> Filters => _filters;

        // Kept apart from the chips as it has its own chip that can't be removed
        public StateFilter StateFilter { get; private set; }

        public string SearchText { get; private set; } = string.Empty;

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
        /// Removes the chips and search text. The state filter stays as it is.
        /// </summary>
        public void Clear()
        {
            bool hadExternalFilters = _filters.Any(filter => filter.IsLocal == false);

            _filters.Clear();
            SearchText = string.Empty;
            RaiseFiltersChanged(hadExternalFilters);
        }

        public void SetSearchText(string text)
        {
            if (text == SearchText)
            {
                return;
            }

            SearchText = text;
            RaiseFiltersChanged(false);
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
            if (MatchesSearchText(classroom) == false)
            {
                return false;
            }

            foreach (LocalClassroomFilter filter in _filters.OfType<LocalClassroomFilter>())
            {
                if (filter.Filter(classroom) == false)
                {
                    return false;
                }
            }

            return true;
        }

        private bool MatchesSearchText(ClassroomModel classroom)
        {
            string text = SearchText.Trim();
            if (text.Length == 0)
            {
                return true;
            }

            return classroom.Name.Contains(text, StringComparison.OrdinalIgnoreCase)
                || classroom.Section.Contains(text, StringComparison.OrdinalIgnoreCase);
        }

        private void RaiseFiltersChanged(bool isQueryChanged)
        {
            FiltersChanged?.Invoke(this, new FiltersChangedEventArgs(isQueryChanged));
        }
    }
}
