using System;
using System.Runtime.InteropServices;

namespace ClassConsole.Styles
{
    /// <summary>
    /// M3's motion durations: https://m3.material.io/styles/motion/easing-and-duration/tokens-specs
    /// Used from XAML with x:Static. If "Animation effects" is turned off in Windows they're all next to nothing,
    /// so things still open and close, just without moving.
    /// </summary>
    public static class Motion
    {
        private const int SPI_GETCLIENTAREAANIMATION = 0x1042;

        // Avalonia's animations need some length, so this stands in for "no animation"
        private static readonly TimeSpan _instant = TimeSpan.FromMilliseconds(1);

        public static bool IsReduced { get; private set; }

        public static TimeSpan Short3 => Pick(150);
        public static TimeSpan Short4 => Pick(200);
        public static TimeSpan Medium1 => Pick(250);
        public static TimeSpan Medium2 => Pick(300);
        public static TimeSpan Medium3 => Pick(350);
        public static TimeSpan Medium4 => Pick(400);

        /// <summary>
        /// How faint the loading placeholders get as they pulse. With animations off they don't pulse at all.
        /// </summary>
        public static double PlaceholderFadedOpacity => IsReduced ? 1 : 0.4;

        /// <summary>
        /// Call before any XAML loads, as the values are read when the styles are created.
        /// </summary>
        public static void ReadSystemSetting()
        {
            if (OperatingSystem.IsWindows() == false)
            {
                return;
            }

            if (SystemParametersInfo(SPI_GETCLIENTAREAANIMATION, 0, out bool isAnimationOn, 0))
            {
                IsReduced = isAnimationOn == false;
            }
        }

        private static TimeSpan Pick(int milliseconds)
        {
            if (IsReduced)
            {
                return _instant;
            }

            return TimeSpan.FromMilliseconds(milliseconds);
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SystemParametersInfo(int action, int param, out bool value, int winIni);
    }
}
