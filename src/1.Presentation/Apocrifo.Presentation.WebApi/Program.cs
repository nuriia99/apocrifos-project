using Apocrifo.Infrastructure.Impl.HealthChecks;

using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

var builder = WebApplication.CreateBuilder(args);

const string ServiceName = "Apocrifo.Presentation.WebApi";

builder.Services.Configure<PostgresOptions>(options =>
    options.ConnectionString = builder.Configuration.GetConnectionString("Default"));

builder.Services.AddHealthChecks()
    .AddCheck<PostgresHealthCheck>("postgres", tags: ["db"]);

builder.Services.AddOpenTelemetry()
    .ConfigureResource(resource => resource.AddService(ServiceName))
    .WithTracing(tracing =>
    {
        tracing
            .AddAspNetCoreInstrumentation()
            .AddHttpClientInstrumentation();

        if (builder.Environment.IsDevelopment())
        {
            tracing.AddConsoleExporter();
        }
    })
    .WithMetrics(metrics =>
    {
        metrics.AddAspNetCoreInstrumentation();

        if (builder.Environment.IsDevelopment())
        {
            metrics.AddConsoleExporter();
        }
    });

var app = builder.Build();

app.MapGet("/", () => Results.Content(
    """
    <!doctype html>
    <html lang="es">
    <head>
      <meta charset="utf-8">
      <meta name="viewport" content="width=device-width, initial-scale=1">
      <title>Apócrifo</title>
    </head>
    <body>
      <main>
        <h1>Apócrifo</h1>
        <p>F0b: infraestructura local en marcha.</p>
        <p><a href="/health">Estado del servicio</a></p>
      </main>
    </body>
    </html>
    """,
    "text/html; charset=utf-8"));

app.MapHealthChecks("/health");

app.Run();
