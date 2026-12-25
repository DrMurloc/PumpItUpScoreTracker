using ScoreTracker.Recaps.Contracts;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal sealed class Compared
{
    public Compared(Everybody everybody, Others others, IReadOnlyCollection<PlayersNumbers> counted)
    {
        Others = others;
        Ranks = new BadgeRanks(counted.Where(person => person.Shares != null).Select(person => person.Year.Year));
        MostPeople = new MostPeople(counted.Select(person => person.Shares)
            .OfType<IReadOnlyDictionary<Badge2026, Share>>().ToArray());
        PumbilityHabit = new PumbilityHabit(counted.Select(person => person.PoolPlays).OfType<IReadOnlyList<PoolPlay>>());
        Kinds = new KindsOfYear(counted.Select(person => person.StandsOut!).ToArray());
        Groups = new Groups(counted.Select(person => person.AsAMember!).ToArray(), everybody);
    }

    public Others Others { get; }

    public BadgeRanks Ranks { get; }

    public MostPeople MostPeople { get; }

    public PumbilityHabit PumbilityHabit { get; }

    public KindsOfYear Kinds { get; }

    public Groups Groups { get; }

    public WhoTheyAre WhoIs(TheirYear year, RecapSummary? before)
    {
        var isByTheseRules = before?.Rules == RulesOf2026.Version;
        return new WhoTheyAre(
            Types.Of(year.Year, Ranks, PumbilityHabit, isByTheseRules && before!.Type is { } type
                ? new ChosenType(type, before.BehindTheType)
                : null),
            Kinds.Of(year, isByTheseRules ? before!.Year : null));
    }
}

internal sealed record WhoTheyAre(ChosenType? Type, WhatHappened What);
