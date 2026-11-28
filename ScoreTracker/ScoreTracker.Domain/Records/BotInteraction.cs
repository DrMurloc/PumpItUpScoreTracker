namespace ScoreTracker.Domain.Records;

[ExcludeFromCodeCoverage]
public sealed record BotInteraction(
    IReadOnlyList<string> CommandPath,
    IReadOnlyDictionary<string, string> Options,
    ulong ChannelId,
    ulong? GuildId,
    ulong UserId,
    string UserDisplayName,
    bool InvokerCanManageChannels,
    string? UserLocale = null,
    bool InvokerCanManageGuild = false);

[ExcludeFromCodeCoverage]
public sealed record BotAutocompleteRequest(
    IReadOnlyList<string> CommandPath,
    string FocusedOptionName,
    string PartialValue,
    IReadOnlyDictionary<string, string> Options,
    ulong UserId,
    ulong ChannelId,
    ulong? GuildId);

[ExcludeFromCodeCoverage]
public sealed record BotReply(RichBotMessage? Card = null, string? Text = null);
