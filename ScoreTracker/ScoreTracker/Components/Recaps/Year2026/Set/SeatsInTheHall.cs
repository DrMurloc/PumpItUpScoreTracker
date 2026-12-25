using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Web.Components.Recaps.Words;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Set;

public sealed class SeatsInTheHall
{
    public const int You = 0;

    private const double LettersOnATag = 1.75;
    private const double LongName = 7.4;

    private static readonly int[] FirstSeatOfARow = [0, 7, 11];

    private readonly double[] _tags;
    private int?[] _last = [];

    public SeatsInTheHall(IEnumerable<RecapPerson> youAndEverybodyKnown)
    {
        _tags = youAndEverybodyKnown.Select(person => WidthOfTheTag(person.Name)).ToArray();
    }

    public static double WidthOfTheTag(string name)
    {
        return TextFace.RoomFor(name) * LettersOnATag;
    }

    public IReadOnlyList<int> For(IReadOnlyList<int> closestFirst)
    {
        var seats = new int?[closestFirst.Count];
        if (closestFirst is [You, ..]) seats[0] = You;
        var standing = new List<(int Person, int Row)>();
        foreach (var (person, turn) in closestFirst.Select((person, turn) => (person, turn)).Where(one => one.person != You))
        {
            var before = Array.IndexOf(_last, person);
            if (before >= 0 && before < seats.Length && RowOf(before) == RowOf(turn) && seats[before] == null) seats[before] = person;
            else standing.Add((person, RowOf(turn)));
        }

        foreach (var (person, row) in standing) seats[Array.IndexOf(seats, null, FirstSeatOfARow[row])] = person;
        GiveLongNamesMoreRoom(seats);
        _last = seats;
        return seats.Select(person => person!.Value).ToArray();
    }

    private void GiveLongNamesMoreRoom(int?[] seats)
    {
        foreach (var roomy in new[] { 1, 2 })
        {
            if (seats.Length <= 3) return;

            var narrow = Enumerable.Range(3, Math.Min(4, seats.Length - 3)).MaxBy(seat => _tags[seats[seat]!.Value]);
            if (_tags[seats[narrow]!.Value] > LongName && _tags[seats[roomy]!.Value] < _tags[seats[narrow]!.Value])
                (seats[roomy], seats[narrow]) = (seats[narrow], seats[roomy]);
        }
    }

    private static int RowOf(int seat)
    {
        return seat < FirstSeatOfARow[1] ? 0 : seat < FirstSeatOfARow[2] ? 1 : 2;
    }
}
