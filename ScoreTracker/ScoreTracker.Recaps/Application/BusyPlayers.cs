using ScoreTracker.Domain.Services;

namespace ScoreTracker.Recaps.Application;

internal sealed class BusyPlayers : WaitingForQuiet<Guid>;
