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

        public IReadOnlyList<ClassroomModel> Classrooms => _classrooms;

        public bool HasLoaded { get; private set; }

        public event EventHandler? ClassroomsChanged;

        public ClassroomsStore(IClassroomInteraction classroomInteraction)
        {
            _classroomInteraction = classroomInteraction;
        }

        /// <summary>
        /// If loading fails or is cancelled, the classrooms already loaded are kept.
        /// </summary>
        public async Task LoadAsync(IReadOnlyList<ClassroomState> states, IProgress<int>? progress, CancellationToken cancellationToken)
        {
            List<ClassroomModel> classrooms = await _classroomInteraction.ListClassroomsAsync(states, progress, cancellationToken);

            _classrooms = classrooms;
            HasLoaded = true;
            ClassroomsChanged?.Invoke(this, EventArgs.Empty);
        }

        public void Clear()
        {
            _classrooms = new List<ClassroomModel>();
            HasLoaded = false;
            ClassroomsChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
