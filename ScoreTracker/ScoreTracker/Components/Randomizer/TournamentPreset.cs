using MediatR;
using ScoreTracker.Randomizer.Contracts;
using ScoreTracker.Randomizer.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Components.Randomizer;

public sealed record TournamentPreset(string Name, MixEnum Mix, DrawPlan Plan, NextDeal Next, FilterReadings Readings, DrawWords Words)
{
    public bool Draws => Next.Comes > 0;

    public string? WhatIsMissing => WhatIsMissingIn(Plan, Next, Words);

    public static string? WhatIsMissingIn(DrawPlan plan, NextDeal next, DrawWords words)
    {
        return plan.Buckets.Zip(next.Buckets).Where(one => one.Second is { Missing: > 0, Mistake: null }).Select(one => words.WhatIsMissing(one.First, one.Second)).FirstOrDefault();
    }

    public bool Named(DrawDto match) => match.Name?.StartsWith(NamesOfDraws.NumberedFor(Name), StringComparison.OrdinalIgnoreCase) == true;
}
