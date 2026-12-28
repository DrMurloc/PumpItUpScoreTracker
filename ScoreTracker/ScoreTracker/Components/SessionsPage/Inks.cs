using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Components.SessionsPage;

internal static class Inks
{
    public const string Gold = "rarity-gold";
    public const string Hardmode = "hard-mark";

    public static string? Of(Ladder ladder) => ladder.Type is { } type ? Of(type) : ladder.Pool == PumbilityPool.Total ? Gold : null;

    public static string Of(ChartTypeCategory type) => type switch
    {
        ChartTypeCategory.Single => "type-singles",
        ChartTypeCategory.CoOp => "type-coop",
        _ => "type-doubles"
    };
}
