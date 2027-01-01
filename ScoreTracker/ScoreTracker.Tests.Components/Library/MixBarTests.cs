using Bunit;
using Microsoft.AspNetCore.Components;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Storybook;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class MixBarTests : ComponentTestBase
{
    private static readonly IReadOnlyDictionary<MixEnum, int> Nobody = new Dictionary<MixEnum, int>();

    private readonly List<MixLook> _looks = [];

    public MixBarTests()
    {
        this.RenderInteractive();
    }

    [Fact]
    [Trait("Verifies", "MIXKIT-007")]
    public void EveryMixHasItsPlaceTheOldestFirstAndThoseBesideTheMainLineBehindTheNewest()
    {
        var names = Draw(Mixes.All).FindAll(".stop").Select(stop => stop.GetAttribute("data-name")!).ToArray();

        Assert.Equal(Enum.GetValues<MixEnum>().Length, names.Length);
        Assert.Equal(["The 1st Dance Floor", "2nd Ultimate Remix"], names[..2]);
        Assert.Equal(["Phoenix", "Phoenix 2", "Rise", "Rise Arcade", "Pro", "Pro 2", "Infinity"], names[^7..]);
    }

    [Fact]
    [Trait("Verifies", "MIXKIT-007")]
    public void ABarIsHigherTheMoreThereIsAndAFewAreStillSeen()
    {
        var bar = Draw(Mixes.All, new Dictionary<MixEnum, int> { [MixEnum.FirstDanceFloor] = 1, [MixEnum.Nx] = 0, [MixEnum.XX] = 1000, [MixEnum.Phoenix2] = 4000 });

        Assert.Equal(("4,000", "1", "{0} charts"), Told(bar, MixEnum.Phoenix2));
        Assert.Equal(("1,000", "0.5", "{0} charts"), Told(bar, MixEnum.XX));
        Assert.Equal(("1", "0.05", "{0} chart"), Told(bar, MixEnum.FirstDanceFloor));
        Assert.Equal(("0", "0", "{0} charts"), Told(bar, MixEnum.Nx));
    }

    [Fact]
    [Trait("Verifies", "MIXKIT-007")]
    public void AMixThatIsNotInTheNumbersSaysThatItHasNoData()
    {
        var bar = Draw([MixEnum.Pro]);

        Assert.Equal(["Pro", "Pro2"], bar.FindAll(".stop[data-none]").Select(stop => stop.GetAttribute("data-stop")));
        Assert.Equal("Pro, no data yet", Stop(bar, MixEnum.Pro).GetAttribute("data-tip"));
        Assert.Equal("Pro, no data yet", bar.Find(".strip").GetAttribute("aria-valuetext"));
        Assert.Equal(["Pro", "no data yet"], bar.FindAll(".here > .whole > *").Select(part => part.TextContent));
        Assert.Empty(Draw([MixEnum.Pro], Enum.GetValues<MixEnum>().ToDictionary(mix => mix, _ => 1)).FindAll(".stop[data-none]"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void BeforeItsNumbersAreKnownItSaysNothingOfAny(bool you)
    {
        var bar = RenderComponent<MixBar>(p => p.Add(b => b.Mix, MixEnum.Phoenix2).Add(b => b.Counts, Nobody).Add(b => b.Passed, Nobody).Add(b => b.You, you).Add(b => b.Looked, [MixEnum.XX]).Add(b => b.Load, Load.First));

        Assert.Equal(("true", "XX", "XX"), (bar.Find(".piu-mixbar").GetAttribute("aria-busy"), bar.Find(".strip").GetAttribute("aria-valuetext"), bar.Find(".here > .short").TextContent));
        Assert.Empty(bar.FindAll(".stop[data-none], .stop[data-tip]"));
        Assert.All(bar.FindAll(".stop"), stop => Assert.Equal("  ", $"{stop.GetAttribute("data-plain")} {stop.GetAttribute("data-yours")} {stop.GetAttribute("data-brief")}"));
    }

    [Fact]
    [Trait("Verifies", "MIXKIT-007")]
    public void YouSaysHowFarTheViewerGotAndColorsThatPartOfEachBar()
    {
        var bar = Draw([MixEnum.Phoenix], passed: new Dictionary<MixEnum, int> { [MixEnum.Exceed2] = 0, [MixEnum.Phoenix] = 2250 }, you: true);

        Assert.Equal("true", bar.Find(".you").GetAttribute("aria-pressed"));
        Assert.Equal("2,250", Stop(bar, MixEnum.Phoenix).QuerySelector(".p")!.TextContent);
        Assert.Contains("--p:0.5", Stop(bar, MixEnum.Phoenix).GetAttribute("style"));
        Assert.Equal("Phoenix, 2,250 of 4,500 passed", bar.Find(".strip").GetAttribute("aria-valuetext"));
        Assert.Equal(["Exceed2", "Phoenix"], bar.FindAll(".stop[data-played]").Select(stop => stop.GetAttribute("data-stop")));
        Assert.Equal("Exceed", bar.FindAll(".stop[data-before]")[^1].GetAttribute("data-stop"));
        Assert.Equal("not played, 4,000 charts", Stop(bar, MixEnum.XX).GetAttribute("data-yours"));
    }

    [Fact]
    [Trait("Verifies", "MIXKIT-007")]
    public void WithoutASecondNumberThereIsNoYou()
    {
        var bar = Draw(Mixes.All, you: true);

        Assert.Empty(bar.FindAll(".you, [data-you], .trail"));
        Assert.Equal("All Mixes", bar.Find(".strip").GetAttribute("aria-valuetext"));
    }

    [Theory]
    [Trait("Verifies", "MIXKIT-007")]
    [InlineData("all", 2, "Since Exceed 2, on 2 mixes")]
    [InlineData("all", 1, "Only Exceed 2 so far")]
    [InlineData("all", 0, "nothing played yet")]
    [InlineData("stretch", 2, "Exceed to NX | played on 1 of 4")]
    [InlineData("family", 2, "Fiesta | not played")]
    public void BesideYouStandsWhatYouHavePlayed(string looked, int played, string says)
    {
        var passed = new[] { MixEnum.Exceed2, MixEnum.Phoenix }.Take(played).ToDictionary(mix => mix, _ => 1);
        var mixes = looked switch { "all" => Mixes.All, "stretch" => SampleMixes.Between(MixEnum.Exceed, MixEnum.Nx), _ => SampleMixes.Between(MixEnum.Fiesta, MixEnum.Fiesta2) };

        Assert.Equal(says, string.Join(" | ", Draw(mixes, passed: passed, you: true).FindAll(".here > *").Select(part => part.TextContent)));
    }

    [Theory]
    [InlineData(ListOf.Songs, "{0} songs", "not played, 3 songs")]
    [InlineData(ListOf.SongArtists, "{0} song artists", "not played, 3 song artists")]
    [InlineData(ListOf.StepArtists, "{0} step artists", "not played, 3 step artists")]
    public void TheNumbersSayWhatTheyCount(ListOf of, string plain, string yours)
    {
        var bar = RenderComponent<MixBar>(p => p.Add(b => b.Mix, MixEnum.XX).Add(b => b.Counts, new Dictionary<MixEnum, int> { [MixEnum.XX] = 3 }).Add(b => b.Passed, Nobody).Add(b => b.Looked, [MixEnum.XX]).Add(b => b.Of, of));

        Assert.Equal((plain, yours), (Stop(bar, MixEnum.XX).GetAttribute("data-plain"), Stop(bar, MixEnum.XX).GetAttribute("data-yours")));
    }

    [Fact]
    [Trait("Verifies", "MIXKIT-008")]
    public async Task ANewRestStopsTheQuestionBeforeItAndTheReleaseGoesOnWithTheLastOne()
    {
        var answers = new Queue<TaskCompletionSource>();
        var bar = Draw([MixEnum.Phoenix2], look: async look =>
        {
            _looks.Add(look);
            answers.Enqueue(new TaskCompletionSource());
            await answers.Last().Task.WaitAsync(look.Until);
        });

        var first = HearAsync(bar, 1, "Nx", isResting: true);
        var second = HearAsync(bar, 2, "Nx Nx2", isResting: true);
        Assert.Equal([true, false], _looks.Select(look => look.Until.IsCancellationRequested));
        var release = HearAsync(bar, 3, "Nx Nx2", isResting: false);

        Assert.Equal([(1, true), (2, true), (2, false)], _looks.Select(look => (look.Mixes.Count, look.IsResting)));
        Assert.Equal(_looks[1].Until, _looks[2].Until);
        Assert.False(_looks[2].Until.IsCancellationRequested);
        Assert.Equal("3", bar.Find(".piu-mixbar").GetAttribute("data-hears"));
        Assert.Equal("Nx Nx2", bar.Find(".piu-mixbar").GetAttribute("data-holds"));
        foreach (var answer in answers) answer.TrySetResult();
        await Task.WhenAll(first, second, release);
    }

    [Fact]
    [Trait("Verifies", "MIXKIT-008")]
    public void APageThatHandsBackAnOlderLookMovesNothingAndOneThatLooksElsewhereStopsTheQuestion()
    {
        var bar = Draw([MixEnum.Phoenix2], look: look =>
        {
            _looks.Add(look);
            return Task.Delay(Timeout.Infinite, CancellationToken.None);
        });
        _ = HearAsync(bar, 1, "Nx", isResting: true);
        _ = HearAsync(bar, 2, "Nx2", isResting: true);

        bar.SetParametersAndRender(p => p.Add(b => b.Looked, [MixEnum.Nx]));
        Assert.Equal("Nx2", bar.Find(".piu-mixbar").GetAttribute("data-holds"));
        Assert.False(_looks[1].Until.IsCancellationRequested);

        bar.SetParametersAndRender(p => p.Add(b => b.Looked, Mixes.All));
        Assert.Equal(33, bar.Find(".piu-mixbar").GetAttribute("data-holds")!.Split(' ').Length);
        Assert.True(_looks[1].Until.IsCancellationRequested);
    }

    [Fact]
    [Trait("Verifies", "MIXKIT-008")]
    public async Task WhatThePageDoesNotTakeGoesBackAndWhatNobodyCanReadIsNotTold()
    {
        var bar = Draw([MixEnum.Phoenix2], look: look =>
        {
            _looks.Add(look);
            return Task.CompletedTask;
        });

        await HearAsync(bar, 1, "Nx", isResting: false);
        await HearAsync(bar, 2, "Nx9 ", isResting: false);

        Assert.Equal([MixEnum.Nx], Assert.Single(_looks).Mixes);
        Assert.Equal("Phoenix2", bar.Find(".piu-mixbar").GetAttribute("data-holds"));
        Assert.Equal("2", bar.Find(".piu-mixbar").GetAttribute("data-hears"));
    }

    [Fact]
    [Trait("Verifies", "MIXKIT-007")]
    public async Task APressOnYouIsToldByItself()
    {
        bool? you = null;
        var bar = RenderComponent<MixBar>(p => p.Add(b => b.Mix, MixEnum.Phoenix2).Add(b => b.Counts, SampleMixes.Charts).Add(b => b.Passed, SampleMixes.Passed).Add(b => b.Looked, [MixEnum.XX]).Add(b => b.OnLook, look => _looks.Add(look)).Add(b => b.YouChanged, EventCallback.Factory.Create<bool>(this, isYou => you = isYou)));

        await HearAsync(bar, 1, "You XX", isResting: false);

        Assert.True(you);
        Assert.Empty(_looks);
    }

    [Fact]
    [Trait("Verifies", "MIXKIT-007")]
    [Trait("Verifies", "MIXKIT-008")]
    public async Task APressOnYouAndOneOnAMixThatArriveAsOneAreBothToldAndNeitherWaitsForTheOther()
    {
        var (told, answer) = (new List<string>(), new TaskCompletionSource());
        var bar = RenderComponent<MixBar>(p => p.Add(b => b.Mix, MixEnum.Phoenix2).Add(b => b.Counts, SampleMixes.Charts).Add(b => b.Passed, SampleMixes.Passed).Add(b => b.Looked, Mixes.All)
            .Add(b => b.OnLook, EventCallback.Factory.Create<MixLook>(this, look => { told.Add($"{look.Mixes.Single()}"); return answer.Task; }))
            .Add(b => b.YouChanged, EventCallback.Factory.Create<bool>(this, isYou => { told.Add($"You {isYou}"); return answer.Task; })));

        var heard = HearAsync(bar, 1, "You XX", isResting: false);

        Assert.Equal(["You True", "XX"], told);
        Assert.Equal("You XX", bar.Find(".piu-mixbar").GetAttribute("data-holds"));
        answer.SetResult();
        await heard;
    }

    [Fact]
    public void LeavingThePageStopsItsQuestion()
    {
        var bar = Draw([MixEnum.Phoenix2], look: look =>
        {
            _looks.Add(look);
            return Task.Delay(Timeout.Infinite, look.Until);
        });
        _ = HearAsync(bar, 1, "Nx", isResting: false);

        bar.Instance.Dispose();

        Assert.True(_looks[0].Until.IsCancellationRequested);
    }

    [Fact]
    public void TheNameOfAMixThatIsLookedAtAloneLeadsToItsPage()
    {
        var bar = Draw([MixEnum.Nx]);
        Assert.Empty(bar.FindAll("a"));

        bar.SetParametersAndRender(p => p.Add(b => b.MixHref, mix => $"/Mixes/{mix}"));
        Assert.Equal(("/Mixes/Nx", "NX / New Xenesis"), (bar.Find("a.here").GetAttribute("href"), bar.Find("a.here > .whole > .piu-hide").TextContent));
        bar.SetParametersAndRender(p => p.Add(b => b.Looked, SampleMixes.Between(MixEnum.Nx, MixEnum.Nx2)));
        Assert.Empty(bar.FindAll("a"));
    }

    private IRenderedComponent<MixBar> Draw(IReadOnlyCollection<MixEnum> looked, IReadOnlyDictionary<MixEnum, int>? counts = null, IReadOnlyDictionary<MixEnum, int>? passed = null, bool you = false, Func<MixLook, Task>? look = null) =>
        RenderComponent<MixBar>(p => p.Add(bar => bar.Mix, MixEnum.Phoenix2).Add(bar => bar.Counts, counts ?? SampleMixes.Charts).Add(bar => bar.Passed, passed).Add(bar => bar.Looked, looked).Add(bar => bar.You, you).Add(bar => bar.OnLook, EventCallback.Factory.Create(this, look ?? (_ => Task.CompletedTask))));

    private static AngleSharp.Dom.IElement Stop(IRenderedFragment bar, MixEnum mix) => bar.Find($"[data-stop={mix}]");

    private static (string Number, string Height, string Words) Told(IRenderedFragment bar, MixEnum mix)
    {
        var stop = Stop(bar, mix);
        return (stop.QuerySelector(".n")!.TextContent, stop.GetAttribute("style")!.Split("--h:")[1].Split(';')[0], stop.GetAttribute("data-plain")!);
    }

    private static Task HearAsync(IRenderedFragment bar, int number, string to, bool isResting) => bar.Find(".piu-mixbar").TriggerEventAsync("onmixeslooked", new MixesLookedEventArgs { Number = number, To = to, IsResting = isResting });
}
