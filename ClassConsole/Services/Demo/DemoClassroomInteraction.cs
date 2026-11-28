#if DEBUG
using ClassConsole.Models;
using ClassConsole.Services.Google;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ClassConsole.Services.Demo
{
    /// <summary>
    /// Made-up classrooms for testing without Google. Debug builds only, start the app with --demo.
    /// </summary>
    public class DemoClassroomInteraction : IClassroomInteraction
    {
        private const int ClassroomCount = 1234;

        private static readonly string[] _subjects = { "Maths", "English", "Science", "History", "Geography", "Art", "Music", "Computing", "French", "PE" };
        private static readonly string[] _teachers = { "j.smith", "a.lee", "r.patel", "s.jones", "m.brown", "k.wilson", "t.evans", "h.khan" };

        public bool CanConnect => true;

        // The demo data never changes, so this is never raised
        public event EventHandler? ConnectionChanged
        {
            add { }
            remove { }
        }

        public async Task<List<ClassroomModel>> ListClassroomsAsync(ClassroomQuery query, IProgress<int>? progress, CancellationToken cancellationToken)
        {
            List<ClassroomModel> classrooms = new();
            Random random = new(42);

            for (int index = 0; index < ClassroomCount; index++)
            {
                string subject = _subjects[random.Next(_subjects.Length)];
                int year = random.Next(7, 14);
                ClassroomState state = PickState(random.Next(20));

                classrooms.Add(new ClassroomModel
                {
                    Id = (100000 + index).ToString(),
                    Name = $"Year {year} {subject}",
                    Section = $"{year}{(char)('A' + random.Next(6))}{random.Next(1, 4)}",
                    State = state,
                    OwnerId = _teachers[random.Next(_teachers.Length)],
                    CreatedOn = DateTimeOffset.Now.AddDays(-random.Next(30, 900)),
                    UpdatedOn = DateTimeOffset.Now.AddDays(-random.Next(0, 30))
                });

                // Google returns classrooms in pages, so report progress the same way
                if (index % 250 == 0)
                {
                    progress?.Report(index);
                    await Task.Delay(150, cancellationToken);
                }
            }

            progress?.Report(classrooms.Count);
            return classrooms.Where(classroom => query.States.Contains(classroom.State)).ToList();
        }

        public async Task LoadDetailsAsync(ClassroomModel classroom, CancellationToken cancellationToken)
        {
            await Task.Delay(Random.Shared.Next(100, 600), cancellationToken);

            classroom.OwnerEmail = classroom.OwnerId + "@example.school";
            classroom.TeacherCount = Random.Shared.Next(1, 4);
            classroom.StudentCount = Random.Shared.Next(5, 32);
            classroom.HasDetails = true;
        }

        // Mostly active, with some archived and a few provisioned
        private static ClassroomState PickState(int roll)
        {
            if (roll < 2)
            {
                return ClassroomState.Archived;
            }

            if (roll == 2)
            {
                return ClassroomState.Provisioned;
            }

            return ClassroomState.Active;
        }
    }
}
#endif
