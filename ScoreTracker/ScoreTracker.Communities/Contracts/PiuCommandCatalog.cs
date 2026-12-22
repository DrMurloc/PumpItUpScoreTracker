using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Communities.Contracts
{
    [ExcludeFromCodeCoverage]
    public static class PiuCommandCatalog
    {
        public const string RootName = "piu";

        public static IReadOnlyList<BotCommandDefinition> Commands =>
            new[]
            {
                new BotCommandDefinition(RootName, "PIU Scores tools",
                    new[] { Calc, Chart, Random, Suggest, Unregister, Feeds, LinkServer },
                    new[] { Register, Roles })
            };

        public static IReadOnlyList<BotCommandDefinition> Localized(ILocalizedTextAccessor localizer)
        {
            return Commands.Select(c => c with
            {
                DescriptionLocalizations = Localizations(localizer, c.Description),
                SubCommands = c.SubCommands.Select(s => LocalizeSub(localizer, s)).ToArray(),
                SubCommandGroups = c.SubCommandGroups.Select(g => g with
                {
                    DescriptionLocalizations = Localizations(localizer, g.Description),
                    SubCommands = g.SubCommands.Select(s => LocalizeSub(localizer, s)).ToArray()
                }).ToArray()
            }).ToArray();
        }

        private static BotSubCommand LocalizeSub(ILocalizedTextAccessor localizer, BotSubCommand sub)
        {
            return sub with
            {
                DescriptionLocalizations = Localizations(localizer, sub.Description),
                Options = sub.Options.Select(o => o with
                {
                    DescriptionLocalizations = Localizations(localizer, o.Description),
                    Choices = o.Choices?.Select(ch => ch with
                    {
                        NameLocalizations = Localizations(localizer, ch.Name)
                    }).ToArray()
                }).ToArray()
            };
        }

        private static IReadOnlyDictionary<string, string>? Localizations(ILocalizedTextAccessor localizer,
            string text)
        {
            var map = new Dictionary<string, string>();
            foreach (var culture in SupportedCultures.All)
            {
                if (culture.Code == SupportedCultures.Default) continue;
                var localized = localizer.Get(culture.Code, text);
                if (localized != text) map[culture.Code] = localized;
            }

            return map.Count == 0 ? null : map;
        }

        private static readonly IReadOnlyList<BotOptionChoice> GoalChoices = new[]
        {
            new BotOptionChoice("Title Hunt", "TitleHunt"),
            new BotOptionChoice("Score Push", "ScorePush"),
            new BotOptionChoice("Fill Gaps", "FillGaps"),
            new BotOptionChoice("Pumbility Push", "PumbilityPush")
        };

        private static readonly IReadOnlyList<BotOptionChoice> SinglesDoublesChoices = new[]
        {
            new BotOptionChoice("Singles", "Single"),
            new BotOptionChoice("Doubles", "Double")
        };

        private static BotSubCommand Suggest =>
            new("suggest", "Personalized chart suggestions (private)",
                new[]
                {
                    new BotCommandOption("goal", "What to work on (default Title Hunt)", BotCommandOptionType.String,
                        Choices: GoalChoices),
                    new BotCommandOption("type", "Singles or Doubles", BotCommandOptionType.String,
                        Choices: SinglesDoublesChoices),
                    OptionalMix(MixChoices)
                }, Ephemeral: true);

        private static readonly IReadOnlyList<BotOptionChoice> MixChoices = new[]
        {
            new BotOptionChoice("Phoenix", "Phoenix"),
            new BotOptionChoice("Phoenix 2", "Phoenix2")
        };

        private static readonly IReadOnlyList<BotOptionChoice> BoardMixChoices = MixesWhere(m => m.HasWeeklyBoard());

        private static readonly IReadOnlyList<BotOptionChoice> ChartMixChoices =
            MixesWhere(m => !m.UsesLegacyScoring());

        private static IReadOnlyList<BotOptionChoice> MixesWhere(Func<MixEnum, bool> offered) =>
            Enum.GetValues<MixEnum>()
                .Where(offered)
                .Select(m => new BotOptionChoice(m.GetName(), m.ToString()))
                .ToArray();

        private static readonly IReadOnlyList<BotOptionChoice> TypeChoices = new[]
        {
            new BotOptionChoice("Singles", "Single"),
            new BotOptionChoice("Doubles", "Double"),
            new BotOptionChoice("Co-Op", "CoOp")
        };

        private static BotSubCommand Random =>
            new("random", "Draw a random set of charts",
                new[]
                {
                    new BotCommandOption("count", "How many (1–10, default 3)", BotCommandOptionType.Integer,
                        MinValue: 1, MaxValue: 10),
                    new BotCommandOption("type", "Chart type (default Singles)", BotCommandOptionType.String,
                        Choices: TypeChoices),
                    new BotCommandOption("min-level", "Lowest level", BotCommandOptionType.Integer,
                        MinValue: 1, MaxValue: 29),
                    new BotCommandOption("max-level", "Highest level", BotCommandOptionType.Integer,
                        MinValue: 1, MaxValue: 29),
                    OptionalMix(ChartMixChoices),
                    new BotCommandOption("preset", "One of your saved randomizer presets", BotCommandOptionType.String,
                        Autocomplete: true)
                });

        private static BotCommandOption RequiredMix(IReadOnlyList<BotOptionChoice> choices) =>
            new("mix", "Which mix", BotCommandOptionType.String, Required: true, Choices: choices);

        private static BotCommandOption OptionalMix(IReadOnlyList<BotOptionChoice> choices) =>
            new("mix", "Which mix (defaults to Phoenix 2)", BotCommandOptionType.String, Choices: choices);

        private static BotSubCommand Chart =>
            new("chart", "Find a chart and its pages",
                new[]
                {
                    new BotCommandOption("song", "Song Name", BotCommandOptionType.String, Required: true,
                        Autocomplete: true),
                    OptionalMix(ChartMixChoices)
                });

        private static readonly IReadOnlyList<BotOptionChoice> LanguageChoices = SupportedCultures.All
            .Select(c => new BotOptionChoice(c.NativeName, c.Code))
            .ToArray();

        private static BotCommandOption Language =>
            new("language", "Language for this channel's posts (default English)", BotCommandOptionType.String,
                Choices: LanguageChoices);

        private static BotSubCommandGroup Register =>
            new("register", "Register this channel for a feed",
                new[]
                {
                    new BotSubCommand("community", "Community score and title notifications",
                        new[]
                        {
                            new BotCommandOption("name", "Community name", BotCommandOptionType.String,
                                Autocomplete: true),
                            new BotCommandOption("invite-code", "Invite code (private communities only)"),
                            Language
                        }, Ephemeral: true),
                    new BotSubCommand("weekly", "Weekly Charts — results and the new lineup",
                        new[] { RequiredMix(BoardMixChoices), Language }, Ephemeral: true),
                    new BotSubCommand("daily", "Daily Step — yesterday's board and today's chart",
                        new[] { RequiredMix(BoardMixChoices), Language }, Ephemeral: true),
                    new BotSubCommand("official", "Official leaderboards — the weekly digest",
                        new[] { RequiredMix(MixChoices), Language }, Ephemeral: true)
                });

        private static BotSubCommand LinkServer =>
            new("link-server", "Use this server for a community's title roles",
                new[]
                {
                    new BotCommandOption("community", "Which of your communities",
                        BotCommandOptionType.String, Required: true, Autocomplete: true)
                }, Ephemeral: true);

        private static BotSubCommandGroup Roles =>
            new("roles", "Your title roles in this server",
                new[]
                {
                    new BotSubCommand("off", "Take off my title roles here and stop giving them to me",
                        Array.Empty<BotCommandOption>(), Ephemeral: true),
                    new BotSubCommand("on", "Give me title roles here again",
                        Array.Empty<BotCommandOption>(), Ephemeral: true)
                });

        private static BotSubCommand Unregister =>
            new("unregister", "Stop one of this channel's feeds",
                new[]
                {
                    new BotCommandOption("feed", "Which registration to remove", BotCommandOptionType.String,
                        Required: true, Autocomplete: true)
                }, Ephemeral: true);

        private static BotSubCommand Feeds =>
            new("feeds", "Show what this channel is registered for",
                Array.Empty<BotCommandOption>(), Ephemeral: true);

        private static BotSubCommand Calc =>
            new("calc", "Calculate a Phoenix score from a result screen",
                new[]
                {
                    Count("perfects", "Perfect count"),
                    Count("greats", "Great count"),
                    Count("goods", "Good count"),
                    Count("bads", "Bad count"),
                    Count("misses", "Miss count"),
                    Count("combo", "Max combo"),
                    new BotCommandOption("calories", "Calories burned (optional — estimates step count)",
                        BotCommandOptionType.Number, MinValue: 0)
                });

        private static BotCommandOption Count(string name, string description) =>
            new(name, description, BotCommandOptionType.Integer, Required: true, MinValue: 0);
    }
}
