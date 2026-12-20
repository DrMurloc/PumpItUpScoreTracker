using MediatR;

namespace ScoreTracker.Rivals.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record AddRivalCommand(Guid? TargetUserId, string? TargetTag) : IRequest<Guid>;

[ExcludeFromCodeCoverage]
public sealed record RemoveRivalCommand(Guid EdgeId) : IRequest;

[ExcludeFromCodeCoverage]
public sealed record BlockRivalCommand(Guid BlockedUserId) : IRequest;

[ExcludeFromCodeCoverage]
public sealed record UnblockRivalCommand(Guid BlockedUserId) : IRequest;

[ExcludeFromCodeCoverage]
public sealed record RecycleRivalInviteCodeCommand : IRequest<string>;

[ExcludeFromCodeCoverage]
public sealed record RedeemRivalInviteCodeCommand(string Code) : IRequest<Guid>;
