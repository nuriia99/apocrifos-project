namespace Apocrifo.Application.Contracts;

public sealed class CanonSearchCacheOptions
{
    public const string SectionName = "CanonSearchCache";

    public int SizeLimit { get; set; } = 256;

    public TimeSpan Duration { get; set; } = TimeSpan.FromMinutes(5);
}
