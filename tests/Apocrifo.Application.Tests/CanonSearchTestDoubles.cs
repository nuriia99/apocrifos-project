using Apocrifo.Application.Contracts;
using Apocrifo.Domain;
using Apocrifo.XCutting;

namespace Apocrifo.Application.Tests;

internal static class CanonSearchTestData
{
    public static CanonChunk Chunk(string id)
    {
        return new CanonChunk(id, "fuente", "Encabezado", "Contenido");
    }
}

internal sealed class FakeCanonEmbedder(ReadOnlyMemory<float> queryEmbedding, int dimensions = 3)
    : ICanonEmbedder
{
    public int Dimensions { get; } = dimensions;

    public List<string> Queries { get; } = [];

    public Task<ReadOnlyMemory<float>> EmbedDocumentAsync(
        string heading,
        string content,
        CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException();
    }

    public Task<ReadOnlyMemory<float>> EmbedQueryAsync(
        string query,
        CancellationToken cancellationToken = default)
    {
        Queries.Add(query);
        return Task.FromResult(queryEmbedding);
    }
}

internal sealed class FakeSearchStore : ICanonChunkSearchStore
{
    public CanonSearchCandidates Candidates { get; set; } =
        new CanonSearchCandidates([], []);

    public OperationResult<CanonSearchCandidates>? Failure { get; set; }

    public List<ReadOnlyMemory<float>> QueryEmbeddings { get; } = [];

    public List<string> Queries { get; } = [];

    public List<int> CandidateCounts { get; } = [];

    public Task<OperationResult<CanonSearchCandidates>> FindCandidatesAsync(
        ReadOnlyMemory<float> queryEmbedding,
        string query,
        int candidateCount,
        CancellationToken cancellationToken = default)
    {
        QueryEmbeddings.Add(queryEmbedding);
        Queries.Add(query);
        CandidateCounts.Add(candidateCount);
        return Task.FromResult(Failure ?? OperationResult<CanonSearchCandidates>.Success(Candidates));
    }
}
