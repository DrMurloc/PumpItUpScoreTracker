using Bunit;
using Microsoft.AspNetCore.Components;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class SelectTests : ComponentTestBase
{
    private static readonly RenderFragment APicture = builder => builder.AddMarkupContent(0, "<img alt=\"\" src=\"/s22.png\" />");

    private static readonly Choice<string?>[] Presets = [new("bracket", "Friday bracket") { Note = "Singles 18 to 21, 5 charts" }, new("warm-up", "Warm-up"), new("push", "Under 950,000") { Disabled = true, Why = "Score filters need a mix with Phoenix scores." }];

    private readonly List<string?> _heard = [];

    public SelectTests()
    {
        this.RenderInteractive();
    }

    [Fact]
    public async Task ThePageHearsTheValueOfTheRowAndNothingForTheFirstOne()
    {
        var list = Draw("bracket", p => p.Add(s => s.NoneWords, "None"));

        await list.Find("select").ChangeAsync(new ChangeEventArgs { Value = "Warm-up" });
        await list.Find("select").ChangeAsync(new ChangeEventArgs { Value = "" });

        Assert.Equal(["warm-up", null], _heard);
    }

    [Theory]
    [InlineData("Semifinals")]
    [InlineData("")]
    public async Task ARowThatIsNotThereAnyMoreIsNoPick(string row)
    {
        var list = Draw("bracket");

        await list.Find("select").ChangeAsync(new ChangeEventArgs { Value = row });

        Assert.Empty(_heard);
        Assert.Equal("Friday bracket", list.Find("option[data-on]").GetAttribute("value"));
    }

    [Fact]
    public void ARowSaysItsNoteOrWhyItIsOffAndOneOfThemMakesItTheSitesOwnList()
    {
        var list = Draw("bracket");

        Assert.Equal(["Friday bracket, Singles 18 to 21, 5 charts", "Warm-up", "Under 950,000, Score filters need a mix with Phoenix scores."], list.FindAll("option").Select(row => row.TextContent));
        Assert.Equal([false, false, true], list.FindAll("option").Select(row => row.HasAttribute("disabled")));
        Assert.True(list.Find("select").HasAttribute("data-rich"));
        Assert.False(RenderComponent<Select<string>>(p => p.Add(s => s.Items, [new("en", "English")]).Add(s => s.Value, "en")).Find("select").HasAttribute("data-rich"));
    }

    [Fact]
    public void OneThatIsNoLongerThereIsStillShownAndSaysSo()
    {
        var list = Draw("Semifinals");

        Assert.Equal(("Semifinals", true), (list.Find("option[data-on]").TextContent, list.Find("option[data-on]").HasAttribute("disabled")));
        Assert.Equal("No longer available", list.Find($"#{list.Find("select").GetAttribute("aria-describedby")}").TextContent);
        Assert.Empty(Draw(null, p => p.Add(s => s.NoneWords, "None")).FindAll(".gone"));
    }

    [Fact]
    [Trait("Verifies", "LIB-004")]
    public void WhileItsRowsAreOnTheWayTheBoxIsThereAndNothingIsMissing()
    {
        var list = Draw("Semifinals", p => p.Add(s => s.Load, Load.First).Add(s => s.NoneWords, "Loading your cards"), []);

        Assert.Equal(("Loading your cards", "true", true), (list.Find("option").TextContent, list.Find("select").GetAttribute("aria-busy"), list.Find("select").HasAttribute("disabled")));
        Assert.Empty(list.FindAll(".gone"));
    }

    [Fact]
    public void TwoKindsOfAnswersGetAHeadingBetweenThem()
    {
        var list = RenderComponent<Select<string>>(p => p.Add(s => s.Label, "Who it’s for").Add(s => s.Value, "p").Add(s => s.Items, [new("p", "Public"), new("b", "Bay Area Pump") { Group = "Communities" }, new("n", "NorCal Pump") { Group = "Communities" }]));

        Assert.Equal(("Communities", 2), (list.Find("optgroup").GetAttribute("label"), list.FindAll("optgroup > option").Count));
        Assert.Equal("Public", list.Find("select > option").TextContent);
    }

    [Fact]
    public void ShutItCanShowThePictureOfThePickedOneAndEveryRowHasItsWordsForABrowserWithoutPictures()
    {
        Choice<string>[] boards = [new("all", "All"), new("s22", "S22") { Picture = APicture, Note = "73 charts" }, new("d23", "D23") { Picture = APicture }];
        var list = RenderComponent<Select<string>>(p => p.Add(s => s.Label, "Board").Add(s => s.Items, boards).Add(s => s.Value, "s22").Add(s => s.ShowsPicture, true));

        Assert.Equal([("S22", false), ("D23", true)], list.FindAll(".pics > span").Select(picture => (picture.GetAttribute("data-of"), picture.HasAttribute("hidden"))));
        Assert.Equal([null, "S22, 73 charts", "D23"], list.FindAll("option").Select(row => row.GetAttribute("data-words")));
    }

    [Fact]
    [Trait("Verifies", "LIB-002")]
    public void ItsNameIsItsLabelAndWhatIsWrongBelongsToIt()
    {
        var list = Draw("bracket", p => p.Add(s => s.Error, "Pick a reason."));

        Assert.Equal((list.Find("select").Id, "Saved settings"), (list.Find("label").GetAttribute("for"), list.Find("label").TextContent));
        Assert.Equal(("true", "Pick a reason."), (list.Find("select").GetAttribute("aria-invalid"), list.Find($"#{list.Find("select").GetAttribute("aria-describedby")}").TextContent));
    }

    private IRenderedComponent<Select<string?>> Draw(string? value, Action<ComponentParameterCollectionBuilder<Select<string?>>>? more = null, Choice<string?>[]? items = null) => RenderComponent<Select<string?>>(p =>
    {
        p.Add(s => s.Label, "Saved settings").Add(s => s.Items, items ?? Presets).Add(s => s.Value, value).Add(s => s.ValueChanged, EventCallback.Factory.Create<string?>(this, _heard.Add));
        more?.Invoke(p);
    });
}
