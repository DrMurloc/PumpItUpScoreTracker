using System.Globalization;
using Discord;
using Discord.WebSocket;
using ScoreTracker.Domain.Records;

namespace ScoreTracker.Data.Clients;

public static class DiscordCommandTranslator
{
    public static SlashCommandProperties ToProperties(BotCommandDefinition definition)
    {
        var builder = new SlashCommandBuilder()
            .WithName(definition.Name)
            .WithDescription(definition.Description);
        var localizations = ToDiscordLocalizations(definition.DescriptionLocalizations);
        if (localizations != null) builder.WithDescriptionLocalizations(localizations);
        foreach (var sub in definition.SubCommands)
            builder.AddOption(BuildSubCommand(sub));
        foreach (var group in definition.SubCommandGroups)
            builder.AddOption(BuildGroup(group));
        return builder.Build();
    }

    public static string? DiscordLocaleFor(string culture) => culture switch
    {
        "es-ES" => "es-ES",
        "pt-BR" => "pt-BR",
        "ko-KR" => "ko",
        "ja-JP" => "ja",
        "fr-FR" => "fr",
        "it-IT" => "it",
        _ => null
    };

    private static Dictionary<string, string>? ToDiscordLocalizations(
        IReadOnlyDictionary<string, string>? localizations)
    {
        if (localizations == null) return null;
        var mapped = new Dictionary<string, string>();
        foreach (var (culture, text) in localizations)
        {
            var locale = DiscordLocaleFor(culture);
            if (locale != null) mapped[locale] = text;
        }

        return mapped.Count == 0 ? null : mapped;
    }

    public static bool IsEphemeral(BotCommandDefinition definition, IReadOnlyList<string> path)
    {
        var sub = ResolveSubCommand(definition, path);
        return sub?.Ephemeral ?? false;
    }

    public static BotSubCommand? ResolveSubCommand(BotCommandDefinition definition, IReadOnlyList<string> path)
    {
        switch (path.Count)
        {
            case 1:
                return definition.SubCommands.FirstOrDefault(s => s.Name == path[0]);
            case 2:
                return definition.SubCommandGroups.FirstOrDefault(g => g.Name == path[0])
                    ?.SubCommands.FirstOrDefault(s => s.Name == path[1]);
            default:
                return null;
        }
    }

    public static (IReadOnlyList<string> Path, IReadOnlyDictionary<string, string> Options) ResolveInvocation(
        SocketSlashCommand command)
    {
        var path = new List<string>();
        var options = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        IReadOnlyCollection<SocketSlashCommandDataOption> current = command.Data.Options;
        while (true)
        {
            var first = current.FirstOrDefault();
            if (first == null) break;
            if (first.Type is ApplicationCommandOptionType.SubCommand or ApplicationCommandOptionType.SubCommandGroup)
            {
                path.Add(first.Name);
                current = first.Options ?? new List<SocketSlashCommandDataOption>();
            }
            else
            {
                foreach (var leaf in current)
                    options[leaf.Name] = ValueText(leaf.Value);
                break;
            }
        }

        return (path, options);
    }

    public static (IReadOnlyList<string> Path, IReadOnlyDictionary<string, string> Options) ResolveAutocomplete(
        SocketAutocompleteInteraction interaction)
    {
        var path = new List<string>();
        var options = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var option in interaction.Data.Options)
            if (option.Type is ApplicationCommandOptionType.SubCommand
                or ApplicationCommandOptionType.SubCommandGroup)
                path.Add(option.Name);
            else if (!option.Focused)
                options[option.Name] = ValueText(option.Value);

        return (path, options);
    }

    private static SlashCommandOptionBuilder BuildGroup(BotSubCommandGroup group)
    {
        var builder = new SlashCommandOptionBuilder()
            .WithName(group.Name)
            .WithDescription(group.Description)
            .WithType(ApplicationCommandOptionType.SubCommandGroup);
        var localizations = ToDiscordLocalizations(group.DescriptionLocalizations);
        if (localizations != null) builder.WithDescriptionLocalizations(localizations);
        foreach (var sub in group.SubCommands)
            builder.AddOption(BuildSubCommand(sub));
        return builder;
    }

    private static SlashCommandOptionBuilder BuildSubCommand(BotSubCommand sub)
    {
        var builder = new SlashCommandOptionBuilder()
            .WithName(sub.Name)
            .WithDescription(sub.Description)
            .WithType(ApplicationCommandOptionType.SubCommand);
        var localizations = ToDiscordLocalizations(sub.DescriptionLocalizations);
        if (localizations != null) builder.WithDescriptionLocalizations(localizations);
        foreach (var option in sub.Options)
            builder.AddOption(BuildOption(option));
        return builder;
    }

    private static SlashCommandOptionBuilder BuildOption(BotCommandOption option)
    {
        var builder = new SlashCommandOptionBuilder()
            .WithName(option.Name)
            .WithDescription(option.Description)
            .WithType(MapType(option.Type))
            .WithRequired(option.Required);
        var localizations = ToDiscordLocalizations(option.DescriptionLocalizations);
        if (localizations != null) builder.WithDescriptionLocalizations(localizations);
        if (option.Autocomplete) builder.WithAutocomplete(true);
        if (option.MinValue != null) builder.WithMinValue(option.MinValue.Value);
        if (option.MaxValue != null) builder.WithMaxValue(option.MaxValue.Value);
        if (option.Choices != null)
            foreach (var choice in option.Choices)
                builder.AddChoice(choice.Name, choice.Value,
                    ToDiscordLocalizations(choice.NameLocalizations));
        return builder;
    }

    private static ApplicationCommandOptionType MapType(BotCommandOptionType type) => type switch
    {
        BotCommandOptionType.Integer => ApplicationCommandOptionType.Integer,
        BotCommandOptionType.Number => ApplicationCommandOptionType.Number,
        BotCommandOptionType.Boolean => ApplicationCommandOptionType.Boolean,
        _ => ApplicationCommandOptionType.String
    };

    private static string ValueText(object? value) =>
        Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;
}
