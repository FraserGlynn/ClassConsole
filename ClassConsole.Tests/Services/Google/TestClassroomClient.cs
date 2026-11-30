using ClassConsole.Services.Google;
using Google.Apis.Classroom.v1;
using Google.Apis.Classroom.v1.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using CourseStatesEnum = Google.Apis.Classroom.v1.CoursesResource.ListRequest.CourseStatesEnum;

namespace ClassConsole.Tests.Services.Google
{
    /// <summary>
    /// Answers from the courses, teachers and students set on it, and remembers what it was asked.
    /// Set one of the exceptions to make that call fail.
    /// </summary>
    public class TestClassroomClient : IClassroomClient
    {
        public List<Course> Courses { get; } = new();
        public List<Teacher> Teachers { get; } = new();
        public List<Student> Students { get; } = new();

        public Exception? ListCoursesException { get; set; }
        public Exception? PatchCourseException { get; set; }
        public Exception? DeleteCourseException { get; set; }
        public Exception? AddMemberException { get; set; }
        public Exception? RemoveMemberException { get; set; }

        public List<CourseStatesEnum> ListedStates { get; private set; } = new();
        public string? ListedTeacherId { get; private set; }
        public string? ListedStudentId { get; private set; }

        public Course? PatchedCourse { get; private set; }
        public string? PatchedUpdateMask { get; private set; }

        public Task<List<Course>> ListCoursesAsync(IEnumerable<CourseStatesEnum> states, string? teacherId, string? studentId, IProgress<int>? progress, CancellationToken cancellationToken)
        {
            ListedStates = states.ToList();
            ListedTeacherId = teacherId;
            ListedStudentId = studentId;

            ThrowIfSet(ListCoursesException);
            return Task.FromResult(Courses.ToList());
        }

        public Task<Course> PatchCourseAsync(string courseId, Course course, string updateMask, CancellationToken cancellationToken)
        {
            PatchedCourse = course;
            PatchedUpdateMask = updateMask;

            ThrowIfSet(PatchCourseException);
            return Task.FromResult(new Course { Id = courseId, Name = course.Name, OwnerId = course.OwnerId, CourseState = course.CourseState });
        }

        public Task DeleteCourseAsync(string courseId, CancellationToken cancellationToken)
        {
            ThrowIfSet(DeleteCourseException);
            return Task.CompletedTask;
        }

        public Task<int> CountTeachersAsync(string courseId, CancellationToken cancellationToken)
        {
            return Task.FromResult(Teachers.Count);
        }

        public Task<int> CountStudentsAsync(string courseId, CancellationToken cancellationToken)
        {
            return Task.FromResult(Students.Count);
        }

        public Task<List<Teacher>> ListTeachersAsync(string courseId, CancellationToken cancellationToken)
        {
            return Task.FromResult(Teachers.ToList());
        }

        public Task<List<Student>> ListStudentsAsync(string courseId, CancellationToken cancellationToken)
        {
            return Task.FromResult(Students.ToList());
        }

        public Task<Teacher> GetTeacherAsync(string courseId, string userId, CancellationToken cancellationToken)
        {
            Teacher? teacher = Teachers.FirstOrDefault(existing => existing.Profile?.EmailAddress == userId);
            if (teacher == null)
            {
                throw TestGoogleExceptions.Create(HttpStatusCode.NotFound);
            }

            return Task.FromResult(teacher);
        }

        public Task<Student> GetStudentAsync(string courseId, string userId, CancellationToken cancellationToken)
        {
            Student? student = Students.FirstOrDefault(existing => existing.Profile?.EmailAddress == userId);
            if (student == null)
            {
                throw TestGoogleExceptions.Create(HttpStatusCode.NotFound);
            }

            return Task.FromResult(student);
        }

        public Task<Teacher> AddTeacherAsync(string courseId, string userId, CancellationToken cancellationToken)
        {
            ThrowIfSet(AddMemberException);

            Teacher teacher = CreateTeacher(userId);
            Teachers.Add(teacher);
            return Task.FromResult(teacher);
        }

        public Task<Student> AddStudentAsync(string courseId, string userId, CancellationToken cancellationToken)
        {
            ThrowIfSet(AddMemberException);

            Student student = CreateStudent(userId);
            Students.Add(student);
            return Task.FromResult(student);
        }

        public Task RemoveTeacherAsync(string courseId, string userId, CancellationToken cancellationToken)
        {
            ThrowIfSet(RemoveMemberException);
            return Task.CompletedTask;
        }

        public Task RemoveStudentAsync(string courseId, string userId, CancellationToken cancellationToken)
        {
            ThrowIfSet(RemoveMemberException);
            return Task.CompletedTask;
        }

        public static Teacher CreateTeacher(string email)
        {
            return new Teacher { UserId = "id-" + email, Profile = new UserProfile { EmailAddress = email, Name = new Name { FullName = email } } };
        }

        public static Student CreateStudent(string email)
        {
            return new Student { UserId = "id-" + email, Profile = new UserProfile { EmailAddress = email, Name = new Name { FullName = email } } };
        }

        private static void ThrowIfSet(Exception? exception)
        {
            if (exception != null)
            {
                throw exception;
            }
        }
    }
}
