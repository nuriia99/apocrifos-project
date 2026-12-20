using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

using Apocrifo.Application.Contracts;
using Apocrifo.Domain;

namespace Apocrifo.Application.Impl;

internal static partial class CanonChunker
{
    internal const int MaxChunkChars = 800;

    public static IReadOnlyList<CanonChunk> Chunk(CanonDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);

        if (string.IsNullOrWhiteSpace(document.Source))
        {
            throw new ArgumentException("The document source is required.", nameof(document));
        }

        if (string.IsNullOrWhiteSpace(document.Markdown))
        {
            return [];
        }

        var chunks = new List<CanonChunk>();
        var usedAnchors = new HashSet<string>(StringComparer.Ordinal);
        foreach (var section in ParseSections(document.Markdown))
        {
            var baseAnchor = Slugify(section.Heading);
            if (baseAnchor.Length == 0)
            {
                baseAnchor = "general";
            }

            foreach (var content in SplitContent(section.Content, MaxChunkChars))
            {
                var anchor = NextAnchor(baseAnchor, usedAnchors);
                chunks.Add(new CanonChunk(
                    $"{document.Source}#{anchor}",
                    document.Source,
                    section.Heading,
                    content));
            }
        }

        return chunks;
    }

    private static List<Section> ParseSections(string markdown)
    {
        var sections = new List<Section>();
        var heading = string.Empty;
        var lines = new List<string>();

        foreach (var line in markdown.ReplaceLineEndings("\n").Split('\n'))
        {
            var match = HeadingRegex().Match(line);
            if (match.Success)
            {
                AddSection(sections, heading, lines);
                heading = match.Groups["text"].Value.Trim();
                lines.Clear();
                continue;
            }

            lines.Add(line);
        }

        AddSection(sections, heading, lines);
        return sections;
    }

    private static void AddSection(List<Section> sections, string heading, List<string> lines)
    {
        var content = string.Join('\n', lines).Trim();
        if (content.Length > 0)
        {
            sections.Add(new Section(heading, content));
        }
    }

    private static List<string> SplitContent(string content, int maxChars)
    {
        var units = new List<string>();
        foreach (var paragraph in BlankLineRegex().Split(content))
        {
            var trimmed = paragraph.Trim();
            if (trimmed.Length == 0)
            {
                continue;
            }

            if (trimmed.Length <= maxChars)
            {
                units.Add(trimmed);
            }
            else
            {
                units.AddRange(SplitLongParagraph(trimmed, maxChars));
            }
        }

        var chunks = new List<string>();
        var current = new StringBuilder();
        foreach (var unit in units)
        {
            if (current.Length > 0 && current.Length + 2 + unit.Length > maxChars)
            {
                chunks.Add(current.ToString());
                current.Clear();
            }

            if (current.Length > 0)
            {
                current.Append("\n\n");
            }

            current.Append(unit);
        }

        if (current.Length > 0)
        {
            chunks.Add(current.ToString());
        }

        return chunks;
    }

    private static IEnumerable<string> SplitLongParagraph(string paragraph, int maxChars)
    {
        var sentences = SentenceRegex()
            .Split(paragraph)
            .Where(sentence => !string.IsNullOrWhiteSpace(sentence))
            .Select(sentence => sentence.Trim());

        var current = new StringBuilder();
        foreach (var sentence in sentences)
        {
            foreach (var piece in HardSplit(sentence, maxChars))
            {
                if (current.Length > 0 && current.Length + 1 + piece.Length > maxChars)
                {
                    yield return current.ToString();
                    current.Clear();
                }

                if (current.Length > 0)
                {
                    current.Append(' ');
                }

                current.Append(piece);
            }
        }

        if (current.Length > 0)
        {
            yield return current.ToString();
        }
    }

    private static IEnumerable<string> HardSplit(string text, int maxChars)
    {
        var remaining = text.Trim();
        while (remaining.Length > maxChars)
        {
            var window = remaining[..maxChars];
            var cut = window.LastIndexOf(' ');
            if (cut <= 0)
            {
                cut = maxChars;
            }

            yield return remaining[..cut].TrimEnd();
            remaining = remaining[cut..].TrimStart();
        }

        if (remaining.Length > 0)
        {
            yield return remaining;
        }
    }

    private static string NextAnchor(string baseAnchor, HashSet<string> usedAnchors)
    {
        if (usedAnchors.Add(baseAnchor))
        {
            return baseAnchor;
        }

        for (var suffix = 2; ; suffix++)
        {
            var candidate = $"{baseAnchor}-{suffix}";
            if (usedAnchors.Add(candidate))
            {
                return candidate;
            }
        }
    }

    private static string Slugify(string heading)
    {
        var normalized = heading.Trim().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(normalized.Length);
        var hasPendingDash = false;

        foreach (var character in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            var lower = char.ToLowerInvariant(character);
            if (lower is >= 'a' and <= 'z' or >= '0' and <= '9')
            {
                if (hasPendingDash && builder.Length > 0)
                {
                    builder.Append('-');
                }

                hasPendingDash = false;
                builder.Append(lower);
            }
            else
            {
                hasPendingDash = true;
            }
        }

        return builder.ToString();
    }

    [GeneratedRegex(@"^(#{1,6})\s+(?<text>.+?)(?:\s+#+)?\s*$")]
    private static partial Regex HeadingRegex();

    [GeneratedRegex(@"\n\s*\n")]
    private static partial Regex BlankLineRegex();

    [GeneratedRegex(@"(?<=[.!?…])\s+")]
    private static partial Regex SentenceRegex();

    private sealed record Section(string Heading, string Content);
}
