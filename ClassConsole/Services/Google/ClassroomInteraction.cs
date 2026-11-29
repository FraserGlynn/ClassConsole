using ClassConsole.Models;
using ClassConsole.Resources;
using Google;
using Google.Apis.Admin.Directory.directory_v1.Data;
using Google.Apis.Classroom.v1;
using Google.Apis.Classroom.v1.Data;
using Serilog;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using CourseStatesEnum = Google.Apis.Classroom.v1.CoursesResource.ListRequest.CourseStatesEnum;

namespace ClassConsole.Services.Google
{
    public class ClassroomInteraction : IClassroomInteraction
    {
        private static readonly ILogger _logger = Log.ForContext<ClassroomInteraction>();

        // Enough to find someone while typing without a long list
        private const int MaxSearchResults = 10;

        private readonly GoogleServiceProvider _googleServiceProvider;
        private readonly IClassroomClient _classroomClient;
        private readonly IDirectoryClient _directoryClient;

        // Lots of classrooms share an owner, so this saves a lot of calls
        private readonly ConcurrentDictionary<string, string?> _ownerEmails = new();

        public event EventHandler? ConnectionChanged;

        public bool CanConnect => _googleServiceProvider.HasCredentials;

        public ClassroomInteraction(GoogleServiceProvider googleServiceProvider, IClassroomClient classroomClient, IDirectoryClient directoryClient)
        {
            _googleServiceProvider = googleServiceProvider;
            _classroomClient = classroomClient;
            _directoryClient = directoryClient;

            _googleServiceProvider.ConnectionChanged += GoogleServiceProvider_ConnectionChanged;
        }

        public async Task<List<ClassroomModel>> ListClassroomsAsync(ClassroomQuery query, IProgress<int>? progress, CancellationToken cancellationToken)
        {
            List<CourseStatesEnum> courseStates = query.States
                .Where(state => state != ClassroomState.Unknown)
                .Select(ToCourseState)
                .ToList();

            try
            {
                List<Course> courses = await _classroomClient.ListCoursesAsync(courseStates, query.TeacherEmail, query.StudentEmail, progress, cancellationToken);
                return courses.Select(ToClassroomModel).ToList();
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                throw GoogleErrors.ToClassConsoleException(ex, _googleServiceProvider.AdminEmail, GoogleScopes.Classroom);
            }
        }

        public async Task LoadDetailsAsync(ClassroomModel classroom, CancellationToken cancellationToken)
        {
            try
            {
                Task<string?> ownerEmailTask = GetOwnerEmailAsync(classroom.OwnerId, cancellationToken);
                Task<int> teacherCountTask = _classroomClient.CountTeachersAsync(classroom.Id, cancellationToken);
                Task<int> studentCountTask = _classroomClient.CountStudentsAsync(classroom.Id, cancellationToken);

                await Task.WhenAll(ownerEmailTask, teacherCountTask, studentCountTask);

                classroom.OwnerEmail = ownerEmailTask.Result;
                classroom.TeacherCount = teacherCountTask.Result;
                classroom.StudentCount = studentCountTask.Result;
                classroom.HasDetails = true;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                throw GoogleErrors.ToClassConsoleException(ex, _googleServiceProvider.AdminEmail, GoogleScopes.Classroom);
            }
        }

        public async Task<ClassroomModel> UpdateClassroomAsync(string classroomId, ClassroomChanges changes, CancellationToken cancellationToken)
        {
            Course course = new();
            List<string> fields = new();

            if (changes.Name != null)
            {
                course.Name = changes.Name;
                fields.Add("name");
            }

            if (changes.Section != null)
            {
                course.Section = changes.Section;
                fields.Add("section");
            }

            if (changes.Room != null)
            {
                course.Room = changes.Room;
                fields.Add("room");
            }

            if (changes.Heading != null)
            {
                course.DescriptionHeading = changes.Heading;
                fields.Add("descriptionHeading");
            }

            if (changes.Description != null)
            {
                course.Description = changes.Description;
                fields.Add("description");
            }

            if (changes.State != null)
            {
                course.CourseState = ToCourseState(changes.State.Value).ToString();
                fields.Add("courseState");
            }

            try
            {
                Course updatedCourse = await _classroomClient.PatchCourseAsync(classroomId, course, string.Join(",", fields), cancellationToken);
                return ToClassroomModel(updatedCourse);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                throw GoogleErrors.ToClassConsoleException(ex, _googleServiceProvider.AdminEmail, GoogleScopes.Classroom);
            }
        }

        public async Task DeleteClassroomAsync(string classroomId, CancellationToken cancellationToken)
        {
            try
            {
                await _classroomClient.DeleteCourseAsync(classroomId, cancellationToken);
            }
            catch (GoogleApiException ex) when (ex.HttpStatusCode == HttpStatusCode.NotFound)
            {
                // Already gone, which is what we wanted. This can happen if a retry follows a delete that worked.
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                throw GoogleErrors.ToClassConsoleException(ex, _googleServiceProvider.AdminEmail, GoogleScopes.Classroom);
            }
        }

        public async Task<List<ClassroomMemberModel>> ListMembersAsync(string classroomId, ClassroomRole role, CancellationToken cancellationToken)
        {
            try
            {
                if (role == ClassroomRole.Teacher)
                {
                    List<Teacher> teachers = await _classroomClient.ListTeachersAsync(classroomId, cancellationToken);
                    return teachers.Select(ToClassroomMember).ToList();
                }

                List<Student> students = await _classroomClient.ListStudentsAsync(classroomId, cancellationToken);
                return students.Select(ToClassroomMember).ToList();
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                throw GoogleErrors.ToClassConsoleException(ex, _googleServiceProvider.AdminEmail, GoogleScopes.Classroom);
            }
        }

        public async Task<(ClassroomMemberModel Member, bool WasAdded)> AddMemberAsync(string classroomId, string email, ClassroomRole role, CancellationToken cancellationToken)
        {
            try
            {
                if (role == ClassroomRole.Teacher)
                {
                    Teacher teacher = await _classroomClient.AddTeacherAsync(classroomId, email, cancellationToken);
                    return (ToClassroomMember(teacher), true);
                }

                Student student = await _classroomClient.AddStudentAsync(classroomId, email, cancellationToken);
                return (ToClassroomMember(student), true);
            }
            catch (GoogleApiException ex) when (ex.HttpStatusCode == HttpStatusCode.Conflict)
            {
                // Google says this whether they're already a teacher or a student, so check which
                ClassroomMemberModel existingMember = await GetExistingMemberAsync(classroomId, email, role, cancellationToken);
                return (existingMember, false);
            }
            catch (GoogleApiException ex) when (ex.HttpStatusCode == HttpStatusCode.NotFound)
            {
                throw new ClassConsoleException(string.Format(Strings.MemberError_UserNotFound, email), ex);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                throw GoogleErrors.ToClassConsoleException(ex, _googleServiceProvider.AdminEmail, GoogleScopes.Classroom);
            }
        }

        public async Task<bool> RemoveMemberAsync(string classroomId, string userId, ClassroomRole role, CancellationToken cancellationToken)
        {
            try
            {
                if (role == ClassroomRole.Teacher)
                {
                    await _classroomClient.RemoveTeacherAsync(classroomId, userId, cancellationToken);
                }
                else
                {
                    await _classroomClient.RemoveStudentAsync(classroomId, userId, cancellationToken);
                }

                return true;
            }
            catch (GoogleApiException ex) when (ex.HttpStatusCode == HttpStatusCode.NotFound)
            {
                // They weren't in it, which is what we wanted
                return false;
            }
            catch (GoogleApiException ex) when (ex.HttpStatusCode == HttpStatusCode.BadRequest && role == ClassroomRole.Teacher)
            {
                // Google says this while it's still moving the class to its new owner
                string message = ex.Error?.Message ?? string.Empty;
                if (message.Contains("CannotRemoveCourseOwnerTransferIncomplete", StringComparison.Ordinal))
                {
                    throw new OwnershipTransferInProgressException(ex);
                }

                // Otherwise Google's only documented reason for refusing to remove a teacher is that they own the classroom
                throw new ClassConsoleException(Strings.MemberError_CannotRemoveOwner, ex);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                throw GoogleErrors.ToClassConsoleException(ex, _googleServiceProvider.AdminEmail, GoogleScopes.Classroom);
            }
        }

        public async Task<ClassroomModel> SetOwnerAsync(string classroomId, ClassroomMemberModel newOwner, CancellationToken cancellationToken)
        {
            Course course = new() { OwnerId = newOwner.UserId };

            try
            {
                Course updatedCourse = await _classroomClient.PatchCourseAsync(classroomId, course, "ownerId", cancellationToken);
                _ownerEmails[newOwner.UserId] = newOwner.Email;
                return ToClassroomModel(updatedCourse);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                throw GoogleErrors.ToClassConsoleException(ex, _googleServiceProvider.AdminEmail, GoogleScopes.Classroom);
            }
        }

        public async Task<List<DirectoryUserModel>> SearchUsersAsync(string text, CancellationToken cancellationToken)
        {
            try
            {
                List<User> users = await _directoryClient.SearchUsersAsync(text, MaxSearchResults, cancellationToken);
                return users.Select(ToDirectoryUser).ToList();
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                throw GoogleErrors.ToClassConsoleException(ex, _googleServiceProvider.AdminEmail, GoogleScopes.Directory);
            }
        }

        private async Task<ClassroomMemberModel> GetExistingMemberAsync(string classroomId, string email, ClassroomRole role, CancellationToken cancellationToken)
        {
            try
            {
                if (role == ClassroomRole.Teacher)
                {
                    Teacher teacher = await _classroomClient.GetTeacherAsync(classroomId, email, cancellationToken);
                    return ToClassroomMember(teacher);
                }

                Student student = await _classroomClient.GetStudentAsync(classroomId, email, cancellationToken);
                return ToClassroomMember(student);
            }
            catch (GoogleApiException ex) when (ex.HttpStatusCode == HttpStatusCode.NotFound)
            {
                string message = role == ClassroomRole.Teacher ? Strings.MemberError_AlreadyStudent : Strings.MemberError_AlreadyTeacher;
                throw new ClassConsoleException(string.Format(message, email), ex);
            }
        }

        private async Task<string?> GetOwnerEmailAsync(string ownerId, CancellationToken cancellationToken)
        {
            if (_ownerEmails.TryGetValue(ownerId, out string? ownerEmail))
            {
                return ownerEmail;
            }

            try
            {
                ownerEmail = await _directoryClient.GetUserEmailAsync(ownerId, cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // The teacher and student counts still work without the owner, e.g. if the Directory scope hasn't been granted.
                // It's remembered as unknown so we don't keep asking for every classroom they own.
                _logger.Warning(ex, "Couldn't look up owner {OwnerId}", ownerId);
                ownerEmail = null;
            }

            _ownerEmails[ownerId] = ownerEmail;
            return ownerEmail;
        }

        private void GoogleServiceProvider_ConnectionChanged(object? sender, EventArgs e)
        {
            _ownerEmails.Clear();
            ConnectionChanged?.Invoke(this, EventArgs.Empty);
        }

        private static ClassroomModel ToClassroomModel(Course course)
        {
            return new ClassroomModel
            {
                Id = course.Id ?? string.Empty,
                Name = course.Name ?? string.Empty,
                Section = course.Section ?? string.Empty,
                Room = course.Room ?? string.Empty,
                Heading = course.DescriptionHeading ?? string.Empty,
                Description = course.Description ?? string.Empty,
                State = ToClassroomState(course.CourseState),
                OwnerId = course.OwnerId ?? string.Empty,
                CreatedOn = course.CreationTimeDateTimeOffset,
                UpdatedOn = course.UpdateTimeDateTimeOffset
            };
        }

        private static ClassroomMemberModel ToClassroomMember(Teacher teacher)
        {
            return new ClassroomMemberModel
            {
                UserId = teacher.UserId ?? string.Empty,
                Email = teacher.Profile?.EmailAddress ?? string.Empty,
                Name = teacher.Profile?.Name?.FullName ?? string.Empty,
                Role = ClassroomRole.Teacher
            };
        }

        private static ClassroomMemberModel ToClassroomMember(Student student)
        {
            return new ClassroomMemberModel
            {
                UserId = student.UserId ?? string.Empty,
                Email = student.Profile?.EmailAddress ?? string.Empty,
                Name = student.Profile?.Name?.FullName ?? string.Empty,
                Role = ClassroomRole.Student
            };
        }

        private static DirectoryUserModel ToDirectoryUser(User user)
        {
            return new DirectoryUserModel
            {
                Id = user.Id ?? string.Empty,
                Email = user.PrimaryEmail ?? string.Empty,
                Name = user.Name?.FullName ?? string.Empty
            };
        }

        private static ClassroomState ToClassroomState(string? courseState)
        {
            // Google sends states in capitals, e.g. "ACTIVE"
            if (Enum.TryParse(courseState, ignoreCase: true, out ClassroomState state))
            {
                return state;
            }

            return ClassroomState.Unknown;
        }

        private static CourseStatesEnum ToCourseState(ClassroomState state)
        {
            switch (state)
            {
                case ClassroomState.Active:
                    return CourseStatesEnum.ACTIVE;
                case ClassroomState.Archived:
                    return CourseStatesEnum.ARCHIVED;
                case ClassroomState.Provisioned:
                    return CourseStatesEnum.PROVISIONED;
                case ClassroomState.Declined:
                    return CourseStatesEnum.DECLINED;
                case ClassroomState.Suspended:
                    return CourseStatesEnum.SUSPENDED;
                default:
                    throw new ArgumentOutOfRangeException(nameof(state), state, "There's no Google course state for this");
            }
        }
    }
}
