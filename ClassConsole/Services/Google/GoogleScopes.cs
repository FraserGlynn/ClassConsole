using Google.Apis.Admin.Directory.directory_v1;
using Google.Apis.Classroom.v1;

namespace ClassConsole.Services.Google
{
    /// <summary>
    /// These need granting in the Admin console (see the README). They cover later phases too, so it's only set up once.
    /// Each API signs in with only its own scopes, so if one hasn't been granted the other still works.
    /// </summary>
    public static class GoogleScopes
    {
        public static readonly string[] Classroom =
        {
            ClassroomService.Scope.ClassroomCourses,
            ClassroomService.Scope.ClassroomRosters,
            ClassroomService.Scope.ClassroomProfileEmails
        };

        public static readonly string[] Directory =
        {
            DirectoryService.Scope.AdminDirectoryUserReadonly
        };
    }
}
