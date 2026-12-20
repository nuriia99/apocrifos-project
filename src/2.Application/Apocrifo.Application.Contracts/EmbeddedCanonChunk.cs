using Apocrifo.Domain;

namespace Apocrifo.Application.Contracts;

public sealed record EmbeddedCanonChunk(
    CanonChunk Chunk,
    ReadOnlyMemory<float> Embedding);
