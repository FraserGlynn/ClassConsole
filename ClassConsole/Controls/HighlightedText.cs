using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;
using System;

namespace ClassConsole.Controls
{
    /// <summary>
    /// Text with the part that matches a search in bold, the way Google shows search results.
    /// Only matches at the start of a word count, e.g. "test" in "parent.test@school.org", as that's how Google searches.
    /// Styled like a TextBlock, so the type scale classes work on it.
    /// </summary>
    public class HighlightedText : TextBlock
    {
        public static readonly StyledProperty<string?> FullTextProperty = AvaloniaProperty.Register<HighlightedText, string?>(nameof(FullText));
        public static readonly StyledProperty<string?> HighlightProperty = AvaloniaProperty.Register<HighlightedText, string?>(nameof(Highlight));

        public string? FullText
        {
            get => GetValue(FullTextProperty);
            set => SetValue(FullTextProperty, value);
        }

        public string? Highlight
        {
            get => GetValue(HighlightProperty);
            set => SetValue(HighlightProperty, value);
        }

        protected override Type StyleKeyOverride => typeof(TextBlock);

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);

            if (change.Property == FullTextProperty || change.Property == HighlightProperty)
            {
                BuildInlines();
            }
        }

        private void BuildInlines()
        {
            string text = FullText ?? string.Empty;
            string highlight = Highlight?.Trim() ?? string.Empty;

            InlineCollection inlines = new();
            int matchIndex = FindWordStart(text, highlight);

            if (matchIndex < 0)
            {
                inlines.Add(new Run(text));
            }
            else
            {
                inlines.Add(new Run(text.Substring(0, matchIndex)));
                inlines.Add(new Run(text.Substring(matchIndex, highlight.Length)) { FontWeight = FontWeight.Bold });
                inlines.Add(new Run(text.Substring(matchIndex + highlight.Length)));
            }

            Inlines = inlines;
        }

        // Returns -1 if there's nothing to highlight
        private static int FindWordStart(string text, string highlight)
        {
            if (highlight.Length == 0)
            {
                return -1;
            }

            int index = text.IndexOf(highlight, StringComparison.CurrentCultureIgnoreCase);
            while (index >= 0)
            {
                if (index == 0 || char.IsLetterOrDigit(text[index - 1]) == false)
                {
                    return index;
                }

                index = text.IndexOf(highlight, index + 1, StringComparison.CurrentCultureIgnoreCase);
            }

            return -1;
        }
    }
}
