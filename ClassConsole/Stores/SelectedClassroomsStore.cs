using System;
using System.Collections.Generic;

namespace ClassConsole.Stores
{
    /// <summary>
    /// Selected classrooms by ID, so the selection survives paging, filtering and reloading.
    /// </summary>
    public class SelectedClassroomsStore
    {
        private readonly HashSet<string> _selectedIds = new();

        public int Count => _selectedIds.Count;

        public event EventHandler? SelectionChanged;

        public bool IsSelected(string classroomId) => _selectedIds.Contains(classroomId);

        public void Select(IEnumerable<string> classroomIds)
        {
            bool hasChanged = false;
            foreach (string classroomId in classroomIds)
            {
                if (_selectedIds.Add(classroomId))
                {
                    hasChanged = true;
                }
            }

            if (hasChanged)
            {
                SelectionChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        public void Deselect(IEnumerable<string> classroomIds)
        {
            bool hasChanged = false;
            foreach (string classroomId in classroomIds)
            {
                if (_selectedIds.Remove(classroomId))
                {
                    hasChanged = true;
                }
            }

            if (hasChanged)
            {
                SelectionChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        public void Clear()
        {
            if (_selectedIds.Count == 0)
            {
                return;
            }

            _selectedIds.Clear();
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
