using MediatR;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Components;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using PeerStanding = ScoreTracker.Domain.Models.PeerStanding;

namespace ScoreTracker.Web.Components.Account.Settings;

public sealed record ScoreShown(Chart Chart, PhoenixScore Score, PhoenixPlate? Plate, PeerStanding? Standing = null, BubbleGlow Glow = BubbleGlow.None)
{
    private static readonly Example[] Five =
    {
        new(ChartTypeCategory.Single, 20, 1_000_000, PhoenixPlate.PerfectGame, 1, 51),
        new(ChartTypeCategory.Single, 22, 986_593, PhoenixPlate.MarvelousGame, 6, 47, BubbleGlow.Rare),
        new(ChartTypeCategory.Single, 21, 989_982, PhoenixPlate.MarvelousGame, 12, 49),
        new(ChartTypeCategory.Double, 23, 971_066, PhoenixPlate.MarvelousGame, 16, 49, BubbleGlow.Held),
        new(ChartTypeCategory.Double, 23, 945_672, PhoenixPlate.FairGame, 26, 44)
    };

    private static readonly Example[] One = { new(ChartTypeCategory.Double, 23, 982_276, PhoenixPlate.TalentedGame, 7, 40) };

    private static readonly Example[] OfASession =
    {
        new(ChartTypeCategory.Double, 23, 982_276, PhoenixPlate.TalentedGame, 7, 40),
        new(ChartTypeCategory.Double, 22, 985_045, PhoenixPlate.MarvelousGame, 9, 45),
        new(ChartTypeCategory.Double, 21, 975_520, PhoenixPlate.TalentedGame, 18, 51)
    };

    public static MixEnum MixFor(MixEnum inView) => inView.UsesLegacyScoring() ? MixEnum.Phoenix2 : inView;

    public static Task<IReadOnlyList<ScoreShown>> FiveExamplesAsync(MixEnum mix, IMediator mediator) => FromTheCatalogAsync(Five, mix, mediator);

    public static Task<IReadOnlyList<ScoreShown>> ASessionsExamplesAsync(MixEnum mix, IMediator mediator) => FromTheCatalogAsync(OfASession, mix, mediator);

    public static async Task<ScoreShown?> OneExampleAsync(MixEnum mix, IMediator mediator) => (await FromTheCatalogAsync(One, mix, mediator)).FirstOrDefault();

    private static async Task<IReadOnlyList<ScoreShown>> FromTheCatalogAsync(IEnumerable<Example> examples, MixEnum mix, IMediator mediator)
    {
        var charts = (await mediator.Send(new GetChartsQuery(mix))).OrderBy(chart => chart.Song.Name.ToString()).ToList();
        var shown = new List<ScoreShown>();
        foreach (var example in examples)
        {
            var chart = charts.Where(chart => chart.Type == example.Type.TypeOn(mix)).MinBy(chart => Math.Abs(chart.Level - example.Level));
            if (chart == null) continue;
            charts.Remove(chart);
            shown.Add(new ScoreShown(chart, example.Score, example.Plate,
                new PeerStanding(example.Of - 1, example.Of - 1, example.Place - 1, 0, 0, Array.Empty<PeerStandingSource>(), null), example.Glow));
        }

        return shown;
    }

    private sealed record Example(ChartTypeCategory Type, int Level, int Score, PhoenixPlate Plate, int Place, int Of, BubbleGlow Glow = BubbleGlow.None);
}
