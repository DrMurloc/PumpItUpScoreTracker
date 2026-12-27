using MediatR;
using ScoreTracker.Components;
using ScoreTracker.Domain.Models;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Components.Account.Settings;

public sealed record AccountInAMerge(User User, IReadOnlyList<SignInWay> Ways, IReadOnlyDictionary<MixEnum, int> Kept, RecordDates? Dates, int TotalRating)
{
    public string Name => NameOf(User);

    public int Records => Kept.Values.Sum();

    public static string NameOf(User user)
    {
        return user.GameTag?.ToString() ?? user.Name.ToString();
    }

    public static async Task<AccountInAMerge> ReadAsync(User user, IReadOnlyList<SignInWay> ways, IMediator mediator)
    {
        var keptRead = mediator.Send(new GetMixesWithScoresQuery(user.Id));
        var datesRead = mediator.Send(new GetRecordDatesQuery(user.Id));
        var statsRead = mediator.Send(new GetPlayerStatsQuery(user.Id));
        return new AccountInAMerge(user, ways, (await keptRead).Where(mix => mix.ScoreCount > 0).ToDictionary(mix => mix.Mix, mix => mix.ScoreCount), await datesRead, (await statsRead).TotalRating);
    }

    public static IReadOnlyList<MixEnum> MixesOf(params AccountInAMerge[] accounts)
    {
        return accounts.SelectMany(account => account.Kept.Keys).Distinct().OrderByDescending(mix => mix.DisplayOrder()).ToArray();
    }
}
