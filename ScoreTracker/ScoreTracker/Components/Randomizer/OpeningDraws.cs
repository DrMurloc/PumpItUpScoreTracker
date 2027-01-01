using System.Text.Json;
using MediatR;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Randomizer.Contracts;
using ScoreTracker.Randomizer.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Components.Randomizer;

public sealed class OpeningDraws(IMediator mediator, MixEnum mix, Guid? userId)
{
    private const int CardsOfAFirstVisit = 3;
    private const int MostLevels = 4;

    private static readonly int[] LevelsOfAFirstVisit = [15, 16, 17, 18];

    public async Task<OpeningDraw> OfAsync(string address, DrawDto? kept, string? remembered, JsonSerializerOptions json)
    {
        if (DrawLink.Read(address, mix) is { } linked && await ReadAsync(linked.Draw) is { } sent)
            return new OpeningDraw(linked.HasItsCards ? sent : await mediator.Send(new DealDrawQuery(sent)), CameByLink: true);

        var settings = RememberedSettings.Read(remembered, json) is { } config && config.Mix == mix ? config.Settings : null;
        if (kept?.Mix == mix)
            return new OpeningDraw(OpenDraw.From(kept.Plan == null
                ? await mediator.Send(new GetDrawWithPlanQuery(kept, settings))
                : kept), IsKept: true);

        var plan = settings == null
            ? await PlanOfAFirstVisitAsync()
            : await mediator.Send(new GetPlanFromSettingsQuery(settings));
        return new OpeningDraw(await mediator.Send(new DealDrawQuery(new OpenDraw(mix, plan, []))), IsSuggested: settings == null);
    }

    public async Task<OpeningDraw> OfANewMatchAsync()
    {
        return new OpeningDraw(new OpenDraw(mix, await PlanOfAFirstVisitAsync(), []), IsSuggested: true);
    }

    public async Task<OpeningDraw> OfAPresetAsync(DrawPlan? plan)
    {
        var draw = new OpenDraw(mix, plan ?? await PlanOfAFirstVisitAsync(), []);
        return new OpeningDraw(await mediator.Send(new DealDrawQuery(draw)), IsSuggested: plan == null);
    }

    private async Task<DrawPlan> PlanOfAFirstVisitAsync()
    {
        var all = await mediator.Send(new GetPqlHelpQuery(mix, userId, ""));
        var singles = all.Levels.Where(level => level.Level.Side == ChartTypeCategory.Single && level.Charts > 0)
            .Select(level => level.Level).OrderBy(level => level.Number).ToArray();
        var usual = singles.Where(level => LevelsOfAFirstVisit.Contains(level.Number)).ToArray();
        var levels = usual.Length > 0 ? usual : singles.TakeLast(MostLevels).ToArray();
        var asked = await mediator.Send(new GetPqlHelpQuery(mix, userId, "") { Levels = levels });
        return DrawPlan.From([DrawBucket.From(1, CardsOfAFirstVisit, asked.Text)]);
    }

    private async Task<OpenDraw?> ReadAsync(OpenDraw draw)
    {
        var plan = draw.Plan;
        foreach (var bucket in draw.Plan.Buckets)
        {
            var found = await mediator.Send(new FindChartsQuery(mix, bucket.Filter, userId) { NeedsThePlayer = true });
            if (found.Charts == null) return null;
            plan = plan.With(bucket.Asking(found.Filter!, found.Levels!));
        }

        var charts = (await mediator.Send(new FindChartsQuery(mix, "", userId))).Charts!.Select(chart => chart.Id).ToHashSet();
        return draw with
        {
            Plan = plan,
            Cards = draw.Cards.Where(card => charts.Contains(card.ChartId))
                .Select(card => card with { From = plan.Find(card.Bucket) }).ToArray()
        };
    }
}

public sealed record RememberedSettings(RandomSettings Settings, MixEnum Mix)
{
    public const string Key = "ChartRandomizer__Config";

    public static RememberedSettings? Read(string? saved, JsonSerializerOptions json)
    {
        try
        {
            return saved == null ? null : JsonSerializer.Deserialize<AsSaved>(saved, json) is { Settings: { } settings } config
                ? new RememberedSettings(settings, config.Mix)
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private sealed class AsSaved
    {
        public RandomSettings Settings { get; set; } = new();
        public MixEnum Mix { get; set; } = MixEnum.Phoenix;
    }
}
