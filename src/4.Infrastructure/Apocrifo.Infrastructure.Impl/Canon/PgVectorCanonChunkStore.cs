using Apocrifo.Application.Contracts;
using Apocrifo.Domain;
using Apocrifo.XCutting;

using Microsoft.Extensions.VectorData;

using Npgsql;

namespace Apocrifo.Infrastructure.Impl.Canon;

public sealed class PgVectorCanonChunkStore(
    VectorStore vectorStore,
    NpgsqlDataSource dataSource,
    TimeProvider timeProvider) : ICanonChunkStore
{
    private const string CollectionName = "canon_chunks";

    public async Task<OperationResult> ReplaceAsync(
        IReadOnlyList<EmbeddedCanonChunk> chunks,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(chunks);

        try
        {
            var collection = vectorStore.GetCollection<string, CanonChunkRecord>(CollectionName);
            await collection.EnsureCollectionExistsAsync(cancellationToken);
            await EnsureSearchIndexAsync(cancellationToken);

            var updatedAt = timeProvider.GetUtcNow();
            var ids = chunks
                .Select(chunk => chunk.Chunk.Id)
                .ToHashSet(StringComparer.Ordinal);
            var records = chunks
                .Select(chunk => CanonChunkRecord.From(chunk, updatedAt))
                .ToList();

            if (records.Count > 0)
            {
                await collection.UpsertAsync(records, cancellationToken);
            }

            var staleIds = new List<string>();
            await foreach (var existing in collection.GetAsync(
                record => record.Id != string.Empty,
                int.MaxValue,
                cancellationToken: cancellationToken))
            {
                if (!ids.Contains(existing.Id))
                {
                    staleIds.Add(existing.Id);
                }
            }

            if (staleIds.Count > 0)
            {
                await collection.DeleteAsync(staleIds, cancellationToken);
            }

            return OperationResult.Success();
        }
        catch (Exception exception) when (exception is NpgsqlException or InvalidOperationException)
        {
            return OperationResult.Failure(
                ErrorCodes.CanonIndexFailed,
                $"The canon index could not be updated: {exception.Message}");
        }
    }

    private async Task EnsureSearchIndexAsync(CancellationToken cancellationToken)
    {
        await using var command = dataSource.CreateCommand(
            """
            DROP INDEX IF EXISTS canon_chunks_content_index;
            CREATE INDEX IF NOT EXISTS ix_canon_chunks_content_spanish
                ON canon_chunks USING gin (to_tsvector('spanish', content));
            """);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
