using System.Globalization;
using System.Text;

using Apocrifo.Application.Contracts;
using Apocrifo.Domain;
using Apocrifo.XCutting;

using Npgsql;

using NpgsqlTypes;

namespace Apocrifo.Infrastructure.Impl.Canon;

public sealed class PgVectorCanonChunkSearchStore(NpgsqlDataSource dataSource) : ICanonChunkSearchStore
{
    public async Task<OperationResult<CanonSearchCandidates>> FindCandidatesAsync(
        ReadOnlyMemory<float> queryEmbedding,
        string query,
        int candidateCount,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(query);
        ArgumentOutOfRangeException.ThrowIfLessThan(candidateCount, 1);

        try
        {
            var vectorCandidates = await FindVectorCandidatesAsync(
                queryEmbedding,
                candidateCount,
                cancellationToken);
            var lexicalCandidates = await FindLexicalCandidatesAsync(
                query,
                candidateCount,
                cancellationToken);

            return OperationResult<CanonSearchCandidates>.Success(
                new CanonSearchCandidates(vectorCandidates, lexicalCandidates));
        }
        catch (Exception exception) when (exception is NpgsqlException or InvalidOperationException)
        {
            return OperationResult<CanonSearchCandidates>.Failure(
                ErrorCodes.CanonSearchFailed,
                $"The canon could not be searched: {exception.Message}");
        }
    }

    private async Task<IReadOnlyList<CanonSearchCandidate>> FindVectorCandidatesAsync(
        ReadOnlyMemory<float> queryEmbedding,
        int candidateCount,
        CancellationToken cancellationToken)
    {
        await using var command = dataSource.CreateCommand(
            """
            SELECT id, source, heading, content,
                   1 - (embedding <=> CAST(@embedding AS vector)) AS vector_score
            FROM canon_chunks
            ORDER BY embedding <=> CAST(@embedding AS vector)
            LIMIT @limit;
            """);
        command.Parameters.Add("embedding", NpgsqlDbType.Text).Value =
            ToVectorLiteral(queryEmbedding.Span);
        command.Parameters.AddWithValue("limit", candidateCount);

        return await ReadCandidatesAsync(command, cancellationToken);
    }

    private async Task<IReadOnlyList<CanonSearchCandidate>> FindLexicalCandidatesAsync(
        string query,
        int candidateCount,
        CancellationToken cancellationToken)
    {
        await using var command = dataSource.CreateCommand(
            """
            WITH search AS (
                SELECT to_tsquery(
                    'spanish',
                    replace(plainto_tsquery('spanish', @query)::text, ' & ', ' | ')) AS tsquery
            )
            SELECT id, source, heading, content,
                   ts_rank_cd(to_tsvector('spanish', content), search.tsquery)::double precision AS lexical_score
            FROM canon_chunks, search
            WHERE to_tsvector('spanish', content) @@ search.tsquery
            ORDER BY lexical_score DESC
            LIMIT @limit;
            """);
        command.Parameters.Add("query", NpgsqlDbType.Text).Value = query;
        command.Parameters.AddWithValue("limit", candidateCount);

        return await ReadCandidatesAsync(command, cancellationToken);
    }

    private static async Task<IReadOnlyList<CanonSearchCandidate>> ReadCandidatesAsync(
        NpgsqlCommand command,
        CancellationToken cancellationToken)
    {
        var candidates = new List<CanonSearchCandidate>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            var chunk = new CanonChunk(
                reader.GetString(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3));
            candidates.Add(new CanonSearchCandidate(chunk, reader.GetDouble(4)));
        }

        return candidates;
    }

    private static string ToVectorLiteral(ReadOnlySpan<float> values)
    {
        var builder = new StringBuilder(values.Length * 8 + 2);
        builder.Append('[');
        for (var index = 0; index < values.Length; index++)
        {
            if (index > 0)
            {
                builder.Append(',');
            }

            builder.Append(values[index].ToString("R", CultureInfo.InvariantCulture));
        }

        builder.Append(']');
        return builder.ToString();
    }
}
