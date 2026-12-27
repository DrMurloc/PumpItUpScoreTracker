namespace ScoreTracker.Web.Components.Recaps.Year2026.Numbers;

public sealed record JudgmentsInNumbers(string Name, string From, IReadOnlyList<JudgmentOnALine> Judgments, JudgmentOnALine Sum)
    : GroupOfNumbers("judged", Name)
{
    private const double NameAndCount = .695;

    protected override int Lines => Judgments.Count + 1;

    public override void TakeRoom(RoomForNumbers room)
    {
        foreach (var line in Judgments.Append(Sum)) room.Take(NameAndCount, RoomForNumbers.WidthOf(line.Name), RoomForNumbers.WidthOf(line.Count));
    }
}

public sealed record JudgmentOnALine(string Name, string Count, string Share, int Long);
