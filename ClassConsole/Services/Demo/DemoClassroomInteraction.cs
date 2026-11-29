#if DEBUG
using ClassConsole.Models;
using ClassConsole.Resources;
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
        private static readonly string[] _firstNames = { "Amelia", "Ben", "Chloe", "Daniel", "Ella", "Finn", "Grace", "Harry", "Isla", "Jack", "Kai", "Lily", "Mia", "Noah", "Olivia", "Priya", "Ruby", "Sam", "Theo", "Zara" };
        private static readonly string[] _lastNames = { "Ahmed", "Baker", "Clarke", "Davies", "Hughes", "Jones", "Murphy", "Nowak", "Okafor", "Shaw", "Taylor", "Wright" };
        private const string Domain = "@example.school";

        public bool CanConnect => true;

        // The demo data never changes, so this is never raised
        public event EventHandler? ConnectionChanged
        {
            add { }
            remove { }
        }

        // Made once so changes stick until the app closes, like they would in Google
        private readonly List<ClassroomModel> _classrooms = CreateClassrooms();
        private readonly List<DirectoryUserModel> _directory = CreateDirectory();

        // Each classroom's teachers and students, made the first time they're needed
        private readonly Dictionary<string, List<ClassroomMemberModel>> _members = new();

        // Ownership transfers Google is still finishing, by classroom
        private readonly Dictionary<string, (string PreviousOwnerId, DateTime FinishesAt)> _transfers = new();

        public async Task<List<ClassroomModel>> ListClassroomsAsync(ClassroomQuery query, IProgress<int>? progress, CancellationToken cancellationToken)
        {
            List<ClassroomModel> classrooms = new();

            for (int index = 0; index < _classrooms.Count; index++)
            {
                if (query.States.Contains(_classrooms[index].State) && IsIn(_classrooms[index], query.TeacherEmail, ClassroomRole.Teacher) && IsIn(_classrooms[index], query.StudentEmail, ClassroomRole.Student))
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

            List<ClassroomMemberModel> members = GetMembers(classroom.Id);

            classroom.OwnerEmail = classroom.OwnerId + Domain;
            classroom.TeacherCount = members.Count(member => member.Role == ClassroomRole.Teacher);
            classroom.StudentCount = members.Count(member => member.Role == ClassroomRole.Student);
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

        public async Task<List<ClassroomMemberModel>> ListMembersAsync(string classroomId, ClassroomRole role, CancellationToken cancellationToken)
        {
            await Task.Delay(Random.Shared.Next(200, 600), cancellationToken);

            Find(classroomId);
            return GetMembers(classroomId)
                .Where(member => member.Role == role)
                .Select(Copy)
                .ToList();
        }

        public async Task<(ClassroomMemberModel Member, bool WasAdded)> AddMemberAsync(string classroomId, string email, ClassroomRole role, CancellationToken cancellationToken)
        {
            await Task.Delay(Random.Shared.Next(200, 600), cancellationToken);
            ThrowSometimes();

            Find(classroomId);
            List<ClassroomMemberModel> members = GetMembers(classroomId);

            ClassroomMemberModel? existingMember = members.Find(member => string.Equals(member.Email, email, StringComparison.OrdinalIgnoreCase));
            if (existingMember != null)
            {
                if (existingMember.Role != role)
                {
                    string message = role == ClassroomRole.Teacher ? Strings.MemberError_AlreadyStudent : Strings.MemberError_AlreadyTeacher;
                    throw new ClassConsoleException(string.Format(message, email));
                }

                return (Copy(existingMember), false);
            }

            DirectoryUserModel? user = _directory.Find(user => string.Equals(user.Email, email, StringComparison.OrdinalIgnoreCase));
            if (user == null)
            {
                throw new ClassConsoleException(string.Format(Strings.MemberError_UserNotFound, email));
            }

            ClassroomMemberModel newMember = ToMember(user, role);
            members.Add(newMember);
            return (Copy(newMember), true);
        }

        public async Task<bool> RemoveMemberAsync(string classroomId, string userId, ClassroomRole role, CancellationToken cancellationToken)
        {
            await Task.Delay(Random.Shared.Next(200, 600), cancellationToken);
            ThrowSometimes();

            ClassroomModel classroom = Find(classroomId);
            List<ClassroomMemberModel> members = GetMembers(classroomId);

            // Google takes an ID or an email, so this does too
            ClassroomMemberModel? member = members.Find(member => member.Role == role && (member.UserId == userId || string.Equals(member.Email, userId, StringComparison.OrdinalIgnoreCase)));
            if (member == null)
            {
                return false;
            }

            if (role == ClassroomRole.Teacher && member.UserId == classroom.OwnerId)
            {
                throw new ClassConsoleException(Strings.MemberError_CannotRemoveOwner);
            }

            // Like Google, the previous owner can't be removed until the transfer has finished
            if (role == ClassroomRole.Teacher && _transfers.TryGetValue(classroomId, out (string PreviousOwnerId, DateTime FinishesAt) transfer)
                && transfer.PreviousOwnerId == member.UserId && DateTime.Now < transfer.FinishesAt)
            {
                throw new OwnershipTransferInProgressException();
            }

            members.Remove(member);
            return true;
        }

        public async Task<ClassroomModel> SetOwnerAsync(string classroomId, ClassroomMemberModel newOwner, CancellationToken cancellationToken)
        {
            await Task.Delay(Random.Shared.Next(200, 600), cancellationToken);
            ThrowSometimes();

            ClassroomModel classroom = Find(classroomId);
            bool isTeacher = GetMembers(classroomId).Exists(member => member.Role == ClassroomRole.Teacher && member.UserId == newOwner.UserId);
            if (isTeacher == false)
            {
                throw new ClassConsoleException("Demo: the new owner has to be a teacher in the classroom first.");
            }

            // Google takes a while to finish moving the class, usually seconds but sometimes longer than the app waits
            _transfers[classroomId] = (classroom.OwnerId, DateTime.Now.AddSeconds(Random.Shared.Next(3, 75)));

            classroom.OwnerId = newOwner.UserId;
            classroom.UpdatedOn = DateTimeOffset.Now;
            return Copy(classroom);
        }

        public async Task<List<DirectoryUserModel>> SearchUsersAsync(string text, CancellationToken cancellationToken)
        {
            await Task.Delay(Random.Shared.Next(150, 400), cancellationToken);

            string searchText = text.Trim();
            return _directory
                .Where(user => user.Email.StartsWith(searchText, StringComparison.OrdinalIgnoreCase)
                    || user.Name.StartsWith(searchText, StringComparison.OrdinalIgnoreCase)
                    || user.Name.Split(' ').Any(word => word.StartsWith(searchText, StringComparison.OrdinalIgnoreCase)))
                .Take(10)
                .ToList();
        }

        private bool IsIn(ClassroomModel classroom, string? email, ClassroomRole role)
        {
            if (email == null)
            {
                return true;
            }

            return GetMembers(classroom.Id).Exists(member => member.Role == role && string.Equals(member.Email, email, StringComparison.OrdinalIgnoreCase));
        }

        private List<ClassroomMemberModel> GetMembers(string classroomId)
        {
            if (_members.TryGetValue(classroomId, out List<ClassroomMemberModel>? members))
            {
                return members;
            }

            // Seeded from the ID so a classroom has the same people every time it's made
            Random random = new(int.Parse(classroomId));
            ClassroomModel classroom = Find(classroomId);
            members = new List<ClassroomMemberModel>();

            List<DirectoryUserModel> teachers = _directory.Where(user => _teachers.Contains(user.Id)).ToList();
            List<DirectoryUserModel> students = _directory.Where(user => _teachers.Contains(user.Id) == false).ToList();

            members.Add(ToMember(teachers.First(teacher => teacher.Id == classroom.OwnerId), ClassroomRole.Teacher));
            foreach (DirectoryUserModel teacher in teachers.OrderBy(teacher => random.Next()).Take(random.Next(0, 3)))
            {
                if (teacher.Id != classroom.OwnerId)
                {
                    members.Add(ToMember(teacher, ClassroomRole.Teacher));
                }
            }

            foreach (DirectoryUserModel student in students.OrderBy(student => random.Next()).Take(random.Next(5, 32)))
            {
                members.Add(ToMember(student, ClassroomRole.Student));
            }

            _members[classroomId] = members;
            return members;
        }

        // Some fail so the results can be tried out
        private static void ThrowSometimes()
        {
            if (Random.Shared.Next(15) == 0)
            {
                throw new ClassConsoleException("Demo: Google refused this change.");
            }
        }

        private static ClassroomMemberModel ToMember(DirectoryUserModel user, ClassroomRole role)
        {
            return new ClassroomMemberModel
            {
                UserId = user.Id,
                Email = user.Email,
                Name = user.Name,
                Role = role
            };
        }

        private static ClassroomMemberModel Copy(ClassroomMemberModel member)
        {
            return new ClassroomMemberModel
            {
                UserId = member.UserId,
                Email = member.Email,
                Name = member.Name,
                Role = member.Role
            };
        }

        private static List<DirectoryUserModel> CreateDirectory()
        {
            List<DirectoryUserModel> users = new();

            foreach (string teacher in _teachers)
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

            return users;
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
