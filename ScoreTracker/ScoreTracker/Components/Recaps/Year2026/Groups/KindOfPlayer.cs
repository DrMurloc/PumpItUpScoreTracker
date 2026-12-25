using ScoreTracker.Recaps.Contracts;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Groups;

public sealed record KindOfPlayer(PlayerType2026? Type, KindOfYear2026? Year, bool IsYoursToo)
{
    public const string YouToo = "-too";

    public string Key => $"is-{Type?.ToString() ?? Year.ToString()}{(IsYoursToo ? YouToo : null)}";

    public static IEnumerable<KindOfPlayer> Of(RecapSummary summary, RecapSummary yours)
    {
        if (summary.Type is { } type) yield return new KindOfPlayer(type, null, type == yours.Type);
        if (summary.Year is { } year) yield return new KindOfPlayer(null, year, year == yours.Year);
    }
}
