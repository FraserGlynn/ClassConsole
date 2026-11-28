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
        /// </summary>
        Task<List<Course>> ListCoursesAsync(IEnumerable<CoursesResource.ListRequest.CourseStatesEnum> states, IProgress<int>? progress, CancellationToken cancellationToken);

        /// <summary>
        /// Only the fields named in updateMask are changed. Returns the course as it is after the change.
        /// </summary>
        Task<Course> PatchCourseAsync(string courseId, Course course, string updateMask, CancellationToken cancellationToken);

        Task DeleteCourseAsync(string courseId, CancellationToken cancellationToken);

        Task<int> CountTeachersAsync(string courseId, CancellationToken cancellationToken);

        Task<int> CountStudentsAsync(string courseId, CancellationToken cancellationToken);
    }
}
