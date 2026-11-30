using ClassConsole.Models;
using ClassConsole.Stores;
using ClassConsole.Tests.Services.Google;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace ClassConsole.Tests.Stores
{
    public class ClassroomsStoreTests
    {
        private readonly TestClassroomInteraction _classroomInteraction = new();
        private readonly ClassroomsStore _classroomsStore;
        private readonly List<ClassroomModel> _updated = new();
        private readonly List<ClassroomModel> _removed = new();

        private readonly ClassroomModel _classroom = new() { Id = "1", Name = "Maths", State = ClassroomState.Active, OwnerId = "owner", TeacherCount = 1, StudentCount = 20 };

        public ClassroomsStoreTests()
        {
            _classroomsStore = new ClassroomsStore(_classroomInteraction, new[] { TimeSpan.Zero, TimeSpan.Zero });
            _classroomsStore.ClassroomUpdated += (sender, e) => _updated.Add(e.Classroom);
            _classroomsStore.ClassroomRemoved += (sender, e) => _removed.Add(e.Classroom);

            _classroomInteraction.Classrooms.Add(_classroom);
        }

        private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

        [Fact]
        public async Task LoadAsync_Classrooms_ReplaceTheList()
        {
            int changedCount = 0;
            _classroomsStore.ClassroomsChanged += (sender, e) => changedCount++;

            await LoadAsync(ClassroomState.Active);

            Assert.Same(_classroom, Assert.Single(_classroomsStore.Classrooms));
            Assert.True(_classroomsStore.HasLoaded);
            Assert.Equal(1, changedCount);
        }

        [Fact]
        public async Task LoadAsync_CancelledWhileLoading_KeepsTheClassroomsAlreadyLoaded()
        {
            await LoadAsync(ClassroomState.Active);
            _classroomInteraction.Classrooms.Clear();

            using (CancellationTokenSource cancellation = new())
            {
                cancellation.Cancel();

                await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _classroomsStore.LoadAsync(new ClassroomQuery(), null, cancellation.Token));
            }

            Assert.Same(_classroom, Assert.Single(_classroomsStore.Classrooms));
        }

        [Fact]
        public async Task UpdateClassroomAsync_StillMatchesTheQuery_IsUpdated()
        {
            await LoadAsync(ClassroomState.Active);
            _classroomInteraction.UpdatedClassroom = new ClassroomModel { Id = "1", Name = "Further Maths", State = ClassroomState.Active, OwnerId = "owner" };

            await _classroomsStore.UpdateClassroomAsync(_classroom, new ClassroomChanges { Name = "Further Maths" }, CancellationToken);

            Assert.Equal("Further Maths", _classroom.Name);
            Assert.Same(_classroom, Assert.Single(_updated));
            Assert.Empty(_removed);
        }

        [Fact]
        public async Task UpdateClassroomAsync_ArchivedWhenOnlyActiveLoaded_IsRemoved()
        {
            await LoadAsync(ClassroomState.Active);
            _classroomInteraction.UpdatedClassroom = new ClassroomModel { Id = "1", Name = "Maths", State = ClassroomState.Archived, OwnerId = "owner" };

            await _classroomsStore.UpdateClassroomAsync(_classroom, new ClassroomChanges { State = ClassroomState.Archived }, CancellationToken);

            Assert.Empty(_classroomsStore.Classrooms);
            Assert.Same(_classroom, Assert.Single(_removed));
            Assert.Empty(_updated);
        }

        [Fact]
        public async Task DeleteClassroomAsync_Classroom_IsRemoved()
        {
            await LoadAsync(ClassroomState.Active);

            await _classroomsStore.DeleteClassroomAsync(_classroom, CancellationToken);

            Assert.Empty(_classroomsStore.Classrooms);
            Assert.Same(_classroom, Assert.Single(_removed));
        }

        [Fact]
        public async Task AddMemberAsync_NewStudent_AddsOneToTheCount()
        {
            await _classroomsStore.AddMemberAsync(_classroom, "student@school.org", ClassroomRole.Student, CancellationToken);

            Assert.Equal(21, _classroom.StudentCount);
            Assert.Equal(1, _classroom.TeacherCount);
            Assert.Single(_updated);
        }

        [Fact]
        public async Task AddMemberAsync_AlreadyThere_LeavesTheCountAlone()
        {
            _classroomInteraction.MemberWasAdded = false;

            await _classroomsStore.AddMemberAsync(_classroom, "student@school.org", ClassroomRole.Student, CancellationToken);

            Assert.Equal(20, _classroom.StudentCount);
            Assert.Empty(_updated);
        }

        [Fact]
        public async Task AddMemberAsync_CountNotLoaded_StaysNotLoaded()
        {
            _classroom.StudentCount = null;

            await _classroomsStore.AddMemberAsync(_classroom, "student@school.org", ClassroomRole.Student, CancellationToken);

            Assert.Null(_classroom.StudentCount);
        }

        [Fact]
        public async Task AddMemberAsync_NoEmailFromGoogle_UsesTheOneAskedFor()
        {
            ClassroomMemberModel member = await _classroomsStore.AddMemberAsync(_classroom, "student@school.org", ClassroomRole.Student, CancellationToken);

            Assert.Equal("student@school.org", member.Email);
        }

        [Fact]
        public async Task RemoveMemberAsync_Teacher_TakesOneFromTheCount()
        {
            await LoadAsync(ClassroomState.Active);

            await _classroomsStore.RemoveMemberAsync(_classroom, CreateMember("teacher@school.org", ClassroomRole.Teacher), CancellationToken);

            Assert.Equal(0, _classroom.TeacherCount);
            Assert.Single(_updated);
        }

        [Fact]
        public async Task RemoveMemberAsync_NotInTheClassroom_ChangesNothing()
        {
            await LoadAsync(ClassroomState.Active);
            _classroomInteraction.MemberWasRemoved = false;

            await _classroomsStore.RemoveMemberAsync(_classroom, CreateMember("teacher@school.org", ClassroomRole.Teacher), CancellationToken);

            Assert.Equal(1, _classroom.TeacherCount);
            Assert.Empty(_updated);
        }

        [Fact]
        public async Task RemoveMemberAsync_TheStudentTheListIsFilteredOn_RemovesTheClassroom()
        {
            await LoadAsync(ClassroomState.Active, studentEmail: "student@school.org");

            await _classroomsStore.RemoveMemberAsync(_classroom, CreateMember("STUDENT@school.org", ClassroomRole.Student), CancellationToken);

            Assert.Empty(_classroomsStore.Classrooms);
            Assert.Same(_classroom, Assert.Single(_removed));
        }

        [Fact]
        public async Task RemoveMemberAsync_TransferNotFinished_TriesAgain()
        {
            await LoadAsync(ClassroomState.Active);
            _classroomInteraction.TransferInProgressCount = 2;

            await _classroomsStore.RemoveMemberAsync(_classroom, CreateMember("old-owner@school.org", ClassroomRole.Teacher), CancellationToken);

            Assert.Equal(3, _classroomInteraction.RemoveMemberAttempts);
            Assert.Equal(0, _classroom.TeacherCount);
        }

        [Fact]
        public async Task RemoveMemberAsync_TransferNeverFinishes_GivesUp()
        {
            _classroomInteraction.TransferInProgressCount = 10;

            await Assert.ThrowsAsync<OwnershipTransferInProgressException>(() => _classroomsStore.RemoveMemberAsync(_classroom, CreateMember("old-owner@school.org", ClassroomRole.Teacher), CancellationToken));

            Assert.Equal(3, _classroomInteraction.RemoveMemberAttempts);
        }

        [Fact]
        public async Task TransferOwnershipAsync_NewOwner_KeepsTheCountsAndSetsTheirEmail()
        {
            _classroom.HasDetails = true;
            _classroomInteraction.UpdatedClassroom = new ClassroomModel { Id = "1", Name = "Maths", State = ClassroomState.Active, OwnerId = "new-member" };

            await _classroomsStore.TransferOwnershipAsync(_classroom, "new@school.org", CancellationToken);

            Assert.Equal("new-member", _classroom.OwnerId);
            Assert.Equal("new@school.org", _classroom.OwnerEmail);
            Assert.True(_classroom.HasDetails);
            Assert.Equal(2, _classroom.TeacherCount);
        }

        [Fact]
        public async Task TransferOwnershipAsync_AlreadyTheOwner_DoesNotChangeTheOwner()
        {
            _classroomInteraction.MemberWasAdded = false;
            _classroomInteraction.AddedMemberUserId = "owner";

            await _classroomsStore.TransferOwnershipAsync(_classroom, "owner@school.org", CancellationToken);

            Assert.Equal(0, _classroomInteraction.SetOwnerCount);
        }

        [Fact]
        public void SetMembers_OwnerAmongTheTeachers_TakesTheirEmail()
        {
            List<ClassroomMemberModel> teachers = new()
            {
                new ClassroomMemberModel { UserId = "owner", Email = "owner@school.org", Role = ClassroomRole.Teacher },
                new ClassroomMemberModel { UserId = "other", Email = "other@school.org", Role = ClassroomRole.Teacher }
            };

            _classroomsStore.SetMembers(_classroom, teachers, 25);

            Assert.Equal("owner@school.org", _classroom.OwnerEmail);
            Assert.Equal(2, _classroom.TeacherCount);
            Assert.Equal(25, _classroom.StudentCount);
            Assert.True(_classroom.HasDetails);
            Assert.Single(_updated);
        }

        [Fact]
        public void SetMembers_NothingChanged_DoesNotRaiseClassroomUpdated()
        {
            _classroom.OwnerEmail = "owner@school.org";
            _classroom.HasDetails = true;
            List<ClassroomMemberModel> teachers = new() { new ClassroomMemberModel { UserId = "owner", Email = "owner@school.org", Role = ClassroomRole.Teacher } };

            _classroomsStore.SetMembers(_classroom, teachers, 20);

            Assert.Empty(_updated);
        }

        private async Task LoadAsync(ClassroomState state, string? studentEmail = null)
        {
            ClassroomQuery query = new() { StudentEmail = studentEmail };
            query.States.Add(state);

            await _classroomsStore.LoadAsync(query, null, CancellationToken);
        }

        private static ClassroomMemberModel CreateMember(string email, ClassroomRole role)
        {
            return new ClassroomMemberModel { UserId = "id-" + email, Email = email, Role = role };
        }
    }
}
