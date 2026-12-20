using MediatR;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ScoreLedger.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record RecordSittingPlaysCommand(
    Guid UserId,
    MixEnum Mix,
    string Source,
    IReadOnlyList<RecordObservedPlaysCommand.ObservedPlay> Plays,
    bool RecordBrokenAsBest) : IRequest;
