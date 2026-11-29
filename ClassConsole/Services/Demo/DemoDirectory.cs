#if DEBUG
using ClassConsole.Models;
using System.Collections.Generic;

namespace ClassConsole.Services.Demo
{
    /// <summary>
    /// The made-up people shared by the demo classrooms and the demo directory.
    /// </summary>
    public static class DemoDirectory
    {
        public const string Domain = "@example.school";

        private static readonly string[] _firstNames = { "Amelia", "Ben", "Chloe", "Daniel", "Ella", "Finn", "Grace", "Harry", "Isla", "Jack", "Kai", "Lily", "Mia", "Noah", "Olivia", "Priya", "Ruby", "Sam", "Theo", "Zara" };
        private static readonly string[] _lastNames = { "Ahmed", "Baker", "Clarke", "Davies", "Hughes", "Jones", "Murphy", "Nowak", "Okafor", "Shaw", "Taylor", "Wright" };

        /// <summary>
        /// The people who own and teach the demo classrooms. Everyone else is a student.
        /// </summary>
        public static IReadOnlyList<string> TeacherIds { get; } = new List<string> { "j.smith", "a.lee", "r.patel", "s.jones", "m.brown", "k.wilson", "t.evans", "h.khan" };

        public static IReadOnlyList<DirectoryUserModel> Users { get; } = CreateUsers();

        private static List<DirectoryUserModel> CreateUsers()
        {
            List<DirectoryUserModel> users = new();

            foreach (string teacher in TeacherIds)
            {
                // e.g. "j.smith" becomes "J Smith"
                string[] parts = teacher.Split('.');
                string name = char.ToUpper(parts[0][0]) + " " + char.ToUpper(parts[1][0]) + parts[1].Substring(1);
                users.Add(new DirectoryUserModel { Id = teacher, Email = teacher + Domain, Name = name });
            }

            foreach (string lastName in _lastNames)
            {
                foreach (string firstName in _firstNames)
                {
                    string id = firstName.ToLower() + "." + lastName.ToLower();
                    users.Add(new DirectoryUserModel { Id = id, Email = id + Domain, Name = firstName + " " + lastName });
                }
            }

            // Google lists people in email order
            users.Sort((first, second) => string.CompareOrdinal(first.Email, second.Email));
            return users;
        }
    }
}
#endif
