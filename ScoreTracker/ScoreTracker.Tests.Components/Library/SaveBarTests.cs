using Bunit;
using Bunit.TestDoubles;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using ScoreTracker.Components;
using ScoreTracker.Storybook.Examples.SaveBar;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class SaveBarTests : ComponentTestBase
{
    private int _undone;

    public SaveBarTests()
    {
        this.RenderInteractive();
    }

    [Fact]
    [Trait("Verifies", "LIB-021")]
    public void ItSaysHowManyChangesWaitAndIsGoneOnceThereAreNone()
    {
        var bar = Draw(p => p.Add(b => b.Changes, 1));
        Assert.Equal(("changed", "1 change", "Leave without saving 1 change?"), (State(bar), Words(bar), bar.Find(".ask > b").TextContent));

        bar.SetParametersAndRender(p => p.Add(b => b.Changes, 3));
        Assert.Equal(("3 changes", "Leave without saving 3 changes?", "3"), (Words(bar), bar.Find(".ask > b").TextContent, bar.Find(".piu-savebar").GetAttribute("data-n")));
        bar.SetParametersAndRender(p => p.Add(b => b.Changes, 0));
        Assert.Equal(("none", ""), (State(bar), Words(bar)));
    }

    [Fact]
    public async Task WhileItSavesNothingElseCanBePressedAndThenItSaysSaved()
    {
        var saving = new TaskCompletionSource();
        IRenderedComponent<SaveBar> bar = null!;
        bar = Draw(p => p.Add(b => b.Changes, 3).Add(b => b.OnSave, async () =>
        {
            await saving.Task;
            bar.SetParametersAndRender(q => q.Add(b => b.Changes, 0));
        }));

        var pressed = Save(bar).ClickAsync(new());
        Assert.Equal(("saving", "3 changes", "true", true), (State(bar), Words(bar), Save(bar).GetAttribute("aria-busy"), bar.Find("[data-undo]").HasAttribute("disabled")));
        saving.SetResult();
        await pressed;

        Assert.Equal(("saved", "Saved"), (State(bar), Words(bar)));
        bar.SetParametersAndRender(p => p.Add(b => b.Changes, 1));
        Assert.Equal("changed", State(bar));
        bar.SetParametersAndRender(p => p.Add(b => b.Changes, 0));
        Assert.Equal("none", State(bar));
    }

    [Fact]
    [Trait("Verifies", "LIB-021")]
    public async Task WhatWasTypedWhileItSavedIsStillAChange()
    {
        IRenderedComponent<SaveBar> bar = null!;
        bar = Draw(p => p.Add(b => b.Changes, 3).Add(b => b.OnSave, () => bar.SetParametersAndRender(q => q.Add(b => b.Changes, 1))));

        await Save(bar).ClickAsync(new());

        Assert.Equal(("changed", "1 change"), (State(bar), Words(bar)));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ASaveThatThrowsEndsAsARefusalEvenWhenThePageStillSaysItIsBusy(bool isBusy)
    {
        IRenderedComponent<SaveBar> bar = null!;
        bar = Draw(p => p.Add(b => b.Changes, 3).Add(b => b.OnSave, () =>
        {
            bar.SetParametersAndRender(q => q.Add(b => b.Busy, isBusy));
            throw new TimeoutException();
        }));

        await Save(bar).ClickAsync(new());

        Assert.Equal(("failed", "That didn’t save. Your changes are still here.", "Try again", null), (State(bar), Words(bar), Save(bar).TextContent, Save(bar).GetAttribute("aria-busy")));
    }

    [Fact]
    public async Task ARefusalIsOverOnceSomethingElseIsChangedOrAllIsPutBack()
    {
        var bar = Draw(p => p.Add(b => b.Changes, 3).Add(b => b.OnSave, () => throw new TimeoutException()));
        await Save(bar).ClickAsync(new());
        Assert.Equal("failed", State(bar));

        bar.SetParametersAndRender(p => p.Add(b => b.Changes, 4));
        Assert.Equal(("changed", "4 changes", "Save"), (State(bar), Words(bar), Save(bar).TextContent));

        await Save(bar).ClickAsync(new());
        await bar.Find("[data-undo]").ClickAsync(new());
        Assert.Equal("changed", State(bar));
    }

    [Fact]
    public void ThePageCanSayWhyItDidNotSaveAndNameTheButton()
    {
        var bar = Draw(p => p.Add(b => b.Changes, 3).Add(b => b.SaveWords, "Publish"));
        Assert.Equal("Publish", Save(bar).TextContent);

        bar.SetParametersAndRender(p => p.Add(b => b.Error, "Somebody deleted this tool."));

        Assert.Equal(("failed", "Somebody deleted this tool.", "Try again"), (State(bar), Words(bar), Save(bar).TextContent));
        bar.SetParametersAndRender(p => p.Add(b => b.Busy, true));
        Assert.Equal("saving", State(bar));
    }

    [Fact]
    [Trait("Verifies", "LIB-021")]
    public async Task AsLongAsThePageSaysSomethingIsWrongNothingIsSaved()
    {
        var saves = 0;
        var bar = Draw(p => p.Add(b => b.Changes, 1).Add(b => b.Problems, 1).Add(b => b.OnSave, () => saves++));

        await Save(bar).ClickAsync(new());
        Assert.Equal((0, "problems"), (saves, State(bar)));
        bar.SetParametersAndRender(p => p.Add(b => b.Problems, 0));
        await Save(bar).ClickAsync(new());
        Assert.Equal(1, saves);
    }

    [Fact]
    [Trait("Verifies", "LIB-019")]
    public async Task WhatIsWrongIsCountedAndAPressOnItLeadsThere()
    {
        var bar = Draw(p => p.Add(b => b.Changes, 3).Add(b => b.Problems, 2));
        Assert.Equal(("problems", "2 things to fix"), (State(bar), bar.Find("[data-fix]").TextContent));

        bar.SetParametersAndRender(p => p.Add(b => b.Problems, 0));
        await bar.Find(".piu-savebar").TriggerEventAsync("onsavestopped", new SaveStoppedEventArgs { Wrong = 1 });
        Assert.Equal(("problems", "1 thing to fix"), (State(bar), bar.Find("[data-fix]").TextContent));
        await bar.Find(".piu-savebar").TriggerEventAsync("onsavestopped", new SaveStoppedEventArgs());
        Assert.Equal("changed", State(bar));
    }

    [Fact]
    [Trait("Verifies", "LIB-021")]
    public async Task LeavingPutsEverythingBackAndSoDoesUndo()
    {
        var bar = Draw(p => p.Add(b => b.Changes, 3));

        await bar.Find("[data-undo]").ClickAsync(new());
        Assert.Equal(1, _undone);
        await bar.Find("[data-stay]").ClickAsync(new());
        Assert.Equal(1, _undone);
        await bar.Find("[data-go]").ClickAsync(new());
        Assert.Equal(2, _undone);
        Assert.Equal(["Stay", "Leave\u2060"], bar.FindAll(".ask .piu-btn").Select(button => button.TextContent));
    }

    [Fact]
    [Trait("Verifies", "LIB-021")]
    public async Task WhenThePageItselfWantsToGoSomewhereTheBarAsksFirstAndGoesThereOnLeave()
    {
        var site = (FakeNavigationManager)Services.GetRequiredService<NavigationManager>();
        var bar = Draw(p => p.Add(b => b.Changes, 3));

        site.NavigateTo("/Rivals");
        Assert.Equal((NavigationState.Prevented, "/Rivals"), (site.History.First().State, bar.Find(".piu-savebar").GetAttribute("data-goes-to")));
        await bar.Find("[data-stay]").ClickAsync(new());
        Assert.False(bar.Find(".piu-savebar").HasAttribute("data-goes-to"));

        site.NavigateTo("/Rivals");
        await bar.Find("[data-go]").ClickAsync(new());
        Assert.Equal((NavigationState.Succeeded, "/Rivals", 1), (site.History.First().State, site.History.First().Uri, _undone));

        bar.SetParametersAndRender(p => p.Add(b => b.Changes, 0));
        await bar.Find(".piu-savebar").TriggerEventAsync("onsavetouched", new SaveTouchedEventArgs { Touches = 4 });
        Assert.Equal("4", Heard(bar));
        site.NavigateTo("/Charts");
        Assert.Equal((NavigationState.Succeeded, $"{int.MaxValue}"), (site.History.First().State, Heard(bar)));
    }

    [Theory]
    [Trait("Verifies", "LIB-021")]
    [InlineData("Keep mine", "Posts your new scores in your Discord server, with the plate and the grade.")]
    [InlineData("Use theirs", "Posts your new scores in your Discord server, a minute after each import.")]
    public async Task WhenSomebodyElseSavedFirstBothAreThereAndNothingIsSavedBeforeThePick(string pick, string kept)
    {
        var page = RenderComponent<SomeoneElseSaved>();
        Assert.Contains("“Posts your new scores in your Discord server, a minute after each import.”", page.Find("[data-problem]").TextContent);
        Assert.Equal("Posts your new scores in your Discord server, with the plate and the grade.", page.Find("textarea").GetAttribute("value"));

        await Save(page).ClickAsync(new());
        Assert.Equal(("problems", "1 thing to fix"), (State(page), Words(page)));

        await page.FindAll("[data-problem] .piu-btn").Single(button => button.TextContent == pick).ClickAsync(new());
        Assert.Empty(page.FindAll("[data-problem]"));
        Assert.Equal(kept, page.Find("textarea").GetAttribute("value"));
        if (State(page) == "changed") await Save(page).ClickAsync(new());
        Assert.Contains(State(page), new[] { "saved", "none" });
    }

    private IRenderedComponent<SaveBar> Draw(Action<ComponentParameterCollectionBuilder<SaveBar>> more) => RenderComponent<SaveBar>(p =>
    {
        p.Add(b => b.OnUndo, () => _undone++);
        more(p);
    });

    private static AngleSharp.Dom.IElement Save(IRenderedFragment bar) => bar.Find("[data-save]");

    private static string? Heard(IRenderedFragment bar) => bar.Find(".piu-savebar").GetAttribute("data-heard");

    private static string? State(IRenderedFragment bar) => bar.Find(".piu-savebar").GetAttribute("data-state");

    private static string Words(IRenderedFragment bar) => bar.Find(".words").TextContent.Trim();
}
