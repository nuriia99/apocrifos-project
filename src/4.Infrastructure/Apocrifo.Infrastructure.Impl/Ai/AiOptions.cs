namespace Apocrifo.Infrastructure.Impl.Ai;

public sealed class AiOptions
{
    public const string SectionName = "Ai";

    public string Endpoint { get; set; } = "https://models.github.ai/inference";

    public string Model { get; set; } = "openai/gpt-4.1-mini";

    public string? ApiKey { get; set; }
}
