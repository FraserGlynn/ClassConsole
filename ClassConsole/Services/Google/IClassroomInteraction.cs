using ClassConsole.Models;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace ClassConsole.Services.Google
{
    /// <summary>
    /// Errors are thrown as a ClassConsoleException that can be shown to the user.
    /// </summary>
    public interface IClassroomInteraction
    {
        bool CanConnect { get; }

        event EventHandler? ConnectionChanged;

        Task<List<ClassroomModel>> ListClassroomsAsync(ClassroomQuery query, IProgress<int>? progress, CancellationToken cancellationToken);

        /// <summary>
        /// Fills in the owner's email and the teacher and student counts.
        /// </summary>
        Task LoadDetailsAsync(ClassroomModel classroom, CancellationToken cancellationToken);

        /// <summary>
        /// Returns the classroom as Google has it after the change.
        /// </summary>
        Task<ClassroomModel> UpdateClassroomAsync(string classroomId, ClassroomChanges changes, CancellationToken cancellationToken);

        /// <summary>
        /// Deleting a classroom that's already gone counts as done.
        /// </summary>
        Task DeleteClassroomAsync(string classroomId, CancellationToken cancellationToken);

        Task<List<ClassroomMemberModel>> ListMembersAsync(string classroomId, ClassroomRole role, CancellationToken cancellationToken);

        /// <summary>
        /// Someone already in the classroom with that role counts as done, and WasAdded is false.
        /// </summary>
        Task<(ClassroomMemberModel Member, bool WasAdded)> AddMemberAsync(string classroomId, string email, ClassroomRole role, CancellationToken cancellationToken);

        /// <summary>
        /// Someone who isn't in the classroom with that role counts as done, and false is returned.
        /// userId can be an email. Throws OwnershipTransferInProgressException if they're the previous owner
        /// and Google hasn't finished moving the classroom to its new owner yet.
        /// </summary>
        Task<bool> RemoveMemberAsync(string classroomId, string userId, ClassroomRole role, CancellationToken cancellationToken);

        /// <summary>
        /// The new owner must already be a teacher in the classroom. The old owner stays on as a teacher.
        /// Returns the classroom as Google has it after the change.
        /// </summary>
        Task<ClassroomModel> SetOwnerAsync(string classroomId, ClassroomMemberModel newOwner, CancellationToken cancellationToken);

        /// <summary>
        /// People in the organisation whose name or email starts with the text.
        /// </summary>
        Task<List<DirectoryUserModel>> SearchUsersAsync(string text, CancellationToken cancellationToken);
    }
}
