using Google.Apis.Admin.Directory.directory_v1;
using Google.Apis.Classroom.v1;

namespace ClassConsole.Services.Google
{
    /// <summary>
    /// These need granting in the Admin console (see the README). They cover later phases too, so it's only set up once.
    /// </summary>
    public static class GoogleScopes
    {
        public static readonly string[] All =
        {
            ClassroomService.Scope.ClassroomCourses,
            ClassroomService.Scope.ClassroomRosters,
            ClassroomService.Scope.ClassroomProfileEmails,
            DirectoryService.Scope.AdminDirectoryUserReadonly
        };
    }
}
