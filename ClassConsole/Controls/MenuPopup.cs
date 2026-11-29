using Avalonia;
using Avalonia.Controls.Primitives;
using Avalonia.Threading;
using System;

namespace ClassConsole.Controls
{
    /// <summary>
    /// A popup for menus that plays an animation as it opens and closes. Its child gets the Open class while open,
    /// and the Closing class for CloseDuration while it animates away.
    /// </summary>
    public class MenuPopup : Popup
    {
        public static readonly StyledProperty<TimeSpan> CloseDurationProperty = AvaloniaProperty.Register<MenuPopup, TimeSpan>(nameof(CloseDuration));

        private IDisposable? _closeTimer;
        private bool _isClosing;
        private bool _hasFinishedClosing;

        public TimeSpan CloseDuration
        {
            get { return GetValue(CloseDurationProperty); }
            set { SetValue(CloseDurationProperty, value); }
        }

        static MenuPopup()
        {
            // Popups close the moment IsOpen goes false, including when you click away.
            // This holds it open until the closing animation has finished.
            IsOpenProperty.OverrideMetadata<MenuPopup>(new StyledPropertyMetadata<bool>(coerce: CoerceIsOpen));
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);

            if (change.Property == IsOpenProperty && IsOpen)
            {
                Child?.Classes.Add("Open");
            }
        }

        private static bool CoerceIsOpen(AvaloniaObject sender, bool isOpen)
        {
            return ((MenuPopup)sender).CoerceIsOpen(isOpen);
        }

        private bool CoerceIsOpen(bool isOpen)
        {
            if (isOpen)
            {
                CancelClosing();
                return true;
            }

            // Already closed, or the animation has finished so it can close now
            if (IsOpen == false || _hasFinishedClosing)
            {
                return false;
            }

            if (_isClosing == false)
            {
                StartClosing();
            }

            return true;
        }

        private void StartClosing()
        {
            _isClosing = true;
            Child?.Classes.Remove("Open");
            Child?.Classes.Add("Closing");
            _closeTimer = DispatcherTimer.RunOnce(FinishClosing, CloseDuration);
        }

        // Opened again before it finished closing
        private void CancelClosing()
        {
            if (_isClosing == false)
            {
                return;
            }

            _closeTimer?.Dispose();
            _closeTimer = null;
            _isClosing = false;
            Child?.Classes.Remove("Closing");
            Child?.Classes.Add("Open");
        }

        private void FinishClosing()
        {
            _closeTimer = null;
            _hasFinishedClosing = true;
            CoerceValue(IsOpenProperty);
            _hasFinishedClosing = false;
            _isClosing = false;
            Child?.Classes.Remove("Closing");
        }
    }
}
