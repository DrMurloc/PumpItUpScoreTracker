using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal sealed record WhatTheyHold(PlayerType2026? Type, KindOfYear2026 Year, IReadOnlySet<Badge2026> Badges,
    IReadOnlySet<Achievement2026> Achievements, bool IsOnPhoenix2, bool IsOnRise)
{
    public int Steps { get; init; }

    public static WhatTheyHold Of(TheirYear year, WhoTheyAre who, IEnumerable<Achievement2026> achievements)
    {
        return new WhatTheyHold(who.Type?.Type, who.What.Kind, Year2026.Badges.All.Keys.Where(year.Year.Holds).ToHashSet(),
            achievements.ToHashSet(), year.Year.Player.Scores.Mixes.ContainsKey(MixEnum.Phoenix2), year.ChartsOnRise > 0)
        {
            Steps = TheYearInNumbers.StepsOf(year.Year.Player)
        };
    }

    public static Holders Count(IReadOnlyCollection<WhatTheyHold> people)
    {
        return new Holders(people.Count(person => person.IsOnPhoenix2), people.Count(person => person.IsOnRise),
            Year2026.Badges.HoldersAmong(people.Select(person => person.Badges).ToArray()),
            Year2026.Achievements.HoldersAmong(people.Select(person => person.Achievements).ToArray()));
    }

    public bool CountsLike(WhatTheyHold? other)
    {
        return other != null && other.IsOnPhoenix2 == IsOnPhoenix2 && other.IsOnRise == IsOnRise
               && Badges.SetEquals(other.Badges) && Achievements.SetEquals(other.Achievements);
    }
}
