namespace Apocrifo.Application.Contracts;

public sealed class GameSessionOptions
{
    public const string SectionName = "Sessions";

    public int LifetimeDays { get; set; } = 7;

    public TimeSpan Lifetime => TimeSpan.FromDays(LifetimeDays);
}
