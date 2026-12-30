using Bunit;
using Bunit.TestDoubles;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Services;

namespace ScoreTracker.Tests.Components;

internal static class PageBehindDetails
{
    private static readonly DateTimeOffset Today = new(2026, 7, 13, 0, 0, 0, TimeSpan.Zero);

    public static string[] Handed(this IRenderedFragment page) =>
        Given(page).Get(dialog => dialog.List)!().Select(each => each.Chart.Song.Name.ToString()).ToArray();

    public static Task SaveInDetailsAsync(this IRenderedFragment page, Chart chart, int score, PhoenixPlate? plate = null, bool isBroken = false, PeerStanding? standing = null) =>
        page.ScoredAsync(chart, new OwnBest(new RecordedPhoenixScore(chart.Id, score, plate, isBroken, Today), null), standing);

    public static Task ScoredAsync(this IRenderedFragment page, Chart chart, OwnBest best, PeerStanding? standing = null) =>
        page.InvokeAsync(() => Given(page).Get(dialog => dialog.OnScored).InvokeAsync(new ChartScored(chart.Id, Given(page).Get(dialog => dialog.Mix), best, standing)));

    public static Task ListedAsync(this IRenderedFragment page, Chart chart, ChartListType list, bool isOn) =>
        page.InvokeAsync(() => Given(page).Get(dialog => dialog.OnListed).InvokeAsync(new ChartListed(chart.Id, list, isOn)));

    public static Task CloseDetailsAsync(this IRenderedFragment page) =>
        page.InvokeAsync(() => Given(page).Get(dialog => dialog.VisibleChanged).InvokeAsync(false));

    private static CapturedParameterView<ChartDetailsDialog> Given(IRenderedFragment page) => page.FindComponent<Stub<ChartDetailsDialog>>().Instance.Parameters;
}
