namespace ScoreTracker.Communities.Contracts.Messages;

[ExcludeFromCodeCoverage]
public sealed record ReconcileDiscordRolesCommand(Guid CommunityId, Guid? UserId = null);
