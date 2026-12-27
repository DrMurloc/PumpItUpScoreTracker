namespace ScoreTracker.Web.Components.Recaps.Year2026.Numbers;

public sealed record JudgmentsInNumbers(string Name, string From, IReadOnlyList<JudgmentOnALine> Judgments, LineOfNumbers Sum)
    : GroupOfNumbers("judged", Name)
{
    private const double NameAndCount = .695;

    protected override int Lines => Judgments.Count + 1;

    public override void TakeRoom(RoomForNumbers room)
    {
        foreach (var (name, count) in Judgments.Select(line => (line.Name, line.Count)).Append((Sum.Name, Sum.Number)))
            room.Take(NameAndCount, RoomForNumbers.WidthOf(name), RoomForNumbers.WidthOf(count));
    }
}

public sealed record JudgmentOnALine(string Name, string Count, string Share, int Weight);
