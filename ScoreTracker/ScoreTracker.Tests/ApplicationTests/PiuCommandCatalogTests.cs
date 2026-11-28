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
        Assert.Equal(2, weekly.Options.Single(o => o.Name == "mix").Choices!.Count);
        Assert.Equal(9, weekly.Options.Single(o => o.Name == "language").Choices!.Count);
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
