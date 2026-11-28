using ClassConsole.Models;
using ClassConsole.Services.Google;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace ClassConsole.Stores
{
    public class ClassroomsStore
    {
        private readonly IClassroomInteraction _classroomInteraction;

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

        public ClassroomsStore(IClassroomInteraction classroomInteraction)
        {
            _classroomInteraction = classroomInteraction;
        }

        /// <summary>
        /// If loading fails or is cancelled, the classrooms already loaded are kept.
        /// </summary>
        public async Task LoadAsync(ClassroomQuery query, IProgress<int>? progress, CancellationToken cancellationToken)
        {
            List<ClassroomModel> classrooms = await _classroomInteraction.ListClassroomsAsync(query, progress, cancellationToken);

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

        private void Remove(ClassroomModel classroom)
        {
            if (_classrooms.Remove(classroom))
            {
                ClassroomRemoved?.Invoke(this, new ClassroomEventArgs(classroom));
            }
        }
    }
}
