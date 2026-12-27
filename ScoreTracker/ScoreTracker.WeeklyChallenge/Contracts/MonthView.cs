using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.WeeklyChallenge.Contracts;

[ExcludeFromCodeCoverage]
public sealed record MonthView(int Weeks, int Counts, bool IsRunning, IReadOnlyList<MonthBoard> Boards, IReadOnlyDictionary<Guid, Chart> Charts)
{
    public static readonly MonthView Empty = new(0, 0, false, [], new Dictionary<Guid, Chart>());
}

[ExcludeFromCodeCoverage]
public sealed record MonthBoard(ChartType? Type, IReadOnlyList<MonthRow> Rows);

[ExcludeFromCodeCoverage]
public sealed record MonthRow(int Place, Guid UserId, User? Player, double Total, double CompetitiveLevel, IReadOnlyList<MonthlyEntry> Counted);
