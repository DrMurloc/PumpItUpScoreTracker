using MediatR;
using ScoreTracker.Domain.Models;
using ScoreTracker.Identity.Contracts;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.Web.Services.Localization;

namespace ScoreTracker.Web.Components.Account.Settings;

public sealed record StandingMerge(AccountMergeRecord Record, User? Retired)
{
    public string Day => Record.PurgeAfter.LocalDateTime.ToString("d");

    public string LongDay => DayOf(Record.PurgeAfter);

    public static string DayOf(DateTimeOffset moment)
    {
        return LongDate.Of(DateOnly.FromDateTime(moment.LocalDateTime));
    }

    public static async Task<IReadOnlyList<StandingMerge>> OfAsync(Guid player, IMediator mediator)
    {
        var merges = await mediator.Send(new GetActiveAccountMergesQuery());
        return await Task.WhenAll(merges.Select(async merge =>
            new StandingMerge(merge, merge.SurvivorUserId == player ? await mediator.Send(new GetUserByIdQuery(merge.RetiredUserId)) : null)));
    }
}
