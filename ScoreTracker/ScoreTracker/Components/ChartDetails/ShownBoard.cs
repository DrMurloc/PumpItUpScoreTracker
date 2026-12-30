using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Services;

namespace ScoreTracker.Web.Components.ChartDetails;

public sealed record ScoreOnBoard(PlayerCard Player, MixEnum Mix, ScoreEntry Score) : BoardEntry(Player, Mix);

public sealed record ShownBoard(BoardPick Pick, BoardAnswer Answer, IReadOnlyList<BoardRow> Rows)
{
    public int Passed { get; } = Rows.Count(row => !row.Score.IsBroken);

    public int YourRow { get; } = Rows.ToList().FindIndex(row => row.IsMe);

    public int? YourPlace => YourRow >= 0 && !Rows[YourRow].Score.IsBroken ? Rows[YourRow].Place : null;

    public (Name Name, int Place)? SubjectsPlace { get; } =
        Pick.Subject is { } subject && Rows.FirstOrDefault(row => row.Score.UserId == subject && !row.Score.IsBroken) is { } row
            ? (row.Score.UserName, row.Place)
            : null;
}
