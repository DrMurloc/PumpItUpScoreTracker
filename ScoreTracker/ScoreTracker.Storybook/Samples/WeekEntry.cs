using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Storybook.Examples.Time;

namespace ScoreTracker.Storybook;

public sealed record WeekEntry(PlayerCard Player, ScoreEntry Score, double HoursAgo) : BoardEntry(Player, MixEnum.Phoenix2)
{
    public DateTimeOffset At => Moments.Now.AddHours(-HoursAgo);
}

public sealed record MonthEntry(PlayerCard Player, double Level, int Points) : BoardEntry(Player, MixEnum.Phoenix2);
