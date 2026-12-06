using Apocrifo.Presentation.WebApi.Filters;

using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Apocrifo.Presentation.WebApi.Extensions;

public static class MvcExtensions
{
    public static IServiceCollection AddPresentationMvc(this IServiceCollection services)
    {
        services.AddControllersWithViews(options =>
            options.Filters.Add<OperationResultFilter>());

        services.AddAntiforgery(options =>
        {
            options.HeaderName = "X-CSRF-TOKEN";
            options.Cookie.Name = "apocrifo.antiforgery";
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        });

        return services;
    }

    public static IEndpointRouteBuilder MapPresentationControllers(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapControllers();
        return endpoints;
    }
}
