using ClassConsole.Models;
using ClassConsole.Resources;
using ClassConsole.Services.Google;
using ClassConsole.Services.Settings;
using ClassConsole.Tests.Services.Settings;
using Google;
using Google.Apis.Classroom.v1.Data;
using System;
using System.Collections.Generic;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using CourseStatesEnum = Google.Apis.Classroom.v1.CoursesResource.ListRequest.CourseStatesEnum;

namespace ClassConsole.Tests.Services.Google
{
    public class ClassroomInteractionTests : IDisposable
    {
        private readonly TestSettingsService _settingsService = new(new UserSettings { AdminEmail = "admin@school.org" });
        private readonly TestClassroomClient _classroomClient = new();
        private readonly TestDirectoryClient _directoryClient = new();
        private readonly GoogleServiceProvider _googleServiceProvider;
        private readonly ClassroomInteraction _classroomInteraction;

        public ClassroomInteractionTests()
        {
            _googleServiceProvider = new GoogleServiceProvider(_settingsService, new TestGoogleRequestPolicy());
            _classroomInteraction = new ClassroomInteraction(_googleServiceProvider, _classroomClient, _directoryClient);
        }

        public void Dispose()
        {
            _googleServiceProvider.Dispose();
        }

        private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

        [Fact]
        public async Task ListClassroomsAsync_Query_IsPassedToGoogleWithoutUnknownStates()
        {
            ClassroomQuery query = new() { TeacherEmail = "teacher@school.org", StudentEmail = "student@school.org" };
            query.States.AddRange(new[] { ClassroomState.Active, ClassroomState.Unknown, ClassroomState.Archived });

            await _classroomInteraction.ListClassroomsAsync(query, null, CancellationToken);

            Assert.Equal(new[] { CourseStatesEnum.ACTIVE, CourseStatesEnum.ARCHIVED }, _classroomClient.ListedStates);
            Assert.Equal("teacher@school.org", _classroomClient.ListedTeacherId);
            Assert.Equal("student@school.org", _classroomClient.ListedStudentId);
        }

        [Fact]
        public async Task ListClassroomsAsync_Courses_AreTurnedIntoClassrooms()
        {
            _classroomClient.Courses.Add(new Course
            {
                Id = "1",
                Name = "Maths",
                Section = "Set 2",
                Room = "B12",
                DescriptionHeading = "Year 7 Maths",
                Description = "Algebra",
                CourseState = "ARCHIVED",
                OwnerId = "owner"
            });

            List<ClassroomModel> classrooms = await _classroomInteraction.ListClassroomsAsync(new ClassroomQuery(), null, CancellationToken);

            ClassroomModel classroom = Assert.Single(classrooms);
            Assert.Equal("1", classroom.Id);
            Assert.Equal("Maths", classroom.Name);
            Assert.Equal("Set 2", classroom.Section);
            Assert.Equal("B12", classroom.Room);
            Assert.Equal("Year 7 Maths", classroom.Heading);
            Assert.Equal("Algebra", classroom.Description);
            Assert.Equal(ClassroomState.Archived, classroom.State);
            Assert.Equal("owner", classroom.OwnerId);
        }

        [Fact]
        public async Task ListClassroomsAsync_StateGoogleAddsLater_IsUnknown()
        {
            _classroomClient.Courses.Add(new Course { Id = "1", CourseState = "SOMETHING_NEW" });

            List<ClassroomModel> classrooms = await _classroomInteraction.ListClassroomsAsync(new ClassroomQuery(), null, CancellationToken);

            Assert.Equal(ClassroomState.Unknown, Assert.Single(classrooms).State);
        }

        [Fact]
        public async Task ListClassroomsAsync_GoogleFails_ExplainsTheError()
        {
            _classroomClient.ListCoursesException = TestGoogleExceptions.Create(HttpStatusCode.Forbidden, "The caller does not have permission");

            ClassConsoleException exception = await Assert.ThrowsAsync<ClassConsoleException>(() => _classroomInteraction.ListClassroomsAsync(new ClassroomQuery(), null, CancellationToken));

            Assert.Equal(string.Format(Strings.GoogleError_PermissionDenied, "admin@school.org"), exception.Message);
        }

        [Fact]
        public async Task ListClassroomsAsync_Cancelled_LetsTheErrorThroughAsItIs()
        {
            using (CancellationTokenSource cancellation = new())
            {
                cancellation.Cancel();
                _classroomClient.ListCoursesException = new TaskCanceledException();

                await Assert.ThrowsAsync<TaskCanceledException>(() => _classroomInteraction.ListClassroomsAsync(new ClassroomQuery(), null, cancellation.Token));
            }
        }

        [Fact]
        public async Task LoadDetailsAsync_Classroom_GetsItsOwnerAndCounts()
        {
            _directoryClient.Emails["owner"] = "owner@school.org";
            _classroomClient.Teachers.Add(TestClassroomClient.CreateTeacher("owner@school.org"));
            _classroomClient.Students.Add(TestClassroomClient.CreateStudent("one@school.org"));
            _classroomClient.Students.Add(TestClassroomClient.CreateStudent("two@school.org"));
            ClassroomModel classroom = new() { Id = "1", OwnerId = "owner" };

            await _classroomInteraction.LoadDetailsAsync(classroom, CancellationToken);

            Assert.Equal("owner@school.org", classroom.OwnerEmail);
            Assert.Equal(1, classroom.TeacherCount);
            Assert.Equal(2, classroom.StudentCount);
            Assert.True(classroom.HasDetails);
        }

        [Fact]
        public async Task LoadDetailsAsync_SameOwnerTwice_LooksThemUpOnce()
        {
            _directoryClient.Emails["owner"] = "owner@school.org";

            await _classroomInteraction.LoadDetailsAsync(new ClassroomModel { Id = "1", OwnerId = "owner" }, CancellationToken);
            await _classroomInteraction.LoadDetailsAsync(new ClassroomModel { Id = "2", OwnerId = "owner" }, CancellationToken);

            Assert.Equal(1, _directoryClient.LookupCount);
        }

        [Fact]
        public async Task LoadDetailsAsync_AfterTheConnectionChanges_LooksTheOwnerUpAgain()
        {
            _directoryClient.Emails["owner"] = "owner@school.org";
            await _classroomInteraction.LoadDetailsAsync(new ClassroomModel { Id = "1", OwnerId = "owner" }, CancellationToken);

            _settingsService.Update(settings => settings.AdminEmail = "other-admin@school.org");
            await _classroomInteraction.LoadDetailsAsync(new ClassroomModel { Id = "2", OwnerId = "owner" }, CancellationToken);

            Assert.Equal(2, _directoryClient.LookupCount);
        }

        [Fact]
        public async Task LoadDetailsAsync_OwnerLookupFails_StillLoadsTheCounts()
        {
            _directoryClient.LookupException = TestGoogleExceptions.Create(HttpStatusCode.Forbidden, "Not authorized");
            _classroomClient.Students.Add(TestClassroomClient.CreateStudent("one@school.org"));
            ClassroomModel classroom = new() { Id = "1", OwnerId = "owner" };

            await _classroomInteraction.LoadDetailsAsync(classroom, CancellationToken);

            Assert.Null(classroom.OwnerEmail);
            Assert.Equal(1, classroom.StudentCount);
            Assert.True(classroom.HasDetails);
        }

        [Fact]
        public async Task UpdateClassroomAsync_SomeChanges_SendsOnlyThoseFields()
        {
            ClassroomChanges changes = new() { Name = "Maths", Description = string.Empty, State = ClassroomState.Archived };

            await _classroomInteraction.UpdateClassroomAsync("1", changes, CancellationToken);

            Assert.Equal("name,description,courseState", _classroomClient.PatchedUpdateMask);
            Assert.Equal("Maths", _classroomClient.PatchedCourse!.Name);
            Assert.Equal(string.Empty, _classroomClient.PatchedCourse.Description);
            Assert.Equal("ARCHIVED", _classroomClient.PatchedCourse.CourseState);
            Assert.Null(_classroomClient.PatchedCourse.Section);
        }

        [Fact]
        public async Task DeleteClassroomAsync_AlreadyGone_Succeeds()
        {
            _classroomClient.DeleteCourseException = TestGoogleExceptions.Create(HttpStatusCode.NotFound);

            await _classroomInteraction.DeleteClassroomAsync("1", CancellationToken);
        }

        [Fact]
        public async Task DeleteClassroomAsync_GoogleRefuses_ExplainsTheError()
        {
            _classroomClient.DeleteCourseException = TestGoogleExceptions.Create(HttpStatusCode.BadRequest, "@CourseNotModifiable The course is not modifiable");

            ClassConsoleException exception = await Assert.ThrowsAsync<ClassConsoleException>(() => _classroomInteraction.DeleteClassroomAsync("1", CancellationToken));

            Assert.Equal(Strings.GoogleError_CourseNotModifiable, exception.Message);
        }

        [Fact]
        public async Task AddMemberAsync_NewTeacher_IsAdded()
        {
            (ClassroomMemberModel member, bool wasAdded) = await _classroomInteraction.AddMemberAsync("1", "teacher@school.org", ClassroomRole.Teacher, CancellationToken);

            Assert.True(wasAdded);
            Assert.Equal("teacher@school.org", member.Email);
            Assert.Equal(ClassroomRole.Teacher, member.Role);
        }

        [Fact]
        public async Task AddMemberAsync_AlreadyATeacher_ReturnsThemAsNotAdded()
        {
            _classroomClient.Teachers.Add(TestClassroomClient.CreateTeacher("teacher@school.org"));
            _classroomClient.AddMemberException = TestGoogleExceptions.Create(HttpStatusCode.Conflict);

            (ClassroomMemberModel member, bool wasAdded) = await _classroomInteraction.AddMemberAsync("1", "teacher@school.org", ClassroomRole.Teacher, CancellationToken);

            Assert.False(wasAdded);
            Assert.Equal("id-teacher@school.org", member.UserId);
        }

        [Fact]
        public async Task AddMemberAsync_TeacherWhoIsAlreadyAStudent_SaysSo()
        {
            _classroomClient.Students.Add(TestClassroomClient.CreateStudent("person@school.org"));
            _classroomClient.AddMemberException = TestGoogleExceptions.Create(HttpStatusCode.Conflict);

            ClassConsoleException exception = await Assert.ThrowsAsync<ClassConsoleException>(() => _classroomInteraction.AddMemberAsync("1", "person@school.org", ClassroomRole.Teacher, CancellationToken));

            Assert.Equal(string.Format(Strings.MemberError_AlreadyStudent, "person@school.org"), exception.Message);
        }

        [Fact]
        public async Task AddMemberAsync_StudentWhoIsAlreadyATeacher_SaysSo()
        {
            _classroomClient.Teachers.Add(TestClassroomClient.CreateTeacher("person@school.org"));
            _classroomClient.AddMemberException = TestGoogleExceptions.Create(HttpStatusCode.Conflict);

            ClassConsoleException exception = await Assert.ThrowsAsync<ClassConsoleException>(() => _classroomInteraction.AddMemberAsync("1", "person@school.org", ClassroomRole.Student, CancellationToken));

            Assert.Equal(string.Format(Strings.MemberError_AlreadyTeacher, "person@school.org"), exception.Message);
        }

        [Fact]
        public async Task AddMemberAsync_UserNotFound_SaysSo()
        {
            _classroomClient.AddMemberException = TestGoogleExceptions.Create(HttpStatusCode.NotFound);

            ClassConsoleException exception = await Assert.ThrowsAsync<ClassConsoleException>(() => _classroomInteraction.AddMemberAsync("1", "nobody@school.org", ClassroomRole.Student, CancellationToken));

            Assert.Equal(string.Format(Strings.MemberError_UserNotFound, "nobody@school.org"), exception.Message);
        }

        [Fact]
        public async Task RemoveMemberAsync_Member_IsRemoved()
        {
            bool wasRemoved = await _classroomInteraction.RemoveMemberAsync("1", "id", ClassroomRole.Student, CancellationToken);

            Assert.True(wasRemoved);
        }

        [Fact]
        public async Task RemoveMemberAsync_NotInTheClassroom_CountsAsDone()
        {
            _classroomClient.RemoveMemberException = TestGoogleExceptions.Create(HttpStatusCode.NotFound);

            bool wasRemoved = await _classroomInteraction.RemoveMemberAsync("1", "id", ClassroomRole.Student, CancellationToken);

            Assert.False(wasRemoved);
        }

        [Fact]
        public async Task RemoveMemberAsync_OwnershipTransferNotFinished_SaysSo()
        {
            _classroomClient.RemoveMemberException = TestGoogleExceptions.Create(HttpStatusCode.BadRequest, "@CannotRemoveCourseOwnerTransferIncomplete");

            await Assert.ThrowsAsync<OwnershipTransferInProgressException>(() => _classroomInteraction.RemoveMemberAsync("1", "id", ClassroomRole.Teacher, CancellationToken));
        }

        [Fact]
        public async Task RemoveMemberAsync_TeacherRefused_SaysTheyAreTheOwner()
        {
            _classroomClient.RemoveMemberException = TestGoogleExceptions.Create(HttpStatusCode.BadRequest, "Precondition check failed.");

            ClassConsoleException exception = await Assert.ThrowsAsync<ClassConsoleException>(() => _classroomInteraction.RemoveMemberAsync("1", "id", ClassroomRole.Teacher, CancellationToken));

            Assert.Equal(Strings.MemberError_CannotRemoveOwner, exception.Message);
        }

        [Fact]
        public async Task SetOwnerAsync_NewOwner_IsRememberedWithoutALookup()
        {
            ClassroomMemberModel newOwner = new() { UserId = "new-owner", Email = "new@school.org", Role = ClassroomRole.Teacher };

            await _classroomInteraction.SetOwnerAsync("1", newOwner, CancellationToken);
            ClassroomModel classroom = new() { Id = "1", OwnerId = "new-owner" };
            await _classroomInteraction.LoadDetailsAsync(classroom, CancellationToken);

            Assert.Equal("ownerId", _classroomClient.PatchedUpdateMask);
            Assert.Equal("new@school.org", classroom.OwnerEmail);
            Assert.Equal(0, _directoryClient.LookupCount);
        }
    }
}
