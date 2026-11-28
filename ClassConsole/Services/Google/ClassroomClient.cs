using Google.Apis.Classroom.v1;
using Google.Apis.Classroom.v1.Data;
using Google.Apis.Util;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace ClassConsole.Services.Google
{
    public class ClassroomClient : IClassroomClient
    {
        // Only asking for the fields we use so the responses are smaller
        private const string CourseFields = "id,name,section,room,descriptionHeading,description,courseState,ownerId,creationTime,updateTime";
        private const string CourseListFields = "courses(" + CourseFields + "),nextPageToken";
        private const string TeacherFields = "teachers(userId),nextPageToken";
        private const string StudentFields = "students(userId),nextPageToken";

        // Google returns 30 people per page unless asked for more
        private const int MembersPageSize = 100;

        private readonly GoogleServiceProvider _googleServiceProvider;

        public ClassroomClient(GoogleServiceProvider googleServiceProvider)
        {
            _googleServiceProvider = googleServiceProvider;
        }

        public async Task<List<Course>> ListCoursesAsync(IEnumerable<CoursesResource.ListRequest.CourseStatesEnum> states, IProgress<int>? progress, CancellationToken cancellationToken)
        {
            List<Course> courses = new();

            CoursesResource.ListRequest request = _googleServiceProvider.GetClassroomService().Courses.List();
            request.CourseStatesList = new Repeatable<CoursesResource.ListRequest.CourseStatesEnum>(states);
            request.Fields = CourseListFields;

            do
            {
                ListCoursesResponse response = await request.ExecuteAsync(cancellationToken);
                if (response.Courses != null)
                {
                    courses.AddRange(response.Courses);
                }

                progress?.Report(courses.Count);
                request.PageToken = response.NextPageToken;
            } while (string.IsNullOrEmpty(request.PageToken) == false);

            return courses;
        }

        public async Task<Course> PatchCourseAsync(string courseId, Course course, string updateMask, CancellationToken cancellationToken)
        {
            CoursesResource.PatchRequest request = _googleServiceProvider.GetClassroomService().Courses.Patch(course, courseId);
            request.UpdateMask = updateMask;
            request.Fields = CourseFields;

            return await request.ExecuteAsync(cancellationToken);
        }

        public async Task DeleteCourseAsync(string courseId, CancellationToken cancellationToken)
        {
            CoursesResource.DeleteRequest request = _googleServiceProvider.GetClassroomService().Courses.Delete(courseId);
            await request.ExecuteAsync(cancellationToken);
        }

        public async Task<int> CountTeachersAsync(string courseId, CancellationToken cancellationToken)
        {
            int count = 0;

            CoursesResource.TeachersResource.ListRequest request = _googleServiceProvider.GetClassroomService().Courses.Teachers.List(courseId);
            request.PageSize = MembersPageSize;
            request.Fields = TeacherFields;

            do
            {
                ListTeachersResponse response = await request.ExecuteAsync(cancellationToken);
                count += response.Teachers?.Count ?? 0;
                request.PageToken = response.NextPageToken;
            } while (string.IsNullOrEmpty(request.PageToken) == false);

            return count;
        }

        public async Task<int> CountStudentsAsync(string courseId, CancellationToken cancellationToken)
        {
            int count = 0;

            CoursesResource.StudentsResource.ListRequest request = _googleServiceProvider.GetClassroomService().Courses.Students.List(courseId);
            request.PageSize = MembersPageSize;
            request.Fields = StudentFields;

            do
            {
                ListStudentsResponse response = await request.ExecuteAsync(cancellationToken);
                count += response.Students?.Count ?? 0;
                request.PageToken = response.NextPageToken;
            } while (string.IsNullOrEmpty(request.PageToken) == false);

            return count;
        }
    }
}
