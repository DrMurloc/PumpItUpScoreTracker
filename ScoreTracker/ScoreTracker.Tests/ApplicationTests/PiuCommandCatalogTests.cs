using System.Linq;
using ScoreTracker.Communities.Contracts;
using ScoreTracker.Domain.Records;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class PiuCommandCatalogTests
{
    [Fact]
    [Trait("Verifies", "FEEDS-001")]
    public void EveryDeclaredChoiceListSurvivesWithItsEntries()
    {
        var root = PiuCommandCatalog.Commands.Single();
        var suggest = root.SubCommands.Single(s => s.Name == "suggest");
        var random = root.SubCommands.Single(s => s.Name == "random");
        var weekly = root.SubCommandGroups.Single(g => g.Name == "register").SubCommands
            .Single(s => s.Name == "weekly");

        Assert.Equal(4, suggest.Options.Single(o => o.Name == "goal").Choices!.Count);
        Assert.Equal(2, suggest.Options.Single(o => o.Name == "type").Choices!.Count);
        Assert.Equal(3, random.Options.Single(o => o.Name == "type").Choices!.Count);
        Assert.Equal(4, weekly.Options.Single(o => o.Name == "mix").Choices!.Count);
        Assert.Equal(9, weekly.Options.Single(o => o.Name == "language").Choices!.Count);
    }

    [Fact]
    [Trait("Verifies", "FEEDS-001")]
    public void WeeklyAndDailyOfferTheFourBoardMixesAndTheOfficialDigestKeepsItsTwo()
    {
        var register = PiuCommandCatalog.Commands.Single().SubCommandGroups.Single(g => g.Name == "register");

        string[] MixChoices(string feed) => register.SubCommands.Single(s => s.Name == feed).Options
            .Single(o => o.Name == "mix").Choices!.Select(c => $"{c.Name}={c.Value}").ToArray();

        var boardMixes = new[] { "Phoenix=Phoenix", "Phoenix 2=Phoenix2", "Rise=Rise", "Rise Arcade=RiseArcade" };
        Assert.Equal(boardMixes, MixChoices("weekly"));
        Assert.Equal(boardMixes, MixChoices("daily"));
        Assert.Equal(new[] { "Phoenix=Phoenix", "Phoenix 2=Phoenix2" }, MixChoices("official"));
    }

    [Fact]
    [Trait("Verifies", "BOT-012")]
    [Trait("Verifies", "BOT-016")]
    [Trait("Verifies", "RANDAPI-009")]
    public void ChartAndRandomOfferTheRiseMixesAndSuggestKeepsItsTwo()
    {
        BotCommandOption Mix(string command) => PiuCommandCatalog.Commands.Single().SubCommands
            .Single(s => s.Name == command).Options.Single(o => o.Name == "mix");
        string[] Choices(string command) => Mix(command).Choices!.Select(c => $"{c.Name}={c.Value}").ToArray();

        var withRise = new[] { "Phoenix=Phoenix", "Phoenix 2=Phoenix2", "Rise=Rise", "Rise Arcade=RiseArcade" };
        Assert.Equal(withRise, Choices("chart"));
        Assert.Equal(withRise, Choices("random"));
        Assert.Equal(new[] { "Phoenix=Phoenix", "Phoenix 2=Phoenix2" }, Choices("suggest"));
        Assert.All(new[] { "chart", "random", "suggest" }, command => Assert.False(Mix(command).Required));
    }

    [Fact]
    [Trait("Verifies", "BOT-004")]
    public void TheRolesGroupHasTwoPrivateLeavesWithNoOptions()
    {
        var roles = PiuCommandCatalog.Commands.Single().SubCommandGroups.Single(g => g.Name == "roles");

        Assert.Equal(new[] { "off", "on" }, roles.SubCommands.Select(s => s.Name).ToArray());
        Assert.All(roles.SubCommands, s => Assert.True(s.Ephemeral));
        Assert.All(roles.SubCommands, s => Assert.Empty(s.Options));
    }

    [Fact]
    [Trait("Verifies", "BOT-010")]
    public void CalcTakesCaloriesAsADecimalAndEveryJudgmentCountAsAnInteger()
    {
        var calc = PiuCommandCatalog.Commands.Single().SubCommands.Single(s => s.Name == "calc");

        var calories = calc.Options.Single(o => o.Name == "calories");
        Assert.Equal(BotCommandOptionType.Number, calories.Type);
        Assert.False(calories.Required);
        Assert.Equal(0, calories.MinValue);
        Assert.All(calc.Options.Where(o => o.Name != "calories"),
            o => Assert.Equal(BotCommandOptionType.Integer, o.Type));
    }
}
