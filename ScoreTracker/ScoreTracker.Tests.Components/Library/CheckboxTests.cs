using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class CheckboxTests : ComponentTestBase
{
    public CheckboxTests()
    {
        this.RenderInteractive();
    }

    [Fact]
    public async Task APressSendsWhatItShouldBe()
    {
        var heard = new List<bool>();
        var box = RenderComponent<Checkbox>(p => p.Add(c => c.Label, "Phoenix 2").Add(c => c.Note, "1,204 scores").Add(c => c.ValueChanged, EventCallback.Factory.Create<bool>(this, heard.Add)));

        await box.Find("input[type=checkbox]").ChangeAsync(new ChangeEventArgs { Value = true });

        Assert.Equal([true], heard);
        Assert.Equal(("LABEL", "1,204 scores"), (box.Find(".piu-check").TagName, box.Find("small").TextContent));
    }

    [Fact]
    public void SomeOfThemIsSaidWithAMarkForTheScriptThatTellsTheBrowser()
    {
        var box = RenderComponent<Checkbox>(p => p.Add(c => c.Label, "Everything").Add(c => c.Mixed, true));

        Assert.True(box.Find("input").HasAttribute("data-mixed"));
        Assert.False(box.Find("input").HasAttribute("checked"));
    }

    [Theory]
    [InlineData(true, null, "Select a mix first.", ".why")]
    [InlineData(false, "Tick this to go on.", null, ".error")]
    public void AReasonStandsInTheNotesPlaceAndBelongsToTheBox(bool disabled, string? error, string? why, string look)
    {
        var box = RenderComponent<Checkbox>(p => p.Add(c => c.Label, "Play history").Add(c => c.Note, "2,310 plays").Add(c => c.Disabled, disabled).Add(c => c.Error, error).Add(c => c.Why, why));
        var reason = box.Find(look);

        Assert.Equal((error ?? why, reason.Id), (reason.TextContent, box.Find("input").GetAttribute("aria-describedby")));
        Assert.Equal((disabled, error != null), (box.Find("input").HasAttribute("disabled"), box.Find("input").GetAttribute("aria-invalid") == "true"));
        Assert.Empty(box.FindAll("small"));
    }

    [Fact]
    public void WithHelpTheBoxIsStillNamedAfterItsWordsAlone()
    {
        var box = RenderComponent<Checkbox>(p => p.Add(c => c.Label, "Deep scan").Add(c => c.Help, "Reads every play, not only the best ones."));

        Assert.Equal("Deep scan", box.Find($"#{box.Find("input").GetAttribute("aria-labelledby")}").TextContent);
        Assert.Single(box.FindAll(".piu-info"));
    }
}
