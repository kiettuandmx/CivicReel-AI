using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using CivicReel.API.DTOs;

namespace CivicReel.API.Services;

public sealed partial class PdfTextCleaningService : IPdfTextCleaningService
{
    public IReadOnlyList<PdfPageText> Clean(IReadOnlyList<PdfPageText> pages)
    {
        return pages
            .Select(page => page with { CleanedText = CleanText(page.RawText) })
            .ToArray();
    }

    private static string CleanText(string rawText)
    {
        var normalized = rawText
            .Normalize(NormalizationForm.FormC)
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n');

        var withoutControls = new StringBuilder(normalized.Length);
        foreach (var character in normalized)
        {
            if (character is '\n' or '\t'
                || CharUnicodeInfo.GetUnicodeCategory(character)
                    is not UnicodeCategory.Control)
            {
                withoutControls.Append(character);
            }
        }

        var output = new List<string>();
        var previousWasBlank = false;
        foreach (var sourceLine in withoutControls.ToString().Split('\n'))
        {
            var line = HorizontalWhitespace().Replace(sourceLine, " ").Trim();
            var isBlank = line.Length == 0;
            if (isBlank && (previousWasBlank || output.Count == 0))
            {
                continue;
            }

            output.Add(line);
            previousWasBlank = isBlank;
        }

        while (output.Count > 0 && output[^1].Length == 0)
        {
            output.RemoveAt(output.Count - 1);
        }

        return string.Join('\n', output);
    }

    [GeneratedRegex(@"[ \t\f\v]+")]
    private static partial Regex HorizontalWhitespace();
}
