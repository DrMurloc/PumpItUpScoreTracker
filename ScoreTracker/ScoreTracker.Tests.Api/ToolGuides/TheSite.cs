using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi;
using ScoreTracker.Web.Controllers;
using ScoreTracker.Web.Security;
using ScoreTracker.Web.Swagger;
using Swashbuckle.AspNetCore.Swagger;

namespace ScoreTracker.Tests.Api.ToolGuides;

internal static class TheSite
{
    private static readonly Lazy<WebApplication> App = new(() =>
    {
        var builder = WebApplication.CreateBuilder();
        builder.Services.AddControllers().AddApplicationPart(typeof(ToolGuideController).Assembly);
        builder.Services.AddSiteSchema();
        var app = builder.Build();
        app.MapControllers();
        return app;
    });

    public static async Task<OpenApiDocument> SchemaAsync()
    {
        using var scope = App.Value.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IAsyncSwaggerProvider>().GetSwaggerAsync("v1");
    }

    public static string[] AddressesAToolKeyOpens() => App.Value.Services.GetRequiredService<IActionDescriptorCollectionProvider>().ActionDescriptors.Items
        .Where(action => action.EndpointMetadata.OfType<ApiV2Attribute>().Any())
        .Select(action => "/" + string.Join('/', action.AttributeRouteInfo!.Template!.Split('/').Select(step => step.StartsWith('{') ? $"{step.Split(':')[0].TrimEnd('}')}}}" : step)))
        .Distinct().ToArray();
}
