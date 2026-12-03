using Apocrifo.Presentation.WebApi;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddPresentation(builder.Configuration, builder.Environment);

var app = builder.Build();
app.MapPresentation();
app.Run();
