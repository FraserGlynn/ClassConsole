using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Styling;

namespace ClassConsole.Views
{
    public partial class StyleGalleryView : UserControl
    {
        // Each colour role, paired with the colour that's meant to be used for text on top of it
        private static readonly (string Role, string TextRole)[] _colourRoles =
        {
            ("Primary", "OnPrimary"),
            ("OnPrimary", "Primary"),
            ("PrimaryContainer", "OnPrimaryContainer"),
            ("OnPrimaryContainer", "PrimaryContainer"),
            ("Secondary", "OnSecondary"),
            ("OnSecondary", "Secondary"),
            ("SecondaryContainer", "OnSecondaryContainer"),
            ("OnSecondaryContainer", "SecondaryContainer"),
            ("Tertiary", "OnTertiary"),
            ("OnTertiary", "Tertiary"),
            ("TertiaryContainer", "OnTertiaryContainer"),
            ("OnTertiaryContainer", "TertiaryContainer"),
            ("Error", "OnError"),
            ("OnError", "Error"),
            ("ErrorContainer", "OnErrorContainer"),
            ("OnErrorContainer", "ErrorContainer"),
            ("SurfaceDim", "OnSurface"),
            ("Surface", "OnSurface"),
            ("SurfaceBright", "OnSurface"),
            ("SurfaceContainerLowest", "OnSurface"),
            ("SurfaceContainerLow", "OnSurface"),
            ("SurfaceContainer", "OnSurface"),
            ("SurfaceContainerHigh", "OnSurface"),
            ("SurfaceContainerHighest", "OnSurface"),
            ("SurfaceVariant", "OnSurfaceVariant"),
            ("OnSurface", "Surface"),
            ("OnSurfaceVariant", "Surface"),
            ("Outline", "Surface"),
            ("OutlineVariant", "OnSurface"),
            ("InverseSurface", "InverseOnSurface"),
            ("InverseOnSurface", "InverseSurface"),
            ("InversePrimary", "OnSurface")
        };

        public StyleGalleryView()
        {
            InitializeComponent();
            AddColourSwatches();
        }

        private void AddColourSwatches()
        {
            foreach ((string role, string textRole) in _colourRoles)
            {
                TextBlock label = new()
                {
                    Text = role,
                    TextWrapping = Avalonia.Media.TextWrapping.Wrap,
                    VerticalAlignment = VerticalAlignment.Bottom
                };
                label.Classes.Add("LabelMedium");
                label.Bind(TextBlock.ForegroundProperty, label.GetResourceObservable(textRole + "Brush"));

                Border swatch = new()
                {
                    Width = 150,
                    Height = 72,
                    Padding = new Thickness(12, 8),
                    CornerRadius = new CornerRadius(8),
                    BorderThickness = new Thickness(1),
                    Child = label
                };
                swatch.Bind(Border.BackgroundProperty, swatch.GetResourceObservable(role + "Brush"));
                swatch.Bind(Border.BorderBrushProperty, swatch.GetResourceObservable("OutlineVariantBrush"));

                ColourSwatches.Children.Add(swatch);
            }
        }

        private void LightButton_Click(object? sender, RoutedEventArgs e) => SetThemeVariant(ThemeVariant.Light);

        private void DarkButton_Click(object? sender, RoutedEventArgs e) => SetThemeVariant(ThemeVariant.Dark);

        private void SystemButton_Click(object? sender, RoutedEventArgs e) => SetThemeVariant(ThemeVariant.Default);

        private static void SetThemeVariant(ThemeVariant themeVariant)
        {
            if (Application.Current != null)
            {
                Application.Current.RequestedThemeVariant = themeVariant;
            }
        }
    }
}
