using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace ClassConsole.Services
{
    public class FileDialogService : IFileDialogService
    {
        public async Task<string?> OpenTextFileAsync(string title, string fileTypeName, params string[] patterns)
        {
            TopLevel? window = GetMainWindow();
            if (window == null)
            {
                return null;
            }

            FilePickerOpenOptions options = new()
            {
                Title = title,
                AllowMultiple = false,
                FileTypeFilter = new List<FilePickerFileType>
                {
                    new FilePickerFileType(fileTypeName) { Patterns = patterns }
                }
            };

            IReadOnlyList<IStorageFile> files = await window.StorageProvider.OpenFilePickerAsync(options);
            if (files.Count == 0)
            {
                return null;
            }

            using (Stream stream = await files[0].OpenReadAsync())
            using (StreamReader reader = new(stream))
            {
                return await reader.ReadToEndAsync();
            }
        }

        private static TopLevel? GetMainWindow()
        {
            if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                return desktop.MainWindow;
            }

            return null;
        }
    }
}
