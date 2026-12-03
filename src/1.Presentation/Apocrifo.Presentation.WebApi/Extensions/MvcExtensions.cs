using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Apocrifo.Presentation.WebApi.Extensions;

public static class MvcExtensions
{
    public static IServiceCollection AddPresentationMvc(this IServiceCollection services)
    {
        services.AddControllersWithViews();
        return services;
    }

    public static IEndpointRouteBuilder MapPresentationControllers(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapControllers();
        return endpoints;
    }
}
