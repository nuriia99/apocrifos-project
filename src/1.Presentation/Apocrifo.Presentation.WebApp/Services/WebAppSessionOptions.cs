namespace Apocrifo.Presentation.WebApp.Services;

public sealed class WebAppSessionOptions
{
    public const string SectionName = "WebAppSession";

    public int LifetimeDays { get; set; } = 7;
}
