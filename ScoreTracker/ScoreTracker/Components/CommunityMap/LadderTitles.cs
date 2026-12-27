using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.Domain.Records;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Components.CommunityMap;

public static class LadderTitles
{
    private static readonly IReadOnlyList<Phoenix2CoOpTitle> CoOp =
        Phoenix2TitleList.BuildList().OfType<Phoenix2CoOpTitle>().OrderBy(title => title.RequiredRating).ToArray();

    public static string? On(BoardKind kind, MixEnum mix, CommunityLeaderboardRecord row)
    {
        if (!mix.UsesPhoenix2Pumbility()) return null;
        return kind switch
        {
            BoardKind.Singles => Highest(mix, PumbilityPool.Singles, row.SinglesRating),
            BoardKind.Doubles => Highest(mix, PumbilityPool.Doubles, row.DoublesRating),
            BoardKind.CoOp => CoOp.LastOrDefault(title => title.RequiredRating <= row.CoOpRating)?.Name.ToString(),
            _ => GemOf(mix, row)
        };
    }

    public static string? GemOf(MixEnum mix, CommunityLeaderboardRecord row)
    {
        return mix.UsesPhoenix2Pumbility() && PumbilityLevelChange.LabelFor(Phoenix2PumbilityLevel.From(mix, row.SkillRating)) is { Length: > 0 } gem ? gem : null;
    }

    private static string? Highest(MixEnum mix, PumbilityPool pool, double rating)
    {
        return PumbilityLadders.For(mix, pool).LastOrDefault(title => title.CompletionRequired <= rating)?.Name.ToString();
    }
}
