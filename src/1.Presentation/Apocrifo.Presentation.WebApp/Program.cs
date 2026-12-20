using System.Net;

using Apocrifo.Presentation.WebApp.Components;
using Apocrifo.Presentation.WebApp.Services;

using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.Configure<GameApiOptions>(
    builder.Configuration.GetSection(GameApiOptions.SectionName));

builder.Services.AddScoped(serviceProvider =>
{
    var options = serviceProvider.GetRequiredService<IOptions<GameApiOptions>>().Value;
    if (string.IsNullOrWhiteSpace(options.BaseUrl))
    {
        throw new InvalidOperationException("Api:BaseUrl is required.");
    }

    var handler = new HttpClientHandler
    {
        CookieContainer = new CookieContainer()
    };

    return new HttpClient(handler)
    {
        BaseAddress = new Uri(options.BaseUrl, UriKind.Absolute)
    };
});
builder.Services.AddScoped<GameApiClient>();
builder.Services.AddScoped<GameSessionState>();
builder.Services.AddScoped<ChoiceDeckState>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
