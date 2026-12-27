namespace ScoreTracker.Web.Components.Recaps.Year2026.Numbers;

public sealed record MixesInNumbers(string Name, string Plays, string Steps, string PlayTime, IReadOnlyList<MixOnALine> Mixes, MixOnALine? Sum)
    : GroupOfNumbers("mixes", Name)
{
    private const double NameAndPlays = .4;
    private const double StepsAlone = .295;
    private const double TimeAlone = .305;

    protected override int Lines => Mixes.Count + (Sum == null ? 0 : 1);

    public override void TakeRoom(RoomForNumbers room)
    {
        foreach (var mix in Mixes.Concat(Sum == null ? [] : [Sum]))
        {
            room.Take(NameAndPlays, RoomForNumbers.WidthOf(mix.Name), RoomForNumbers.WidthOf(mix.Plays) - RoomForNumbers.Between);
            room.Take(StepsAlone, RoomForNumbers.WidthOf(mix.Steps));
            room.Take(TimeAlone, RoomForNumbers.WidthOf(mix.PlayTime?.Plain ?? string.Empty));
        }

        room.Take(NameAndPlays, RoomForNumbers.WidthOfTheName(Name), RoomForNumbers.WidthOfASmallHeading(Plays) - RoomForNumbers.Between);
        room.Take(StepsAlone, RoomForNumbers.WidthOfASmallHeading(Steps));
        room.Take(TimeAlone, RoomForNumbers.WidthOfASmallHeading(PlayTime));
    }
}

public sealed record MixOnALine(string Name, string Plays, string Steps, HoursAndMinutes? PlayTime);
