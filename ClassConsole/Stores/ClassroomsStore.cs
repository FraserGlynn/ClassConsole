using ClassConsole.Models;
using ClassConsole.Services.Google;
using Serilog;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ClassConsole.Stores
{
    public class ClassroomsStore
    {
        private static readonly ILogger _logger = Log.ForContext<ClassroomsStore>();

        // The waits between tries when removing a previous owner before Google has finished the transfer
        private static readonly TimeSpan[] _defaultTransferRetryDelays =
        {
            TimeSpan.FromSeconds(5),
            TimeSpan.FromSeconds(10),
            TimeSpan.FromSeconds(15),
            TimeSpan.FromSeconds(30)
        };

        private readonly IClassroomInteraction _classroomInteraction;
        private readonly IReadOnlyList<TimeSpan> _transferRetryDelays;

        private List<ClassroomModel> _classrooms = new();
        private ClassroomQuery _query = new();

        public IReadOnlyList<ClassroomModel> Classrooms => _classrooms;

        public bool HasLoaded { get; private set; }

        /// <summary>
        /// Raised when the whole list is replaced.
        /// </summary>
        public event EventHandler? ClassroomsChanged;

        public event EventHandler<ClassroomEventArgs>? ClassroomUpdated;

        /// <summary>
        /// Raised when a classroom is deleted, or changed so it no longer fits what was loaded (e.g. archived when only active ones were loaded).
        /// </summary>
        public event EventHandler<ClassroomEventArgs>? ClassroomRemoved;

        public ClassroomsStore(IClassroomInteraction classroomInteraction) : this(classroomInteraction, _defaultTransferRetryDelays)
        {
        }

        // So tests don't have to wait a minute for the retries
        public ClassroomsStore(IClassroomInteraction classroomInteraction, IReadOnlyList<TimeSpan> transferRetryDelays)
        {
            _classroomInteraction = classroomInteraction;
            _transferRetryDelays = transferRetryDelays;
        }

        /// <summary>
        /// If loading fails or is cancelled, the classrooms already loaded are kept.
        /// </summary>
        public async Task LoadAsync(ClassroomQuery query, IProgress<int>? progress, CancellationToken cancellationToken)
        {
            List<ClassroomModel> classrooms = await _classroomInteraction.ListClassroomsAsync(query, progress, cancellationToken);

            // A late answer to a cancelled load mustn't replace a newer load's classrooms
            cancellationToken.ThrowIfCancellationRequested();

            _classrooms = classrooms;
            _query = query;
            HasLoaded = true;
            ClassroomsChanged?.Invoke(this, EventArgs.Empty);
        }

        public void Clear()
        {
            _classrooms = new List<ClassroomModel>();
            HasLoaded = false;
            ClassroomsChanged?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>
        /// The classroom is updated with what Google sends back, so there's no need to reload everything.
        /// </summary>
        public async Task UpdateClassroomAsync(ClassroomModel classroom, ClassroomChanges changes, CancellationToken cancellationToken)
        {
            ClassroomModel updated = await _classroomInteraction.UpdateClassroomAsync(classroom.Id, changes, cancellationToken);
            classroom.UpdateFrom(updated);

            if (_query.States.Contains(classroom.State) == false)
            {
                Remove(classroom);
                return;
            }

            ClassroomUpdated?.Invoke(this, new ClassroomEventArgs(classroom));
        }

        public async Task DeleteClassroomAsync(ClassroomModel classroom, CancellationToken cancellationToken)
        {
            await _classroomInteraction.DeleteClassroomAsync(classroom.Id, cancellationToken);
            Remove(classroom);
        }

        /// <summary>
        /// Someone already in the classroom counts as done. The teacher or student count is kept right, so there's no need to reload.
        /// </summary>
        public async Task<ClassroomMemberModel> AddMemberAsync(ClassroomModel classroom, string email, ClassroomRole role, CancellationToken cancellationToken)
        {
            (ClassroomMemberModel member, bool wasAdded) = await _classroomInteraction.AddMemberAsync(classroom.Id, email, role, cancellationToken);

            if (string.IsNullOrEmpty(member.Email))
            {
                member.Email = email;
            }

            if (wasAdded)
            {
                ChangeMemberCount(classroom, role, 1);
                ClassroomUpdated?.Invoke(this, new ClassroomEventArgs(classroom));
            }

            return member;
        }

        /// <summary>
        /// Someone who isn't in the classroom counts as done. If the list only shows classrooms this person is in,
        /// the classroom drops out of it. Removing a previous owner waits for Google to finish the transfer, for up to about a minute.
        /// </summary>
        public async Task RemoveMemberAsync(ClassroomModel classroom, ClassroomMemberModel member, CancellationToken cancellationToken)
        {
            bool wasRemoved = await RemoveWhenTransferFinishedAsync(classroom, member, cancellationToken);
            if (wasRemoved == false)
            {
                return;
            }

            ChangeMemberCount(classroom, member.Role, -1);

            string? filteredEmail = member.Role == ClassroomRole.Teacher ? _query.TeacherEmail : _query.StudentEmail;
            if (string.Equals(filteredEmail, member.Email, StringComparison.OrdinalIgnoreCase))
            {
                Remove(classroom);
                return;
            }

            ClassroomUpdated?.Invoke(this, new ClassroomEventArgs(classroom));
        }

        /// <summary>
        /// Adds the new owner as a teacher first if they aren't one, as Google needs. The old owner stays on as a teacher.
        /// Returns the new owner.
        /// </summary>
        public async Task<ClassroomMemberModel> TransferOwnershipAsync(ClassroomModel classroom, string newOwnerEmail, CancellationToken cancellationToken)
        {
            ClassroomMemberModel newOwner = await AddMemberAsync(classroom, newOwnerEmail, ClassroomRole.Teacher, cancellationToken);
            if (newOwner.UserId == classroom.OwnerId)
            {
                return newOwner;
            }

            ClassroomModel updated = await _classroomInteraction.SetOwnerAsync(classroom.Id, newOwner, cancellationToken);

            // We already know the new owner's email, so the counts loaded earlier are still right
            bool hadDetails = classroom.HasDetails;
            classroom.UpdateFrom(updated);
            classroom.OwnerEmail = newOwner.Email;
            classroom.HasDetails = hadDetails;

            ClassroomUpdated?.Invoke(this, new ClassroomEventArgs(classroom));
            return newOwner;
        }

        /// <summary>
        /// For when the full lists of teachers and students have just been loaded, so the owner and counts are known exactly.
        /// </summary>
        public void SetMembers(ClassroomModel classroom, IReadOnlyList<ClassroomMemberModel> teachers, int studentCount)
        {
            // The owner is always one of the teachers, so there's no need to look them up separately
            string? ownerEmail = classroom.OwnerEmail;
            ClassroomMemberModel? owner = teachers.FirstOrDefault(teacher => teacher.UserId == classroom.OwnerId);
            if (owner != null && string.IsNullOrEmpty(owner.Email) == false)
            {
                ownerEmail = owner.Email;
            }

            if (classroom.HasDetails && classroom.OwnerEmail == ownerEmail && classroom.TeacherCount == teachers.Count && classroom.StudentCount == studentCount)
            {
                return;
            }

            classroom.OwnerEmail = ownerEmail;
            classroom.TeacherCount = teachers.Count;
            classroom.StudentCount = studentCount;
            classroom.HasDetails = true;
            ClassroomUpdated?.Invoke(this, new ClassroomEventArgs(classroom));
        }

        // Google finishes an ownership transfer in the background, so removing the previous owner straight after
        // is refused for a while. This tries again a few times, about a minute in all, before giving up.
        private async Task<bool> RemoveWhenTransferFinishedAsync(ClassroomModel classroom, ClassroomMemberModel member, CancellationToken cancellationToken)
        {
            int attempt = 0;

            while (true)
            {
                try
                {
                    return await _classroomInteraction.RemoveMemberAsync(classroom.Id, member.UserId, member.Role, cancellationToken);
                }
                catch (OwnershipTransferInProgressException) when (attempt < _transferRetryDelays.Count)
                {
                    TimeSpan delay = _transferRetryDelays[attempt];
                    attempt++;

                    _logger.Information("Ownership transfer of classroom {ClassroomId} isn't finished, trying to remove {Email} again in {Seconds} seconds", classroom.Id, member.Email, delay.TotalSeconds);
                    await Task.Delay(delay, cancellationToken);
                }
            }
        }

        // Counts that haven't been loaded yet are left alone, they'll be right when they are
        private static void ChangeMemberCount(ClassroomModel classroom, ClassroomRole role, int change)
        {
            if (role == ClassroomRole.Teacher && classroom.TeacherCount != null)
            {
                classroom.TeacherCount = Math.Max(0, classroom.TeacherCount.Value + change);
            }

            if (role == ClassroomRole.Student && classroom.StudentCount != null)
            {
                classroom.StudentCount = Math.Max(0, classroom.StudentCount.Value + change);
            }
        }

        private void Remove(ClassroomModel classroom)
        {
            if (_classrooms.Remove(classroom))
            {
                ClassroomRemoved?.Invoke(this, new ClassroomEventArgs(classroom));
            }
        }
    }
}
