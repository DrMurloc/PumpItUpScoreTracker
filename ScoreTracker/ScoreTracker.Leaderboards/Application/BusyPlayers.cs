using ScoreTracker.Domain.Services;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Leaderboards.Application;

internal sealed class BusyPlayers : WaitingForQuiet<(Guid UserId, MixEnum Mix)>;
