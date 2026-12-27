using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.Services;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.WeeklyChallenge.Contracts;

namespace ScoreTracker.WeeklyChallenge.Domain;

internal sealed class MonthlyStandings(MixEnum mix, IReadOnlyDictionary<Guid, Chart> charts, IReadOnlyCollection<WeeklyTournamentEntry> entries, int counts)
{
    private readonly ChallengeEntryPricing? _pumbility = mix.UsesLegacyScoring() ? null : new ChallengeEntryPricing(mix);

    public static IReadOnlyList<ChartType?> BoardsOf(MixEnum mix)
    {
        return [null, .. ChartTypeCategories.CategoriesFor(mix).Select(category => (ChartType?)category.TypeOn(mix))];
    }

    public IReadOnlyList<MonthlyStanding> On(ChartType? type)
    {
        return entries.Where(entry => charts.TryGetValue(entry.ChartId, out var chart) && (type == null ? chart.Type != ChartType.CoOp : chart.Type == type)).GroupBy(entry => entry.UserId)
            .Select(player =>
            {
                var counted = player.Select(entry => new MonthlyEntry(entry.ChartId, entry.Score, entry.Plate, entry.IsBroken, WorthOf(entry, type)))
                    .OrderByDescending(entry => entry.Points).ThenByDescending(entry => (int)entry.Score).Take(counts).ToArray();
                return new MonthlyStanding(player.Key, counted, counted.Sum(entry => entry.Points), player.Max(entry => entry.CompetitiveLevel));
            })
            .OrderByDescending(standing => standing.Total).ThenByDescending(standing => standing.Counted.Sum(entry => (long)(int)entry.Score)).ToArray();
    }

    private double WorthOf(WeeklyTournamentEntry entry, ChartType? type)
    {
        return type == ChartType.CoOp || _pumbility == null ? (int)entry.Score : _pumbility.ValueOf(charts[entry.ChartId], entry.Score, entry.Plate, entry.IsBroken);
    }
}

internal sealed record MonthlyStanding(Guid UserId, IReadOnlyList<MonthlyEntry> Counted, double Total, double CompetitiveLevel);
