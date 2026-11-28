#if DEBUG
using ClassConsole.Models;
using ClassConsole.Services.Google;
using System;
using System.Collections.Generic;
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

        // Made once so changes stick until the app closes, like they would in Google
        private readonly List<ClassroomModel> _classrooms = CreateClassrooms();

        public async Task<List<ClassroomModel>> ListClassroomsAsync(ClassroomQuery query, IProgress<int>? progress, CancellationToken cancellationToken)
        {
            List<ClassroomModel> classrooms = new();

            for (int index = 0; index < _classrooms.Count; index++)
            {
                if (query.States.Contains(_classrooms[index].State))
                {
                    classrooms.Add(Copy(_classrooms[index]));
                }

                // Google returns classrooms in pages, so report progress the same way
                if (index % 250 == 0)
                {
                    progress?.Report(classrooms.Count);
                    await Task.Delay(150, cancellationToken);
                }
            }

            progress?.Report(classrooms.Count);
            return classrooms;
        }

        public async Task LoadDetailsAsync(ClassroomModel classroom, CancellationToken cancellationToken)
        {
            await Task.Delay(Random.Shared.Next(100, 600), cancellationToken);

            classroom.OwnerEmail = classroom.OwnerId + "@example.school";
            classroom.TeacherCount = Random.Shared.Next(1, 4);
            classroom.StudentCount = Random.Shared.Next(5, 32);
            classroom.HasDetails = true;
        }

        public async Task<ClassroomModel> UpdateClassroomAsync(string classroomId, ClassroomChanges changes, CancellationToken cancellationToken)
        {
            await Task.Delay(Random.Shared.Next(200, 800), cancellationToken);

            // Some fail so the results page can be tried out
            if (Random.Shared.Next(15) == 0)
            {
                throw new ClassConsoleException("Demo: Google refused to change this classroom.");
            }

            ClassroomModel classroom = Find(classroomId);
            classroom.Name = changes.Name ?? classroom.Name;
            classroom.Section = changes.Section ?? classroom.Section;
            classroom.Room = changes.Room ?? classroom.Room;
            classroom.Heading = changes.Heading ?? classroom.Heading;
            classroom.Description = changes.Description ?? classroom.Description;
            classroom.State = changes.State ?? classroom.State;
            classroom.UpdatedOn = DateTimeOffset.Now;

            return Copy(classroom);
        }

        public async Task DeleteClassroomAsync(string classroomId, CancellationToken cancellationToken)
        {
            await Task.Delay(Random.Shared.Next(200, 800), cancellationToken);

            ClassroomModel classroom = Find(classroomId);

            // Pretends Google won't delete active classrooms, so archiving first can be tried out
            if (classroom.State == ClassroomState.Active)
            {
                throw new ClassConsoleException("Demo: only archived classrooms can be deleted.");
            }

            _classrooms.Remove(classroom);
        }

        private ClassroomModel Find(string classroomId)
        {
            ClassroomModel? classroom = _classrooms.Find(classroom => classroom.Id == classroomId);
            if (classroom == null)
            {
                throw new ClassConsoleException("Demo: this classroom no longer exists.");
            }

            return classroom;
        }

        private static List<ClassroomModel> CreateClassrooms()
        {
            List<ClassroomModel> classrooms = new();
            Random random = new(42);

            for (int index = 0; index < ClassroomCount; index++)
            {
                string subject = _subjects[random.Next(_subjects.Length)];
                int year = random.Next(7, 14);

                classrooms.Add(new ClassroomModel
                {
                    Id = (100000 + index).ToString(),
                    Name = $"Year {year} {subject}",
                    Section = $"{year}{(char)('A' + random.Next(6))}{random.Next(1, 4)}",
                    State = PickState(random.Next(20)),
                    OwnerId = _teachers[random.Next(_teachers.Length)],
                    CreatedOn = DateTimeOffset.Now.AddDays(-random.Next(30, 900)),
                    UpdatedOn = DateTimeOffset.Now.AddDays(-random.Next(0, 30))
                });
            }

            return classrooms;
        }

        // The store keeps its own copies, the same as it would with classrooms from Google
        private static ClassroomModel Copy(ClassroomModel classroom)
        {
            return new ClassroomModel
            {
                Id = classroom.Id,
                Name = classroom.Name,
                Section = classroom.Section,
                Room = classroom.Room,
                Heading = classroom.Heading,
                Description = classroom.Description,
                State = classroom.State,
                OwnerId = classroom.OwnerId,
                CreatedOn = classroom.CreatedOn,
                UpdatedOn = classroom.UpdatedOn
            };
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
