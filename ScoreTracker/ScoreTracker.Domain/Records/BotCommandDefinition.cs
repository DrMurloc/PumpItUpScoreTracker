namespace ScoreTracker.Domain.Records;

public enum BotCommandOptionType
{
    String,
    Integer,
    Boolean,
    Number
}

[ExcludeFromCodeCoverage]
public sealed record BotOptionChoice(string Name, string Value,
    IReadOnlyDictionary<string, string>? NameLocalizations = null);

[ExcludeFromCodeCoverage]
public sealed record BotCommandOption(
    string Name,
    string Description,
    BotCommandOptionType Type = BotCommandOptionType.String,
    bool Required = false,
    bool Autocomplete = false,
    IReadOnlyList<BotOptionChoice>? Choices = null,
    long? MinValue = null,
    long? MaxValue = null,
    IReadOnlyDictionary<string, string>? DescriptionLocalizations = null);

[ExcludeFromCodeCoverage]
public sealed record BotSubCommand(
    string Name,
    string Description,
    IReadOnlyList<BotCommandOption> Options,
    bool Ephemeral = false,
    IReadOnlyDictionary<string, string>? DescriptionLocalizations = null);

[ExcludeFromCodeCoverage]
public sealed record BotSubCommandGroup(
    string Name,
    string Description,
    IReadOnlyList<BotSubCommand> SubCommands,
    IReadOnlyDictionary<string, string>? DescriptionLocalizations = null);

[ExcludeFromCodeCoverage]
public sealed record BotCommandDefinition(
    string Name,
    string Description,
    IReadOnlyList<BotSubCommand> SubCommands,
    IReadOnlyList<BotSubCommandGroup> SubCommandGroups,
    IReadOnlyDictionary<string, string>? DescriptionLocalizations = null);
