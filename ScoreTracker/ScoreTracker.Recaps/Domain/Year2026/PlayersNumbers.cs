using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal sealed class PlayersNumbers
{
    public PlayersNumbers(PlayersYear year, Others others, BestPasses everybodysOnPhoenix2)
    {
        Year = new TheirYear(year);
        IsCounted = others.Members.TryGetValue(year.Player.Id, out var member);
        if (member == null) return;

        AsAMember = new PlaysOfAMember(Year, member, everybodysOnPhoenix2);
        StandsOut = new WhereTheyStandOut(Year);
        WeeksInFirst = FirstPlaces.WeeksOf(year.Player);
        if (!member.PlaysPhoenix2) return;

        Shares = MostPeople.SharesOf(year);
        PoolPlays = PumbilityPool.PlaysOnceItIsFull(year.Phoenix2);
    }

    public TheirYear Year { get; }

    public bool IsCounted { get; }

    public PlaysOfAMember? AsAMember { get; }

    public WhereTheyStandOut? StandsOut { get; }

    public IReadOnlyList<(Guid ChartId, DateTimeOffset Week)> WeeksInFirst { get; } = [];

    public IReadOnlyDictionary<Badge2026, Share>? Shares { get; }

    public IReadOnlyList<PoolPlay>? PoolPlays { get; }
}
