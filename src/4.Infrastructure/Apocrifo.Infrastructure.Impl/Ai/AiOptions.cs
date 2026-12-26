namespace Apocrifo.Infrastructure.Impl.Ai;

public sealed class AiOptions
{
    public const string SectionName = "Ai";

    public string? Endpoint { get; set; }

    public string? Model { get; set; }

    public string? ApiKey { get; set; }

    public decimal InputCostPerMillionTokens { get; set; }

    public decimal OutputCostPerMillionTokens { get; set; }

    public AiFallbackOptions? Fallback { get; set; }
}

public sealed class AiFallbackOptions
{
    public string? Endpoint { get; set; }

    public string? Model { get; set; }

    public string? ApiKey { get; set; }

    public decimal InputCostPerMillionTokens { get; set; }

    public decimal OutputCostPerMillionTokens { get; set; }
}
