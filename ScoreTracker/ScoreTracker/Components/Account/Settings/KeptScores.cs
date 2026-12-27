using MediatR;
using ScoreTracker.Domain.Models.Titles;
using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Components.Account.Settings;

public sealed record EarnedOnAMix(double Pumbility, string? Title, int FolderLamps)
{
    public static readonly EarnedOnAMix Nothing = new(0, null, 0);
}

public sealed record KeptScores(IReadOnlyList<MixScoreCount> EveryMix, IReadOnlyList<BrokenRecordCount> EveryBroken, IReadOnlyDictionary<MixEnum, EarnedOnAMix> Earned)
{
    public IReadOnlyList<MixScoreCount> Mixes { get; } = EveryMix.Where(mix => mix.ScoreCount > 0).OrderByDescending(mix => mix.ScoreCount).ToArray();

    public IReadOnlyList<BrokenRecordCount> Broken { get; } = EveryBroken.Where(mix => mix.Count > 0).ToArray();

    public static async Task<KeptScores> ReadAsync(Guid player, IMediator mediator)
    {
        var kept = await CountAsync(player, new Dictionary<MixEnum, EarnedOnAMix>(), mediator);
        var mixes = kept.Mixes.Select(mix => mix.Mix).Where(mix => mix.HasPumbility()).ToArray();
        var earned = await Task.WhenAll(mixes.Select(mix => EarnedOnAsync(mix, player, mediator)));
        return kept with { Earned = mixes.Zip(earned).ToDictionary(mix => mix.First, mix => mix.Second) };
    }

    public Task<KeptScores> CountAgainAsync(Guid player, IMediator mediator)
    {
        return CountAsync(player, Earned, mediator);
    }

    private static async Task<KeptScores> CountAsync(Guid player, IReadOnlyDictionary<MixEnum, EarnedOnAMix> earned, IMediator mediator)
    {
        var broken = mediator.Send(new GetBrokenRecordCountsQuery(player));
        return new KeptScores(await mediator.Send(new GetMixesWithScoresQuery(player)), await broken, earned);
    }

    private static async Task<EarnedOnAMix> EarnedOnAsync(MixEnum mix, Guid player, IMediator mediator)
    {
        var folders = mediator.Send(new GetPlayerFolderLevelsQuery(player, mix));
        var pumbility = (await mediator.Send(new GetPlayerStatsQuery(player, mix))).SkillRating;
        var title = mix.UsesPhoenix2Pumbility()
            ? PumbilityLevelChange.LabelFor(Phoenix2PumbilityLevel.From(mix, pumbility))
            : (await mediator.Send(new GetTitleProgressQuery(mix))).Where(title => title.IsComplete).Select(title => title.Title).HighestDifficultyTitle()?.Name.ToString();
        return new EarnedOnAMix(pumbility, title, (await folders).Count(folder => folder.IsLamped));
    }
}
