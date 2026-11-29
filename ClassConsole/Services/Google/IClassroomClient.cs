using Google.Apis.Classroom.v1;
using Google.Apis.Classroom.v1.Data;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace ClassConsole.Services.Google
{
    /// <summary>
    /// Calls to the Google Classroom API. Errors come back as Google's own exceptions.
    /// </summary>
    public interface IClassroomClient
    {
        /// <summary>
        /// Every course in the given states, going through all the pages. Progress is the number loaded so far.
        /// teacherId and studentId (an email works) only return courses that person is in, null means anyone.
        /// </summary>
        Task<List<Course>> ListCoursesAsync(IEnumerable<CoursesResource.ListRequest.CourseStatesEnum> states, string? teacherId, string? studentId, IProgress<int>? progress, CancellationToken cancellationToken);

        /// <summary>
        /// Only the fields named in updateMask are changed. Returns the course as it is after the change.
        /// </summary>
        Task<Course> PatchCourseAsync(string courseId, Course course, string updateMask, CancellationToken cancellationToken);

        Task DeleteCourseAsync(string courseId, CancellationToken cancellationToken);

        Task<int> CountTeachersAsync(string courseId, CancellationToken cancellationToken);

        Task<int> CountStudentsAsync(string courseId, CancellationToken cancellationToken);

        Task<List<Teacher>> ListTeachersAsync(string courseId, CancellationToken cancellationToken);

        Task<List<Student>> ListStudentsAsync(string courseId, CancellationToken cancellationToken);

        Task<Teacher> GetTeacherAsync(string courseId, string userId, CancellationToken cancellationToken);

        Task<Student> GetStudentAsync(string courseId, string userId, CancellationToken cancellationToken);

        /// <summary>
        /// userId can be an email. Admins add people in their own domain straight away, without an invitation.
        /// </summary>
        Task<Teacher> AddTeacherAsync(string courseId, string userId, CancellationToken cancellationToken);

        /// <summary>
        /// userId can be an email. Admins add people in their own domain straight away, without an invitation.
        /// </summary>
        Task<Student> AddStudentAsync(string courseId, string userId, CancellationToken cancellationToken);

        Task RemoveTeacherAsync(string courseId, string userId, CancellationToken cancellationToken);

        Task RemoveStudentAsync(string courseId, string userId, CancellationToken cancellationToken);
    }
}
