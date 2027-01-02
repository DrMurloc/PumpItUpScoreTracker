using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.Services;
using ScoreTracker.Web.Services.Contracts;

namespace ScoreTracker.Web.Middleware;

public sealed class MixChangesAddressMiddleware(RequestDelegate next)
{
    public const string Address = "/MixChanges";

    public async Task InvokeAsync(HttpContext context, FeatureGate features, IUiSettingsAccessor settings)
    {
        context.Request.Path.StartsWithSegments(Address, out var rest);
        var pair = rest.Value?.Split('/', StringSplitOptions.RemoveEmptyEntries) ?? [];
        if (pair.Length is not (0 or 2) || !features.IsOn(FeatureToggle.EveryMix))
        {
            await next(context);
            return;
        }

        var mixes = pair.Length == 2 && ChartSlugs.TryParseMixSlug(pair[0], out var from) && ChartSlugs.TryParseMixSlug(pair[1], out var to) && from != to
            ? new MixAddress(to) { ComparedWith = from }
            : new MixAddress(await settings.GetSelectedMix(context.RequestAborted));
        context.Response.Headers.CacheControl = "no-store";
        context.Response.Redirect((mixes with { Show = MixChange.Uprated }).Written);
    }
}
