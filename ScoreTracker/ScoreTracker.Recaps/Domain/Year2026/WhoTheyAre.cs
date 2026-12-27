using ScoreTracker.Recaps.Contracts;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal sealed record WhoTheyAre(ChosenType? Type, WhatHappened What)
{
    public static WhoTheyAre Of(TheirYear year, RecapSummary? before)
    {
        var crowd = year.Year.Crowd;
        var isByTheseRules = before?.Rules == RulesOf2026.Version;
        return new WhoTheyAre(
            Types.Of(year.Year, crowd.Ranks, crowd.PumbilityHabit, isByTheseRules && before!.Type is { } type
                ? new ChosenType(type, before.BehindTheType)
                : null),
            crowd.Kinds.Of(year, isByTheseRules ? before!.Year : null));
    }
}
