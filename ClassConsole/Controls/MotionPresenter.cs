using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using System;

namespace ClassConsole.Controls
{
    /// <summary>
    /// Shows Item, and when Item is cleared keeps the old content on screen for CloseDuration so a closing animation can play.
    /// Style the animations with the :open and :closing pseudo-classes. Don't bind IsVisible, this looks after it.
    /// </summary>
    public class MotionPresenter : ContentControl
    {
        public static readonly StyledProperty<object?> ItemProperty = AvaloniaProperty.Register<MotionPresenter, object?>(nameof(Item));
        public static readonly StyledProperty<TimeSpan> CloseDurationProperty = AvaloniaProperty.Register<MotionPresenter, TimeSpan>(nameof(CloseDuration));

        private IDisposable? _closeTimer;

        public object? Item
        {
            get { return GetValue(ItemProperty); }
            set { SetValue(ItemProperty, value); }
        }

        public TimeSpan CloseDuration
        {
            get { return GetValue(CloseDurationProperty); }
            set { SetValue(CloseDurationProperty, value); }
        }

        // Uses ContentControl's look, so styles select it as ContentControl
        protected override Type StyleKeyOverride => typeof(ContentControl);

        public MotionPresenter()
        {
            IsVisible = false;
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);

            if (change.Property == ItemProperty)
            {
                ItemChanged(change.NewValue);
            }
        }

        private void ItemChanged(object? item)
        {
            _closeTimer?.Dispose();
            _closeTimer = null;

            if (item != null)
            {
                // Swapping one item for another just changes the content, it only animates when there was nothing showing
                bool wasShowing = PseudoClasses.Contains(":open");

                Content = item;
                IsVisible = true;
                IsHitTestVisible = true;
                PseudoClasses.Set(":closing", false);

                if (wasShowing == false)
                {
                    PseudoClasses.Set(":open", true);
                }

                return;
            }

            // Keeps showing what was there while it animates away, but nothing can be clicked
            PseudoClasses.Set(":open", false);
            PseudoClasses.Set(":closing", true);
            IsHitTestVisible = false;
            _closeTimer = DispatcherTimer.RunOnce(FinishClosing, CloseDuration);
        }

        private void FinishClosing()
        {
            _closeTimer = null;
            PseudoClasses.Set(":closing", false);
            IsVisible = false;
            Content = null;
        }
    }
}
