namespace Apocrifo.Domain;

public sealed record CanonChunk(
    string Id,
    string Source,
    string Heading,
    string Content)
{
    public string Citation => $"canon:{Id}";
}
