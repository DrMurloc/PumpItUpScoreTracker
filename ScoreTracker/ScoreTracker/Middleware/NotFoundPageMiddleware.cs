using Microsoft.AspNetCore.Components.Endpoints;
using ScoreTracker.Web.Pages;

namespace ScoreTracker.Web.Middleware;

public sealed class NotFoundPageMiddleware(RequestDelegate next, EndpointDataSource endpoints)
{
    public async Task InvokeAsync(HttpContext context)
    {
        await next(context);
        var response = context.Response;
        if (response.StatusCode != StatusCodes.Status404NotFound || response.HasStarted
            || !string.IsNullOrEmpty(response.ContentType)) return;

        response.StatusCode = StatusCodes.Status200OK;
        context.Request.RouteValues.Clear();
        context.SetEndpoint(endpoints.Endpoints.First(IsForAddressesNoPageHas));
        await next(context);
    }

    private static bool IsForAddressesNoPageHas(Endpoint endpoint)
    {
        return endpoint.Metadata.GetMetadata<ComponentTypeMetadata>()?.Type == typeof(NotFoundCatchAll);
    }
}
