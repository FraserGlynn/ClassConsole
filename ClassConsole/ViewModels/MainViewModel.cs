using ClassConsole.Commands;
using System.Windows.Input;

namespace ClassConsole.ViewModels
{
    public class MainViewModel : ViewModel
    {
        private bool _isStyleGalleryOpen;
        public bool IsStyleGalleryOpen
        {
            get
            {
                return _isStyleGalleryOpen;
            }
            set
            {
                _isStyleGalleryOpen = value;
                OnPropertyChanged(nameof(IsStyleGalleryOpen));
            }
        }

#if DEBUG
        public bool IsDebugBuild => true;
#else
        public bool IsDebugBuild => false;
#endif

        public ICommand ToggleStyleGalleryCommand { get; }

        public MainViewModel()
        {
            ToggleStyleGalleryCommand = new RelayCommand(ToggleStyleGallery);
        }

        private void ToggleStyleGallery() => IsStyleGalleryOpen = IsStyleGalleryOpen == false;
    }
}
