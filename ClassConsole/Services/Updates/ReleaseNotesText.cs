using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace ClassConsole.Services.Updates
{
    /// <summary>
    /// Turns release notes from Markdown into plain text, as there's nothing in the app that shows Markdown.
    /// </summary>
    public static class ReleaseNotesText
    {
        // [text](https://...) keeps just the text
        private static readonly Regex _link = new(@"\[([^\]]+)\]\([^)]+\)");

        // Release Drafter escapes characters like \* and \_ in titles so GitHub doesn't treat them as formatting
        private static readonly Regex _escapedCharacter = new(@"\\([\\`*_{}\[\]()#+\-.!<>&])");

        private static readonly Regex _extraBlankLines = new(@"\n{3,}");

        public static string? FromMarkdown(string? markdown)
        {
            if (string.IsNullOrWhiteSpace(markdown))
            {
                return null;
            }

            List<string> lines = new();
            foreach (string markdownLine in markdown.Replace("\r\n", "\n").Split('\n'))
            {
                string line = markdownLine.Trim();

                if (line.StartsWith('#'))
                {
                    line = line.TrimStart('#').Trim();
                }
                else if (line.StartsWith("- ") || line.StartsWith("* "))
                {
                    line = "•  " + line.Substring(2).Trim();
                }

                line = line.Replace("**", string.Empty);
                line = _link.Replace(line, "$1");
                line = _escapedCharacter.Replace(line, "$1");

                lines.Add(line);
            }

            string text = _extraBlankLines.Replace(string.Join("\n", lines), "\n\n").Trim();
            if (text.Length == 0)
            {
                return null;
            }

            return text;
        }
    }
}
