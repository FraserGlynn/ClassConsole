using ClassConsole.Models;
using Google.Apis.Classroom.v1;
using Google.Apis.Classroom.v1.Data;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CourseStatesEnum = Google.Apis.Classroom.v1.CoursesResource.ListRequest.CourseStatesEnum;

namespace ClassConsole.Services.Google
{
    public class ClassroomInteraction : IClassroomInteraction
    {
        private readonly GoogleServiceProvider _googleServiceProvider;
        private readonly ClassroomClient _classroomClient;
        private readonly DirectoryClient _directoryClient;

        // Lots of classrooms share an owner, so this saves a lot of calls
        private readonly ConcurrentDictionary<string, string?> _ownerEmails = new();

        public event EventHandler? ConnectionChanged;

        public bool CanConnect => _googleServiceProvider.HasCredentials;

        public ClassroomInteraction(GoogleServiceProvider googleServiceProvider, ClassroomClient classroomClient, DirectoryClient directoryClient)
        {
            _googleServiceProvider = googleServiceProvider;
            _classroomClient = classroomClient;
            _directoryClient = directoryClient;

            _googleServiceProvider.ConnectionChanged += GoogleServiceProvider_ConnectionChanged;
        }

        public async Task<List<ClassroomModel>> ListClassroomsAsync(IReadOnlyList<ClassroomState> states, IProgress<int>? progress, CancellationToken cancellationToken)
        {
            List<CourseStatesEnum> courseStates = states
                .Where(state => state != ClassroomState.Unknown)
                .Select(ToCourseState)
                .ToList();

            try
            {
                List<Course> courses = await _classroomClient.ListCoursesAsync(courseStates, progress, cancellationToken);
                return courses.Select(ToClassroomModel).ToList();
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                throw GoogleErrors.ToClassConsoleException(ex, _googleServiceProvider.AdminEmail);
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
                throw GoogleErrors.ToClassConsoleException(ex, _googleServiceProvider.AdminEmail);
            }
        }

        private async Task<string?> GetOwnerEmailAsync(string ownerId, CancellationToken cancellationToken)
        {
            if (_ownerEmails.TryGetValue(ownerId, out string? ownerEmail))
            {
                return ownerEmail;
            }

            ownerEmail = await _directoryClient.GetUserEmailAsync(ownerId, cancellationToken);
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
