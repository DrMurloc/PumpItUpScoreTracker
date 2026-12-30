using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.JSInterop;
using ScoreTracker.Web.Services;

namespace ScoreTracker.Tests.E2E.Storybook.Site;

public sealed class Downloads : SitePart
{
    private static readonly Row[] Rows = [new("Odin", 987_654)];

    [Inject] private IJSRuntime Browser { get; set; } = null!;

    protected override void BuildRenderTree(RenderTreeBuilder builder) => builder.AddContent(0, All(Drawn, Press("Save it", () => CsvText.DownloadAsync(Browser, "scores.csv", Rows))));

    private sealed record Row(string Song, int Score);
}
