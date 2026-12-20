using MediatR;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.OfficialMirror.Contracts.Events;

[ExcludeFromCodeCoverage]
public sealed record ImportCheckCompletedEvent(Guid UserId, MixEnum Mix, int Added, int Checked) : INotification;
