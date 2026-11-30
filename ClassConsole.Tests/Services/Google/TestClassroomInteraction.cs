using ClassConsole.Models;
using ClassConsole.Services.Google;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ClassConsole.Tests.Services.Google
{
    /// <summary>
    /// Answers with whatever is set on it, and counts the tries at removing someone.
    /// </summary>
    public class TestClassroomInteraction : IClassroomInteraction
    {
        public List<ClassroomModel> Classrooms { get; } = new();

        // What Google sends back after an update or a change of owner
        public ClassroomModel UpdatedClassroom { get; set; } = new();

        public bool MemberWasAdded { get; set; } = true;
        public string AddedMemberUserId { get; set; } = "new-member";

        public bool MemberWasRemoved { get; set; } = true;

        // How many tries at removing someone are refused because an ownership transfer isn't finished
        public int TransferInProgressCount { get; set; }

        public int RemoveMemberAttempts { get; private set; }
        public int SetOwnerCount { get; private set; }

        public bool CanConnect => true;

        public event EventHandler? ConnectionChanged;

        public Task<List<ClassroomModel>> ListClassroomsAsync(ClassroomQuery query, IProgress<int>? progress, CancellationToken cancellationToken)
        {
            return Task.FromResult(Classrooms.ToList());
        }

        public Task LoadDetailsAsync(ClassroomModel classroom, CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }

        public Task<ClassroomModel> UpdateClassroomAsync(string classroomId, ClassroomChanges changes, CancellationToken cancellationToken)
        {
            return Task.FromResult(UpdatedClassroom);
        }

        public Task DeleteClassroomAsync(string classroomId, CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }

        public Task<List<ClassroomMemberModel>> ListMembersAsync(string classroomId, ClassroomRole role, CancellationToken cancellationToken)
        {
            return Task.FromResult(new List<ClassroomMemberModel>());
        }

        public Task<(ClassroomMemberModel Member, bool WasAdded)> AddMemberAsync(string classroomId, string email, ClassroomRole role, CancellationToken cancellationToken)
        {
            // Google doesn't always send the email back, so it's left out here
            ClassroomMemberModel member = new() { UserId = AddedMemberUserId, Role = role };
            return Task.FromResult((member, MemberWasAdded));
        }

        public Task<bool> RemoveMemberAsync(string classroomId, string userId, ClassroomRole role, CancellationToken cancellationToken)
        {
            RemoveMemberAttempts++;

            if (RemoveMemberAttempts <= TransferInProgressCount)
            {
                throw new OwnershipTransferInProgressException();
            }

            return Task.FromResult(MemberWasRemoved);
        }

        public Task<ClassroomModel> SetOwnerAsync(string classroomId, ClassroomMemberModel newOwner, CancellationToken cancellationToken)
        {
            SetOwnerCount++;
            return Task.FromResult(UpdatedClassroom);
        }

        public void RaiseConnectionChanged()
        {
            ConnectionChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
