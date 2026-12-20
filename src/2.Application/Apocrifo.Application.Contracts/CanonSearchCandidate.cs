using Apocrifo.Domain;

namespace Apocrifo.Application.Contracts;

public sealed record CanonSearchCandidate(CanonChunk Chunk, double Score);
