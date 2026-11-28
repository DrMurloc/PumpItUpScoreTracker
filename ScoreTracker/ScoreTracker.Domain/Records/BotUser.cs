namespace ScoreTracker.Domain.Records;

[ExcludeFromCodeCoverage]
public sealed record BotUser(ulong Id, string Username, string? GlobalName);
