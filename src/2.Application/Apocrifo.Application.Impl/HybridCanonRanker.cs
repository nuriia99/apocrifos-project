using System.Globalization;
using System.Text;

using Apocrifo.Application.Contracts;
using Apocrifo.Domain;

namespace Apocrifo.Application.Impl;

internal static class HybridCanonRanker
{
    internal const int RrfK = 60;
    internal const double TermOverlapWeight = 0.005;
    internal const double HeadingOverlapWeight = 0.003;

    private static readonly HashSet<string> StopWords = new(StringComparer.Ordinal)
    {
        "que", "con", "por", "para", "los", "las", "una", "uno", "unos", "unas",
        "del", "de", "la", "el", "en", "y", "o", "u", "a", "al", "se", "su", "sus",
        "lo", "como", "mas", "es", "son", "este", "esta", "estos", "estas", "eso",
        "esa", "mi", "mis", "tu", "tus", "no", "si", "ya", "muy"
    };

    public static IReadOnlyList<CanonSearchHit> Rank(
        string query,
        CanonSearchCandidates candidates,
        int maxResults)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxResults, 1);

        var entries = new Dictionary<string, CandidateEntry>(StringComparer.Ordinal);
        for (var index = 0; index < candidates.Vector.Count; index++)
        {
            var candidate = candidates.Vector[index];
            var entry = GetOrAdd(entries, candidate.Chunk);
            if (entry.VectorRank is null)
            {
                entry.VectorRank = index + 1;
                entry.VectorScore = candidate.Score;
            }
        }

        for (var index = 0; index < candidates.Lexical.Count; index++)
        {
            var candidate = candidates.Lexical[index];
            var entry = GetOrAdd(entries, candidate.Chunk);
            if (entry.LexicalRank is null)
            {
                entry.LexicalRank = index + 1;
                entry.LexicalScore = candidate.Score;
            }
        }

        var queryTerms = ExtractTerms(query);
        var hits = new List<CanonSearchHit>(entries.Count);
        foreach (var entry in entries.Values)
        {
            var rrf = (entry.VectorRank is { } vectorRank
                    ? 1d / (RrfK + vectorRank)
                    : 0d)
                + (entry.LexicalRank is { } lexicalRank
                    ? 1d / (RrfK + lexicalRank)
                    : 0d);

            var overlap = 0d;
            var headingOverlap = 0d;
            if (queryTerms.Count > 0)
            {
                var chunkTerms = ExtractTerms($"{entry.Chunk.Heading} {entry.Chunk.Content}");
                var headingTerms = ExtractTerms(entry.Chunk.Heading);
                overlap = (double)queryTerms.Count(chunkTerms.Contains) / queryTerms.Count;
                headingOverlap = (double)queryTerms.Count(headingTerms.Contains) / queryTerms.Count;
            }

            var score = rrf
                + TermOverlapWeight * overlap
                + HeadingOverlapWeight * headingOverlap;

            hits.Add(new CanonSearchHit(
                entry.Chunk,
                score,
                entry.VectorScore,
                entry.LexicalScore));
        }

        return hits
            .OrderByDescending(hit => hit.Score)
            .ThenByDescending(hit => hit.VectorScore)
            .ThenBy(hit => hit.Chunk.Id, StringComparer.Ordinal)
            .Take(maxResults)
            .ToList();
    }

    private static CandidateEntry GetOrAdd(
        Dictionary<string, CandidateEntry> entries,
        CanonChunk chunk)
    {
        if (!entries.TryGetValue(chunk.Id, out var entry))
        {
            entry = new CandidateEntry(chunk);
            entries.Add(chunk.Id, entry);
        }

        return entry;
    }

    private static HashSet<string> ExtractTerms(string text)
    {
        var normalized = text.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(normalized.Length);
        foreach (var character in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            builder.Append(char.IsLetterOrDigit(character)
                ? char.ToLowerInvariant(character)
                : ' ');
        }

        return builder
            .ToString()
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(term => term.Length >= 3 && !StopWords.Contains(term))
            .ToHashSet(StringComparer.Ordinal);
    }

    private sealed class CandidateEntry(CanonChunk chunk)
    {
        public CanonChunk Chunk { get; } = chunk;

        public int? VectorRank { get; set; }

        public double VectorScore { get; set; }

        public int? LexicalRank { get; set; }

        public double LexicalScore { get; set; }
    }
}
