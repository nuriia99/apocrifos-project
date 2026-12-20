using Apocrifo.Application.Contracts;
using Apocrifo.Domain;
using Apocrifo.Infrastructure.Impl.Canon;

using FluentAssertions;

using Xunit;

namespace Apocrifo.Infrastructure.Tests;

public sealed class CanonChunkRecordTests
{
    [Fact]
    public void From_maps_the_chunk_and_embedding()
    {
        var updatedAt = new DateTimeOffset(2026, 12, 20, 18, 0, 0, TimeSpan.Zero);
        var chunk = new CanonChunk(
            "vespera#los-tachones",
            "vespera",
            "Los tachones",
            "Un tachón no es una mancha.");
        var embedding = new ReadOnlyMemory<float>([0.1f, 0.2f, 0.3f]);

        var record = CanonChunkRecord.From(
            new EmbeddedCanonChunk(chunk, embedding),
            updatedAt);

        record.Id.Should().Be("vespera#los-tachones");
        record.Source.Should().Be("vespera");
        record.Heading.Should().Be("Los tachones");
        record.Citation.Should().Be("canon:vespera#los-tachones");
        record.Content.Should().Be("Un tachón no es una mancha.");
        record.UpdatedAt.Should().Be(updatedAt);
        record.Embedding.ToArray().Should().Equal(0.1f, 0.2f, 0.3f);
    }
}
