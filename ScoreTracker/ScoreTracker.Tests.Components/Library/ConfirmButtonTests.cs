using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class ConfirmButtonTests : ComponentTestBase
{
    [Fact]
    [Trait("Verifies", "LIB-012")]
    public void TheQuestionIsInThePageBesideItsButtonAndNamesWhatGoes()
    {
        var ban = Draw(p => p.Add(b => b.Note, "They can’t rejoin until someone lifts it."));
        var (opens, asks) = (ban.Find("[data-ask]"), ban.Find(".ask"));

        Assert.Equal(("Ban", "false", asks.Id), (opens.TextContent, opens.GetAttribute("aria-expanded"), opens.GetAttribute("aria-controls")));
        Assert.True(asks.HasAttribute("hidden"));
        Assert.Equal("Ban Haneul from Bay Area Pump?", ban.Find($"#{asks.GetAttribute("aria-labelledby")}").TextContent);
        Assert.Equal("They can’t rejoin until someone lifts it.", ban.Find($"#{asks.GetAttribute("aria-describedby")}").TextContent);
    }

    [Fact]
    [Trait("Verifies", "LIB-012")]
    public void TheWayOutComesFirstAndWorksWithoutTheServer()
    {
        var ban = Draw();

        Assert.Equal(["Keep", "Ban HaneulTry again"], ban.FindAll(".answers > button").Select(each => each.TextContent));
        Assert.True(ban.Find("[data-no]").HasAttribute("data-local"));
        Assert.False(ban.Find("[data-yes]").HasAttribute("data-local"));
        Assert.Equal("That didn’t work.", ban.Find(".wrong").TextContent);
    }

    [Theory]
    [InlineData("Ban", "Ban Haneul", "Ban Haneul")]
    [InlineData("Redraw all", "Redraw", null)]
    public void FourThatAllSayBanAreReadAsWhomTheyBan(string word, string yes, string? read)
    {
        var button = RenderComponent<ConfirmButton>(p => p.Add(b => b.Question, "?").Add(b => b.Yes, yes).AddChildContent(word)).Find("[data-ask]");

        Assert.Equal(read, button.GetAttribute("aria-label"));
    }

    [Theory]
    [InlineData(Kind.Secondary, Tone.Danger, "danger")]
    [InlineData(Kind.Quiet, Tone.Danger, null)]
    [InlineData(Kind.Secondary, Tone.Plain, null)]
    public void AQuietOneIsRedOnlyOnceItAsks(Kind kind, Tone tone, string? opens)
    {
        var button = Draw(p => p.Add(b => b.Kind, kind).Add(b => b.Tone, tone));

        Assert.Equal(opens, button.Find("[data-ask]").GetAttribute("data-tone"));
        Assert.Equal(tone == Tone.Plain ? null : "danger", button.Find("[data-yes]").GetAttribute("data-tone"));
    }

    [Fact]
    public void AnIconAloneSaysWhatItDeletesAndWithNeitherItIsOnlyTheQuestion()
    {
        var bin = RenderComponent<ConfirmButton>(p => p.Add(b => b.Icon, IconName.Delete).Add(b => b.Label, "Delete Finals").Add(b => b.Question, "Delete “Finals”?").Add(b => b.Yes, "Delete preset"));
        var alone = RenderComponent<ConfirmButton>(p => p.Add(b => b.Question, "Delete this comment?").Add(b => b.Yes, "Delete comment").AddUnmatched("id", "delete-7"));

        Assert.Equal("Delete Finals", bin.Find(".piu-iconbtn[data-ask]").GetAttribute("aria-label"));
        Assert.Equal((0, "delete-7"), (alone.FindAll("[data-ask]").Count, alone.Find(".piu-confirm").Id));
    }

    [Fact]
    public async Task YesRunsItOnceAndSaysThatItWorked()
    {
        var (runs, ends) = (0, new TaskCompletionSource());
        var ban = Draw(p => p.Add(b => b.OnConfirm, async () =>
        {
            runs++;
            await ends.Task;
        }));

        var first = Yes(ban).ClickAsync(new MouseEventArgs());
        await Yes(ban).ClickAsync(new MouseEventArgs());
        Assert.Null(ban.Find(".piu-confirm").GetAttribute("data-answer"));
        ends.SetResult();
        await first;

        Assert.Equal((1, "ok 1"), (runs, ban.Find(".piu-confirm").GetAttribute("data-answer")));
    }

    [Fact]
    public async Task WhatThePageThrowsIsSaidInTheQuestionsPlaceAndItCanBeTriedAgain()
    {
        var tries = 0;
        var ban = Draw(p => p.Add(b => b.Error, "Couldn’t ban Haneul.").Add(b => b.OnConfirm, () =>
        {
            if (tries++ == 0) throw new TimeoutException();
        }));

        await Yes(ban).ClickAsync(new MouseEventArgs());
        Assert.Equal(("failed 1", "Couldn’t ban Haneul."), (ban.Find(".piu-confirm").GetAttribute("data-answer"), ban.Find("[role=alert]").TextContent));
        await Yes(ban).ClickAsync(new MouseEventArgs());

        Assert.Equal("ok 2", ban.Find(".piu-confirm").GetAttribute("data-answer"));
    }

    [Fact]
    public async Task WhyItWasRefusedIsSaidInThePagesOwnWords()
    {
        var ban = Draw(p => p.Add(b => b.Error, "Couldn’t ban Haneul.").Add(b => b.OnConfirm, () => throw new RefusedException("Haneul left an hour ago.")));

        await Yes(ban).ClickAsync(new MouseEventArgs());

        Assert.Equal(("failed 1", "Haneul left an hour ago."), (ban.Find(".piu-confirm").GetAttribute("data-answer"), ban.Find("[role=alert]").TextContent));
    }

    private IRenderedComponent<ConfirmButton> Draw(Action<ComponentParameterCollectionBuilder<ConfirmButton>>? more = null) => RenderComponent<ConfirmButton>(p =>
    {
        p.Add(b => b.Question, "Ban Haneul from Bay Area Pump?").Add(b => b.Yes, "Ban Haneul").AddChildContent("Ban");
        more?.Invoke(p);
    });

    private static IElement Yes(IRenderedFragment button) => button.Find("[data-yes]");
}
