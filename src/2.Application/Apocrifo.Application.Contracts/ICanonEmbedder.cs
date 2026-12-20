namespace Apocrifo.Application.Contracts;

public interface ICanonEmbedder
{
    int Dimensions { get; }

    ReadOnlyMemory<float> Embed(string text);
}
