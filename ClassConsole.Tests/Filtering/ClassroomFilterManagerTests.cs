using ClassConsole.Filtering;
using ClassConsole.Models;
using ClassConsole.Services.Settings;
using ClassConsole.Tests.Services.Settings;
using System.Collections.Generic;
using Xunit;

namespace ClassConsole.Tests.Filtering
{
    public class ClassroomFilterManagerTests
    {
        private readonly TestSettingsService _settingsService = new();
        private readonly List<FiltersChangedEventArgs> _changes = new();
        private readonly ClassroomFilterManager _filterManager;

        public ClassroomFilterManagerTests()
        {
            _filterManager = new ClassroomFilterManager(_settingsService);
            _filterManager.FiltersChanged += (sender, e) => _changes.Add(e);
        }

        [Fact]
        public void Constructor_StateFilter_ComesFromSettings()
        {
            TestSettingsService settingsService = new(new UserSettings { IncludedStates = new() { ClassroomState.Archived } });

            ClassroomFilterManager filterManager = new(settingsService);

            Assert.Equal(new[] { ClassroomState.Archived }, filterManager.StateFilter.States);
        }

        [Fact]
        public void Add_SecondTeacherFilter_ReplacesTheFirst()
        {
            TeacherFilter second = new(new DirectoryUserModel { Email = "second@school.org" });
            _filterManager.Add(new TeacherFilter(new DirectoryUserModel { Email = "first@school.org" }));

            _filterManager.Add(second);

            Assert.Same(second, Assert.Single(_filterManager.Filters));
        }

        [Fact]
        public void Add_SecondStudentFilter_ReplacesTheFirst()
        {
            StudentFilter second = new(new DirectoryUserModel { Email = "second@school.org" });
            _filterManager.Add(new StudentFilter(new DirectoryUserModel { Email = "first@school.org" }));

            _filterManager.Add(second);

            Assert.Same(second, Assert.Single(_filterManager.Filters));
        }

        [Fact]
        public void Add_TeacherAndStudentFilters_KeepsBoth()
        {
            _filterManager.Add(new TeacherFilter(new DirectoryUserModel { Email = "teacher@school.org" }));

            _filterManager.Add(new StudentFilter(new DirectoryUserModel { Email = "student@school.org" }));

            Assert.Equal(2, _filterManager.Filters.Count);
        }

        [Fact]
        public void Add_LocalFilter_DoesNotChangeTheQuery()
        {
            _filterManager.Add(new NameContainsFilter("maths"));

            Assert.False(Assert.Single(_changes).IsQueryChanged);
        }

        [Fact]
        public void Add_ExternalFilter_ChangesTheQuery()
        {
            _filterManager.Add(new TeacherFilter(new DirectoryUserModel { Email = "teacher@school.org" }));

            Assert.True(Assert.Single(_changes).IsQueryChanged);
        }

        [Fact]
        public void Remove_FilterNotThere_DoesNotRaiseFiltersChanged()
        {
            _filterManager.Remove(new NameContainsFilter("maths"));

            Assert.Empty(_changes);
        }

        [Fact]
        public void Clear_OnlyLocalFilters_DoesNotChangeTheQuery()
        {
            _filterManager.Add(new NameContainsFilter("maths"));
            _changes.Clear();

            _filterManager.Clear();

            Assert.Empty(_filterManager.Filters);
            Assert.False(Assert.Single(_changes).IsQueryChanged);
        }

        [Fact]
        public void Clear_WithExternalFilter_ChangesTheQuery()
        {
            _filterManager.Add(new NameContainsFilter("maths"));
            _filterManager.Add(new TeacherFilter(new DirectoryUserModel { Email = "teacher@school.org" }));
            _changes.Clear();

            _filterManager.Clear();

            Assert.True(Assert.Single(_changes).IsQueryChanged);
        }

        [Fact]
        public void SetStates_NewStates_SavesThemAndChangesTheQuery()
        {
            _filterManager.SetStates(new[] { ClassroomState.Active, ClassroomState.Archived });

            Assert.Equal(new[] { ClassroomState.Active, ClassroomState.Archived }, _settingsService.Current.IncludedStates);
            Assert.True(Assert.Single(_changes).IsQueryChanged);
        }

        [Fact]
        public void SetStates_SameStatesInAnotherOrder_DoesNothing()
        {
            _filterManager.SetStates(new[] { ClassroomState.Archived, ClassroomState.Active });
            _changes.Clear();

            _filterManager.SetStates(new[] { ClassroomState.Active, ClassroomState.Archived, ClassroomState.Active });

            Assert.Empty(_changes);
            Assert.Equal(1, _settingsService.UpdateCount);
        }

        [Fact]
        public void SetStates_NoStates_DoesNothing()
        {
            _filterManager.SetStates(new List<ClassroomState>());

            Assert.Empty(_changes);
            Assert.Equal(0, _settingsService.UpdateCount);
        }

        [Fact]
        public void BuildQuery_ExternalFilters_AreAllAdded()
        {
            _filterManager.SetStates(new[] { ClassroomState.Archived });
            _filterManager.Add(new TeacherFilter(new DirectoryUserModel { Email = "teacher@school.org" }));
            _filterManager.Add(new StudentFilter(new DirectoryUserModel { Email = "student@school.org" }));
            _filterManager.Add(new NameContainsFilter("maths"));

            ClassroomQuery query = _filterManager.BuildQuery();

            Assert.Equal(new[] { ClassroomState.Archived }, query.States);
            Assert.Equal("teacher@school.org", query.TeacherEmail);
            Assert.Equal("student@school.org", query.StudentEmail);
        }

        [Fact]
        public void Matches_NoFilters_MatchesEverything()
        {
            bool matches = _filterManager.Matches(new ClassroomModel { Name = "Anything" });

            Assert.True(matches);
        }

        [Fact]
        public void Matches_SeveralLocalFilters_NeedsAllOfThem()
        {
            _filterManager.Add(new NameContainsFilter("maths"));
            _filterManager.Add(new SectionContainsFilter("set 2"));

            Assert.True(_filterManager.Matches(new ClassroomModel { Name = "Maths", Section = "Set 2" }));
            Assert.False(_filterManager.Matches(new ClassroomModel { Name = "Maths", Section = "Set 3" }));
        }

        [Fact]
        public void Matches_AfterRemovingAFilter_NoLongerUsesIt()
        {
            NameContainsFilter filter = new("maths");
            _filterManager.Add(filter);

            _filterManager.Remove(filter);

            Assert.True(_filterManager.Matches(new ClassroomModel { Name = "English" }));
        }
    }
}
