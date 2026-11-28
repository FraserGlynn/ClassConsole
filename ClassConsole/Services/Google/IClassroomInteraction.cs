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
    }
}
