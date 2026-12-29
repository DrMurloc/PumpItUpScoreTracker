using MediatR;
using ScoreTracker.Randomizer.Contracts;
using ScoreTracker.Randomizer.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Components.Randomizer;

public sealed record TournamentPreset(string Name, MixEnum Mix, DrawPlan? Plan, NextDeal? Next, FilterReadings Readings, DrawWords Words)
{
    public bool Waits => Plan == null;

    public bool Draws => Next?.Comes > 0;

    public string? WhatIsMissing => Plan == null || Next == null ? null : WhatIsMissingIn(Plan, Next, Words);

    public static string? WhatIsMissingIn(DrawPlan plan, NextDeal next, DrawWords words)
    {
        return plan.Buckets.Zip(next.Buckets).Where(one => one.Second is { Missing: > 0, Mistake: null }).Select(one => words.WhatIsMissing(one.First, one.Second)).FirstOrDefault();
    }

    public bool Named(DrawDto match) => match.Name?.StartsWith(NamesOfDraws.NumberedFor(Name), StringComparison.OrdinalIgnoreCase) == true;

    public bool IsCalled(string? name) => string.Equals(Name, name?.Trim(), StringComparison.OrdinalIgnoreCase);

    public static IReadOnlyList<TournamentPreset> InTheOrderOfPlay(IEnumerable<TournamentPreset> presets, string[] rounds)
    {
        var all = new List<TournamentPreset>();
        foreach (var preset in presets)
        {
            var round = PlaceOf(preset);
            var later = round < 0 ? -1 : all.FindIndex(other => PlaceOf(other) > round);
            all.Insert(later < 0 ? all.Count : later, preset);
        }

        return all;

        int PlaceOf(TournamentPreset preset) => Array.FindIndex(rounds, preset.IsCalled);
    }
}
