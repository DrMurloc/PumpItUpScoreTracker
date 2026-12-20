namespace ScoreTracker.Communities.Contracts.Messages;

[ExcludeFromCodeCoverage]
public sealed record ReconcileGuildMemberCommand(ulong GuildId, ulong DiscordUserId);
