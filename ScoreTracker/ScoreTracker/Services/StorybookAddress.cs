using Microsoft.AspNetCore.Components.Endpoints;
using ScoreTracker.Domain.Models;
using ScoreTracker.Storybook;

namespace ScoreTracker.Web.Services;

public sealed class StorybookAddress(FeatureGate features)
{
    public Story? StoryAt(HttpContext http)
    {
        var page = http.GetEndpoint()?.Metadata.GetMetadata<ComponentTypeMetadata>()?.Type;
        return page == typeof(Pages.Components) && features.IsOn(FeatureToggle.ComponentLibrary)
            ? Stories.Find(http.GetRouteValue(nameof(Pages.Components.Name)) as string)
            : null;
    }
}
