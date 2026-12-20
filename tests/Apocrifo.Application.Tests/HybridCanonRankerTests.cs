using Apocrifo.Application.Contracts;
using Apocrifo.Application.Impl;
using Apocrifo.Domain;

using FluentAssertions;

using Xunit;

namespace Apocrifo.Application.Tests;

public sealed class HybridCanonRankerTests
{
    [Fact]
    public void Rank_prefers_chunks_found_by_both_searches()
    {
        var vector = new[]
        {
            Candidate("a", 0.9),
            Candidate("b", 0.8)
        };
        var lexical = new[]
        {
            Candidate("b", 0.5),
            Candidate("c", 0.4)
        };
        var candidates = new CanonSearchCandidates(vector, lexical);

        var hits = HybridCanonRanker.Rank("tachones", candidates, maxResults: 3);

        hits.Select(hit => hit.Chunk.Id).Should().Equal("b", "a", "c");
        hits[0].VectorScore.Should().Be(0.8);
        hits[0].LexicalScore.Should().Be(0.5);
        hits[0].Score.Should().BeGreaterThan(hits[1].Score);
    }

    [Fact]
    public void Rank_uses_term_and_heading_overlap_to_rerank_ties()
    {
        var vector = new[]
        {
            Candidate("sin-terminos", 0.9, "Otro", "Texto sin coincidencias"),
            Candidate("con-terminos", 0.9, "Los tachones", "Un tachón borra una parte del mundo"),
            Candidate("solo-encabezado", 0.9, "Tachones", "Texto distinto")
        };
        var candidates = new CanonSearchCandidates(vector, []);

        var hits = HybridCanonRanker.Rank("tachones mundo", candidates, maxResults: 3);

        hits.Select(hit => hit.Chunk.Id).Should().Equal(
            "con-terminos",
            "solo-encabezado",
            "sin-terminos");
        hits[0].Score.Should().BeGreaterThan(hits[1].Score);
        hits[1].Score.Should().BeGreaterThan(hits[2].Score);
    }

    [Fact]
    public void Rank_deduplicates_and_limits_results()
    {
        var shared = Candidate("shared", 0.8);
        var candidates = new CanonSearchCandidates(
            [shared, Candidate("second", 0.7)],
            [shared, Candidate("third", 0.6)]);

        var hits = HybridCanonRanker.Rank("tachones", candidates, maxResults: 2);

        hits.Should().HaveCount(2);
        hits.Select(hit => hit.Chunk.Id).Should().OnlyHaveUniqueItems();
        hits[0].Chunk.Id.Should().Be("shared");
    }

    [Fact]
    public void Rank_handles_an_empty_query_and_empty_lists()
    {
        var candidates = new CanonSearchCandidates([Candidate("a", 0.5)], []);

        var hits = HybridCanonRanker.Rank("de la", candidates, maxResults: 5);

        hits.Should().ContainSingle();
        hits[0].Chunk.Id.Should().Be("a");
    }

    [Fact]
    public void Rank_requires_a_positive_result_count()
    {
        var action = () => HybridCanonRanker.Rank(
            "tachones",
            new CanonSearchCandidates([], []),
            maxResults: 0);

        action.Should().Throw<ArgumentOutOfRangeException>();
    }

    private static CanonSearchCandidate Candidate(
        string id,
        double score,
        string heading = "Encabezado",
        string content = "Contenido")
    {
        return new CanonSearchCandidate(
            new CanonChunk(id, "fuente", heading, content),
            score);
    }
}
