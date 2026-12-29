using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Endpoints;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.StaticAssets;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using ScoreTracker.Components;
using ScoreTracker.Storybook;
using ScoreTracker.Storybook.Frame;
using ScoreTracker.Tests.E2E.Storybook.Lab;
using ScoreTracker.Tests.E2E.Storybook.Panel;
using ScoreTracker.Web;

namespace ScoreTracker.Tests.E2E.Storybook;

public static class StorybookHost
{
    private const string BuiltWith = "ScoreTracker.Web";
    private const string Assets = $"{BuiltWith}.staticwebassets.endpoints.json";

    private const int MoreThanTheTestsLeaveBehind = 10_000;

    private static readonly TimeSpan OutlastsABusyMachine = TimeSpan.FromMinutes(2);

    public static WebApplication Create()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            ApplicationName = BuiltWith, ContentRootPath = AppContext.BaseDirectory, EnvironmentName = "Storybook"
        });
        builder.WebHost.UseStaticWebAssets();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();
        builder.Services.AddRazorComponents().AddInteractiveServerComponents(kept => kept.DisconnectedCircuitMaxRetained = MoreThanTheTestsLeaveBehind)
            .AddHubOptions(line => (line.HandshakeTimeout, line.ClientTimeoutInterval) = (OutlastsABusyMachine, Window.LongerThanALookEverTakes));
        builder.Services.AddScoped<IStringLocalizer>(services => services.GetRequiredService<IStringLocalizer<App>>());
        builder.Services.AddScoped<Toasts>();
        builder.Services.AddMadeUpSite();

        var app = builder.Build();
        app.UseRequestLocalization("en-US");
        app.UseTheLanguageAskedFor();
        app.UseAntiforgery();
        app.Use(KeepsWhatItFetched);
        app.MapStaticAssets(Assets);
        app.MapMadeUpSite();
        app.MapRazorComponents<WhateverIsAsked>().AddInteractiveServerRenderMode().WithStaticAssets(Assets);
        app.MapFallback(() => Results.Text("Nobody made up this page.", statusCode: StatusCodes.Status404NotFound));
        return app;
    }

    private static Task KeepsWhatItFetched(HttpContext http, RequestDelegate next)
    {
        if (http.GetEndpoint()?.Metadata.GetMetadata<StaticAssetDescriptor>() != null) http.Response.OnStarting(() =>
        {
            http.Response.Headers.CacheControl = "max-age=86400, immutable";
            return Task.CompletedTask;
        });
        return next(http);
    }
}

internal sealed class WhateverIsAsked : ComponentBase
{
    [CascadingParameter]
    private HttpContext Http { get; set; } = null!;

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.OpenComponent(0, Http.GetEndpoint()!.Metadata.GetRequiredMetadata<ComponentTypeMetadata>().Type);
        builder.AddMultipleAttributes(1, Http.Request.RouteValues.Where(value => value.Key == nameof(LabPage.What))!);
        builder.CloseComponent();
    }
}

[Route("/Components")]
[Route("/Components/{Name}")]
public sealed class StorybookAlone : ComponentBase
{
    [CascadingParameter]
    private HttpContext Http { get; set; } = null!;

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        var story = Stories.Find(Http.GetRouteValue("Name") as string);
        builder.OpenComponent<StoryDocument>(0);
        builder.AddComponentParameter(1, nameof(StoryDocument.Story), story);
        builder.AddComponentParameter(2, nameof(StoryDocument.ChildContent), (RenderFragment)(page =>
        {
            page.OpenComponent<StoryFrame>(0);
            page.AddComponentParameter(1, nameof(StoryFrame.Story), story);
            page.CloseComponent();
        }));
        builder.CloseComponent();
    }
}
