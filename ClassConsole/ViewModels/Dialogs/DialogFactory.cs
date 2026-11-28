using ClassConsole.Services;
using ClassConsole.Services.Google;
using ClassConsole.Services.Settings;
using ClassConsole.Stores;

namespace ClassConsole.ViewModels.Dialogs
{
    /// <summary>
    /// Makes a fresh view model every time a dialog opens.
    /// </summary>
    public class DialogFactory
    {
        private readonly DialogNavigationStore _dialogNavigationStore;
        private readonly ISettingsService _settingsService;
        private readonly GoogleServiceProvider _googleServiceProvider;
        private readonly IFileDialogService _fileDialogService;

        public DialogFactory(DialogNavigationStore dialogNavigationStore, ISettingsService settingsService, GoogleServiceProvider googleServiceProvider, IFileDialogService fileDialogService)
        {
            _dialogNavigationStore = dialogNavigationStore;
            _settingsService = settingsService;
            _googleServiceProvider = googleServiceProvider;
            _fileDialogService = fileDialogService;
        }

        public SettingsDialogViewModel CreateSettingsDialog()
        {
            return new SettingsDialogViewModel(_dialogNavigationStore, _settingsService, _googleServiceProvider, _fileDialogService);
        }
    }
}
