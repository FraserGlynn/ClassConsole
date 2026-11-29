namespace ClassConsole.Models
{
    /// <summary>
    /// Someone who couldn't be added to a classroom, and why.
    /// </summary>
    public class PersonFailure
    {
        public DirectoryUserModel Person { get; }
        public string ErrorMessage { get; }

        public string PersonText => string.IsNullOrEmpty(Person.Name) ? Person.Email : Person.Name + " (" + Person.Email + ")";

        public PersonFailure(DirectoryUserModel person, string errorMessage)
        {
            Person = person;
            ErrorMessage = errorMessage;
        }
    }
}
