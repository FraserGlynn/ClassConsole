using System.Threading.Tasks;

namespace ClassConsole.Services
{
    /// <summary>
    /// Lets view models ask for a file without knowing about windows.
    /// </summary>
    public interface IFileDialogService
    {
        /// <summary>
        /// Returns the file's text, or null if they cancelled.
        /// </summary>
        Task<string?> OpenTextFileAsync(string title, string fileTypeName, params string[] patterns);
    }
}
