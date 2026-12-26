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

        var entries = MergeCandidates(candidates);
        var queryTerms = ExtractTerms(query);

        return entries.Values
            .Select(entry => Score(entry, queryTerms))
            .OrderByDescending(hit => hit.Score)
            .ThenByDescending(hit => hit.VectorScore)
            .ThenBy(hit => hit.Chunk.Id, StringComparer.Ordinal)
            .Take(maxResults)
            .ToList();
    }

    private static Dictionary<string, CandidateEntry> MergeCandidates(
        CanonSearchCandidates candidates)
    {
        var entries = new Dictionary<string, CandidateEntry>(StringComparer.Ordinal);
        MergeRankedCandidates(entries, candidates.Vector, isVector: true);
        MergeRankedCandidates(entries, candidates.Lexical, isVector: false);
        return entries;
    }

    private static void MergeRankedCandidates(
        Dictionary<string, CandidateEntry> entries,
        IReadOnlyList<CanonSearchCandidate> candidates,
        bool isVector)
    {
        for (var index = 0; index < candidates.Count; index++)
        {
            var candidate = candidates[index];
            var entry = GetOrAdd(entries, candidate.Chunk);
            if (isVector)
            {
                if (entry.VectorRank is null)
                {
                    entry.VectorRank = index + 1;
                    entry.VectorScore = candidate.Score;
                }

                continue;
            }

            if (entry.LexicalRank is null)
            {
                entry.LexicalRank = index + 1;
                entry.LexicalScore = candidate.Score;
            }
        }
    }

    private static CanonSearchHit Score(
        CandidateEntry entry,
        IReadOnlySet<string> queryTerms)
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
            var denominator = (double)queryTerms.Count;
            overlap = CountMatches(
                $"{entry.Chunk.Heading} {entry.Chunk.Content}",
                queryTerms) / denominator;
            headingOverlap = CountMatches(entry.Chunk.Heading, queryTerms) / denominator;
        }

        var score = rrf
            + TermOverlapWeight * overlap
            + HeadingOverlapWeight * headingOverlap;

        return new CanonSearchHit(
            entry.Chunk,
            score,
            entry.VectorScore,
            entry.LexicalScore);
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
        return Tokenize(text)
            .Where(term => term.Length >= 3 && !StopWords.Contains(term))
            .ToHashSet(StringComparer.Ordinal);
    }

    private static int CountMatches(string text, IReadOnlySet<string> queryTerms)
    {
        var matches = new HashSet<string>(StringComparer.Ordinal);
        foreach (var term in Tokenize(text))
        {
            if (queryTerms.Contains(term))
            {
                matches.Add(term);
            }
        }

        return matches.Count;
    }

    private static IEnumerable<string> Tokenize(string text)
    {
        var normalized = text.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(normalized.Length);
        foreach (var character in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (char.IsLetterOrDigit(character))
            {
                builder.Append(char.ToLowerInvariant(character));
                continue;
            }

            if (builder.Length > 0)
            {
                yield return builder.ToString();
                builder.Clear();
            }
        }

        if (builder.Length > 0)
        {
            yield return builder.ToString();
        }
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
