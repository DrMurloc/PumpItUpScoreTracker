using MediatR;

namespace ScoreTracker.Catalog.Contracts.Events;

[ExcludeFromCodeCoverage]
public sealed record PatchGatheringChangedEvent : INotification;
