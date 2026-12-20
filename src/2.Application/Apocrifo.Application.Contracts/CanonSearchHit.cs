using Apocrifo.Domain;

namespace Apocrifo.Application.Contracts;

public sealed record CanonSearchHit(
    CanonChunk Chunk,
    double Score,
    double VectorScore,
    double LexicalScore);
