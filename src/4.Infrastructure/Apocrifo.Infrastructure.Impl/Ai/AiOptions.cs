namespace Apocrifo.Infrastructure.Impl.Ai;

public sealed class AiOptions
{
    public const string SectionName = "Ai";

    public string Endpoint { get; set; } = "https://generativelanguage.googleapis.com/v1beta/openai/";

    public string Model { get; set; } = "gemini-3.5-flash-lite";

    public string? ApiKey { get; set; }
}
