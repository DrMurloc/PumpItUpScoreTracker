using MediatR;
using Microsoft.Extensions.Localization;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Randomizer.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.Components.Pql;

namespace ScoreTracker.Web.Components.Randomizer;

public sealed record OpenedDraw(MixEnum Mix, Guid? UserId, LyingDraw Draw, FilterReadings Readings, IReadOnlyDictionary<Guid, Chart> Charts, DrawWords Words)
{
    public static async Task<OpenedDraw> OfAsync(OpeningDraw opening, Guid? userId, IMediator mediator, IStringLocalizer<App> words)
    {
        var (draw, mix) = (opening.Draw, opening.Draw.Mix);
        var filters = new PqlWords(words, mix);
        var readings = new FilterReadings(mediator, filters, mix, userId);
        await readings.OpenAsync();
        foreach (var bucket in draw.Plan.Buckets) await readings.ReadAsync(bucket.Filter);
        var charts = (await mediator.Send(new FindChartsQuery(mix, "", userId))).Charts!.ToDictionary(chart => chart.Id);
        var next = await mediator.Send(new GetNextDealQuery(draw));
        var first = draw.Plan.Buckets[0].Number;
        var lying = new LyingDraw(draw, next, first, 0) { Suggested = opening.IsSuggested ? [first] : [] }.With(draw, next);
        return new OpenedDraw(mix, userId, lying, readings, charts, new DrawWords(words, filters, readings, charts));
    }
}
