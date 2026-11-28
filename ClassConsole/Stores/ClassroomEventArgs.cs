using ClassConsole.Models;
using System;

namespace ClassConsole.Stores
{
    public class ClassroomEventArgs : EventArgs
    {
        public ClassroomModel Classroom { get; }

        public ClassroomEventArgs(ClassroomModel classroom)
        {
            Classroom = classroom;
        }
    }
}
