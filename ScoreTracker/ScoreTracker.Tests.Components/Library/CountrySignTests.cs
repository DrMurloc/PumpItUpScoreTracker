using Bunit;
using ScoreTracker.Components;
using ScoreTracker.Storybook;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class CountrySignTests : ComponentTestBase
{
    private const string Peru = "https://piu.test/peru.png";

    private static readonly PlayerCard PlayerSixteen = new("PlayerSixteen") { Country = "Peru", Flag = Peru };

    private static readonly Column<WeekEntry>[] Score = [new("Score", entry => $"{entry.Score.Number:N0}")];

    [Fact]
    [Trait("Verifies", "GAMELIB-003")]
    public void SomebodyFromYourCountryHasItsFlagAfterTheirName()
    {
        var name = RenderComponent<PlayerName>(p => p.Add(n => n.Player, PlayerSixteen).Add(n => n.Mark, PlayerMark.Country));

        Assert.Equal((Peru, "Also from Peru"), (name.Find(".name ~ .piu-sign > img").GetAttribute("src"), name.Find(".piu-sign > img").GetAttribute("alt")));
        Assert.Empty(RenderComponent<PlayerName>(p => p.Add(n => n.Player, PlayerSixteen)).FindAll(".piu-sign"));
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-003")]
    public void OnABoardTheirRowHasTheFlagAndNotTheTintOfSomebodyYouKnowAndTheKeyNamesTheCountry()
    {
        var board = RenderComponent<Board<WeekEntry>>(p => p.Add(b => b.Rows, SampleOpenBoard.Week.Skip(6).Take(3).ToArray()).Add(b => b.Columns, Score).Add(b => b.Count, 3));

        Assert.Equal(["community", null, null], board.FindAll(".row").Select(row => row.GetAttribute("data-mark")));
        Assert.Equal(SampleOpenBoard.Flag, Assert.Single(board.FindAll(".row[data-land] .who > .piu-sign > img")).GetAttribute("src"));
        Assert.Equal(["In your communities", "Imported", "United States"], board.FindAll(".piu-marks > span").Select(sign => sign.LastChild!.TextContent));
        Assert.Equal("", board.Find(".piu-marks [data-mark=country] img").GetAttribute("alt"));
    }

    [Fact]
    public void AKeyNamesEachSignOnceAndWithoutAnyThereIsNone()
    {
        var key = Key(PlayerMark.None, PlayerMark.You, PlayerMark.Both, PlayerMark.Rival, PlayerMark.Country, PlayerMark.Country);
        Assert.Equal(["Rival", "In your communities", "Peru"], key.FindAll(".piu-marks > span").Select(sign => sign.LastChild!.TextContent));

        Assert.Empty(Key(PlayerMark.None, PlayerMark.You).Markup.Trim());
        Assert.Equal(["Rival"], Key(PlayerMark.Rival).FindAll(".piu-marks > span").Select(sign => sign.TextContent));
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-002")]
    public void WithoutAFlagItsFirstLetterStandsThereAndItIsReadTheSame()
    {
        var sign = RenderComponent<CountrySign>(p => p.Add(s => s.Country, "Peru"));

        Assert.Equal(("P", "Also from Peru"), (sign.Find(".piu-art").TextContent, sign.Find("[role=img]").GetAttribute("aria-label")));
        Assert.Empty(sign.FindAll("img"));
    }

    private IRenderedComponent<SignKey> Key(params PlayerMark[] marks) => RenderComponent<SignKey>(p => p.Add(k => k.Marks, marks).Add(k => k.Country, "Peru").Add(k => k.Flag, Peru));
}
