using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.WeeklyChallenge.Contracts;

[ExcludeFromCodeCoverage]
public sealed record WeekView(IReadOnlyList<WeekBoard> Boards, DateTimeOffset? EndsAt = null, Guid? OpensOn = null);

[ExcludeFromCodeCoverage]
public sealed record WeekBoard(Chart Chart, IReadOnlyList<WeekRow> Rows, WeekStanding? Yours = null);

[ExcludeFromCodeCoverage]
public sealed record WeekRow(int Place, Guid UserId, User? Player, PhoenixScore Score, PhoenixPlate? Plate, bool IsBroken,
    DateTimeOffset? ScoreSetAt, bool IsImported);

[ExcludeFromCodeCoverage]
public sealed record WeekStanding(int Place, NextPlace? Next = null, int? FirstBy = null);

[ExcludeFromCodeCoverage]
public sealed record NextPlace(int Place, int Points);
