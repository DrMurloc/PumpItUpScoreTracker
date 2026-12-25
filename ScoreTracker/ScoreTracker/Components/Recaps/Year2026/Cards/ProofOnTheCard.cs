using Microsoft.Extensions.Localization;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Web.Components.Recaps.Parts;
using ScoreTracker.Web.Components.Recaps.Words;
using ScoreTracker.Web.Components.Recaps.Year2026.Words;
using Chart = ScoreTracker.SharedKernel.Models.Chart;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Cards;

public sealed record ProofOnTheCard(string Kind, Sentence Name, IReadOnlyList<Sentence> Line)
{
    public Badge2026? Badge { get; private init; }

    public Sign? Sign { get; private init; }

    public Chart? Chart { get; private init; }

    public int? Count { get; private init; }

    public static ProofOnTheCard? Of(Proof proof, IStringLocalizer<App> L, OpenedRecap recap)
    {
        return proof switch
        {
            BadgeProof badge => With("bd", (L.NameOf(badge.Badge, recap.Player), L.LineOf(badge, recap))) is { } told
                ? told with { Badge = badge.Badge }
                : null,
            AchievementProof achievement => With("sg", (new Sentence(L.NameOf(achievement.Achievement())), L.LineOf(achievement, recap))) is { } told
                ? told with { Sign = Signs.Of(achievement) }
                : null,
            PlainProof plain => ChartOf(plain, recap) is { } chart
                ? With("sp", L.WordsOf(plain, recap)) is { } told ? told with { Chart = chart } : null
                : With("ct", L.WordsOf(plain, recap)) is { } counted ? counted with { Count = CountOf(plain) } : null,
            _ => null
        };
    }

    private static ProofOnTheCard? With(string kind, (Sentence Name, IReadOnlyList<Sentence>? Line) words)
    {
        return words.Line == null ? null : new ProofOnTheCard(kind, words.Name, words.Line);
    }

    private static Chart? ChartOf(PlainProof proof, OpenedRecap recap)
    {
        return proof switch
        {
            PlainProof.PlaceInTheWorld p => recap.ChartOn(p.Mix, p.ChartId),
            PlainProof.HardestPass p => recap.ChartOn(p.Mix, p.ChartId),
            PlainProof.BestScore p => recap.ChartOn(p.Mix, p.ChartId),
            PlainProof.AheadOf p => recap.ChartOn(p.Mix, p.ChartId),
            PlainProof.PerfectGame p => recap.ChartOn(p.Mix, p.ChartId),
            _ => null
        };
    }

    private static int? CountOf(PlainProof proof)
    {
        return proof switch
        {
            PlainProof.PerfectGames p => p.Charts,
            PlainProof.TopScoresOnRise p => p.Charts,
            PlainProof.ChartsPassed p => p.Charts,
            PlainProof.ChartsPassedOnPhoenix p => p.Charts,
            _ => null
        };
    }
}
