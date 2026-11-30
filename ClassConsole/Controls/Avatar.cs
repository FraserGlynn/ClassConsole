using Avalonia;
using Avalonia.Controls.Primitives;
using Avalonia.Media;

namespace ClassConsole.Controls
{
    /// <summary>
    /// A round avatar with the first letter of someone's name on a colour picked from their email, so the same person
    /// always gets the same colour. Their photo covers the letter when there is one, and a tick covers both when IsChecked.
    /// See Styles/Controls/Avatars.axaml.
    /// </summary>
    public class Avatar : TemplatedControl
    {
        public static readonly StyledProperty<string?> NameTextProperty = AvaloniaProperty.Register<Avatar, string?>(nameof(NameText));
        public static readonly StyledProperty<string?> ColourKeyProperty = AvaloniaProperty.Register<Avatar, string?>(nameof(ColourKey));
        public static readonly StyledProperty<bool> IsCheckedProperty = AvaloniaProperty.Register<Avatar, bool>(nameof(IsChecked));
        public static readonly StyledProperty<IImage?> PhotoProperty = AvaloniaProperty.Register<Avatar, IImage?>(nameof(Photo));
        public static readonly StyledProperty<string> InitialProperty = AvaloniaProperty.Register<Avatar, string>(nameof(Initial), string.Empty);

        // Mid-tone colours that white text reads well on in light and dark themes
        private static readonly Color[] _colours =
        {
            Color.Parse("#C62828"),
            Color.Parse("#AD1457"),
            Color.Parse("#283593"),
            Color.Parse("#1565C0"),
            Color.Parse("#00695C"),
            Color.Parse("#2E7D32"),
            Color.Parse("#D84315"),
            Color.Parse("#546E7A")
        };

        /// <summary>
        /// The name the letter comes from.
        /// </summary>
        public string? NameText
        {
            get => GetValue(NameTextProperty);
            set => SetValue(NameTextProperty, value);
        }

        /// <summary>
        /// What picks the colour, e.g. the email, which doesn't change when someone's name does.
        /// </summary>
        public string? ColourKey
        {
            get => GetValue(ColourKeyProperty);
            set => SetValue(ColourKeyProperty, value);
        }

        public IImage? Photo
        {
            get => GetValue(PhotoProperty);
            set => SetValue(PhotoProperty, value);
        }

        public bool IsChecked
        {
            get => GetValue(IsCheckedProperty);
            set => SetValue(IsCheckedProperty, value);
        }

        /// <summary>
        /// Worked out from NameText, for the template to show.
        /// </summary>
        public string Initial
        {
            get => GetValue(InitialProperty);
            private set => SetValue(InitialProperty, value);
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);

            if (change.Property == NameTextProperty)
            {
                string name = NameText?.Trim() ?? string.Empty;
                Initial = name.Length > 0 ? char.ToUpper(name[0]).ToString() : string.Empty;
            }

            if (change.Property == ColourKeyProperty)
            {
                Background = new SolidColorBrush(PickColour(ColourKey ?? string.Empty));
            }
        }

        // string.GetHashCode changes every time the app runs, so this adds up the characters instead
        private static Color PickColour(string key)
        {
            int total = 0;
            foreach (char character in key.ToLowerInvariant())
            {
                total += character;
            }

            return _colours[total % _colours.Length];
        }
    }
}
