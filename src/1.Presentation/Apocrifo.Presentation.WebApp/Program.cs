using System.Net;

using Apocrifo.Presentation.WebApp.Components;
using Apocrifo.Presentation.WebApp.Extensions;
using Apocrifo.Presentation.WebApp.Services;

using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.Configure<GameApiOptions>(
    builder.Configuration.GetSection(GameApiOptions.SectionName));
builder.Services.Configure<WebAppSessionOptions>(
    builder.Configuration.GetSection(WebAppSessionOptions.SectionName));
builder.Services.AddControllersWithViews();
builder.Services.AddHttpContextAccessor();
builder.Services.AddAntiforgery(options =>
{
    options.Cookie.Name = "apocrifo.webapp.antiforgery";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
});
builder.Services.AddScoped<GameApiCookieJar>();

builder.Services.AddScoped(serviceProvider =>
{
    var options = serviceProvider.GetRequiredService<IOptions<GameApiOptions>>().Value;
    if (string.IsNullOrWhiteSpace(options.BaseUrl))
    {
        throw new InvalidOperationException("Api:BaseUrl is required.");
    }

    var cookies = serviceProvider.GetRequiredService<GameApiCookieJar>();
    var handler = new HttpClientHandler
    {
        CookieContainer = cookies.Container
    };

    return new HttpClient(handler)
    {
        BaseAddress = new Uri(options.BaseUrl, UriKind.Absolute)
    };
});
builder.Services.AddScoped<GameApiClient>();
builder.Services.AddScoped<GameSessionState>();
builder.Services.AddScoped<ChoiceDeckState>();
builder.Services.AddApocrifoForwardedHeaders();
builder.Services.AddApocrifoRateLimiting();

var app = builder.Build();

app.UseApocrifoForwardedHeaders();
app.UseApocrifoSecurityHeaders();
app.UseRateLimiter();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseAntiforgery();

app.MapControllers();
app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
