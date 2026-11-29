using ClassConsole.Models;
using System;
using System.Collections.Generic;

namespace ClassConsole.ViewModels.People
{
    public class PeopleLoadedEventArgs : EventArgs
    {
        public IReadOnlyList<DirectoryUserModel> People { get; }

        public PeopleLoadedEventArgs(IReadOnlyList<DirectoryUserModel> people)
        {
            People = people;
        }
    }
}
