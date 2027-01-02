using Bunit;
using Microsoft.AspNetCore.Components.Web;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class SearchLineTests : ComponentTestBase
{
    public SearchLineTests()
    {
        this.RenderInteractive();
    }

    [Theory]
    [Trait("Verifies", "MIXKIT-011")]
    [InlineData(ListOf.Charts, 5000, null, "5,000 charts with", "song, artist, S18", "Only the charts with: song, artist, S18", "5,000 charts")]
    [InlineData(ListOf.Charts, 1, "NX2", "1 chart on NX2 with", "song, artist, S18", "Only the charts with: song, artist, S18", "1 chart")]
    [InlineData(ListOf.Songs, 1150, null, "1,150 songs with", "song, artist, S18", "Only the songs with: song, artist, S18", "1,150 songs")]
    [InlineData(ListOf.SongArtists, 430, "Fiesta", "430 song artists on Fiesta called", "a name", "Only the song artists with: a name", "430 song artists")]
    [InlineData(ListOf.StepArtists, 1, null, "1 step artist called", "a name", "Only the step artists with: a name", "1 step artist")]
    public void ItReadsAsOneSentenceWithAFieldInIt(ListOf of, int count, string? where, string sentence, string hint, string name, string aloud)
    {
        var line = RenderComponent<SearchLine>(p => p.Add(s => s.Of, of).Add(s => s.Count, count).Add(s => s.Where, where));

        Assert.Equal(sentence, line.Find(".count").TextContent);
        Assert.Equal(count.ToString("N0"), line.Find(".count > b").TextContent);
        Assert.Equal((hint, name, "done"), (line.Find("input").GetAttribute("placeholder"), line.Find("input").GetAttribute("aria-label"), line.Find("input").GetAttribute("enterkeyhint")));
        Assert.Equal(aloud, line.Find("[role=status]").TextContent);
    }

    [Theory]
    [Trait("Verifies", "MIXKIT-011")]
    [InlineData(ListOf.Charts, "Fiesta 2", "7 charts on Fiesta 2 with")]
    [InlineData(ListOf.Charts, "Fiesta EX", "7 charts on Fiesta EX with", "7 charts with")]
    [InlineData(ListOf.SongArtists, "NX2", "7 song artists on NX2 called", "7 song artists called")]
    [InlineData(ListOf.StepArtists, "NX2", "7 step artists on NX2 called", "7 step artists called")]
    [InlineData(ListOf.StepArtists, null, "7 step artists called")]
    public void WhereTheFieldNeedsTheRoomThereIsASentenceWithoutTheMixForAPhone(ListOf of, string? where, params string[] sentences)
    {
        var line = RenderComponent<SearchLine>(p => p.Add(s => s.Of, of).Add(s => s.Count, 7).Add(s => s.Where, where));

        Assert.Equal(sentences, line.FindAll(".count").Select(count => count.TextContent));
    }

    [Fact]
    public async Task TheNearestNameIsAButtonThatHandsItToThePage()
    {
        string? heard = null;
        var line = RenderComponent<SearchLine>(p => p.Add(s => s.Count, 14).Add(s => s.Value, "beethovn").Add(s => s.Meant, "beethoven virus").Add(s => s.ValueChanged, text => heard = text));
        Assert.Equal("Nothing is called that. This is beethoven virus", line.Find(".meant").TextContent);

        await line.Find(".meant > button").ClickAsync(new MouseEventArgs());

        Assert.Equal("beethoven virus", heard);
    }
}
