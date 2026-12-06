namespace Apocrifo.Presentation.WebApp.Services;

public sealed class GameApiOptions
{
    public const string SectionName = "Api";

    public string BaseUrl { get; set; } = "http://localhost:5080";
}
