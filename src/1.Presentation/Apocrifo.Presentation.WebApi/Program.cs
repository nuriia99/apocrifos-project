using Apocrifo.Presentation.WebApi;
using Apocrifo.Presentation.WebApi.Extensions;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(options => options.AddServerHeader = false);
builder.Services.AddPresentation(builder.Configuration, builder.Environment);

var app = builder.Build();
app.UseApocrifoForwardedHeaders();
app.UseApocrifoSecurityHeaders();
app.UseRateLimiter();
app.MapPresentation();
app.Run();
