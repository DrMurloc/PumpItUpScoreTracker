using System;
using System.Linq;
using AngleSharp.Dom;
using Bunit;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Services;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class ShellNavTests : ComponentTestBase
{
    private static readonly string[] Official =
    {
        "This Week /OfficialLeaderboards", "Rankings /OfficialLeaderboards/Rankings", "Players /OfficialLeaderboards/Players",
        "Popularity /OfficialLeaderboards/Popularity", "What It Takes /OfficialLeaderboards/WhatItTakes"
    };

    private static readonly string[] Ours = { "[PIU Scores]", "Overview /Leaderboards" };

    private static readonly string[] OursWithBoards =
        Ours.Append("Weekly & Daily /Leaderboards/Challenges").Append("By the Numbers /Leaderboards/Numbers").ToArray();

    private static ShellViewModel Model(MixEnum mix) => new(IsLoggedIn: true, UserId: Guid.NewGuid(), DisplayName: "alice",
        AvatarUrl: "https://example.com/avatar.png", CurrentMix: mix, ThemeMix: mix, HasRecap: false,
        HighlightedEvents: Array.Empty<TournamentRecord>(), ActivePath: "/", ReturnUrl: "/");

    private static string[] Entries(IElement within)
    {
        return within.QuerySelectorAll(".shell-menu-caption, a.shell-menu-item").Select(e =>
            e.ClassList.Contains("shell-menu-caption")
                ? $"[{e.TextContent.Trim()}]"
                : $"{e.TextContent.Trim()} {e.GetAttribute("href")}").ToArray();
    }

    private string[]? Menu(MixEnum mix)
    {
        var menu = RenderComponent<ShellNav>(p => p.Add(c => c.Model, Model(mix))).FindAll(".shell-menu")
            .SingleOrDefault(m => m.QuerySelector("button")!.TextContent.Trim() == "Leaderboards");
        return menu == null ? null : Entries(menu);
    }

    private string[]? Sheet(MixEnum mix)
    {
        var group = RenderComponent<ShellMoreSheet>(p => p.Add(c => c.Model, Model(mix))).FindAll("[data-more-group]")
            .SingleOrDefault(g => g.QuerySelector("[data-more-group-head] span")!.TextContent.Trim() == "Leaderboards");
        return group == null ? null : Entries(group);
    }

    [Theory]
    [InlineData(MixEnum.Phoenix, true, FeatureState.Dark, "PhoenixRecap")]
    [InlineData(MixEnum.Phoenix2, true, FeatureState.Dark, null)]
    [InlineData(MixEnum.Phoenix, false, FeatureState.Dark, null)]
    [InlineData(MixEnum.Phoenix, true, FeatureState.Live, "Recap/2026")]
    [InlineData(MixEnum.XX, false, FeatureState.Live, "Recap/2026")]
    [Trait("Verifies", "DECK-023")]
    [Trait("Verifies", "NAV-022")]
    public void MyRecapIsTheOldOneUntilTheNewOneIsOn(MixEnum mix, bool hasOldRecap, FeatureState state, string? page)
    {
        Toggles.Set(FeatureToggle.Recap2026, state);
        var model = Model(mix) with { HasRecap = hasOldRecap };

        var recaps = RenderComponent<ShellNav>(p => p.Add(c => c.Model, model)).FindAll("a.shell-menu-item")
            .Where(entry => entry.TextContent.Trim() == "My Recap").Select(entry => entry.GetAttribute("href"));

        Assert.Equal(page == null ? [] : [$"/Player/{model.UserId}/{page}"], recaps);
    }

    [Theory]
    [InlineData(MixEnum.Phoenix)]
    [InlineData(MixEnum.Phoenix2)]
    [Trait("Verifies", "NAV-004")]
    public void AMixWithOfficialBoardsHasPiuScoresFirstThenOfficial(MixEnum mix)
    {
        Toggles.Set(FeatureToggle.Leaderboards, FeatureState.Live);

        var expected = OursWithBoards.Append("[Leaderboards: Official]").Concat(Official);

        Assert.Equal(expected, Menu(mix));
        Assert.Equal(expected, Sheet(mix));
    }

    [Theory]
    [InlineData(MixEnum.Rise, true)]
    [InlineData(MixEnum.RiseArcade, true)]
    [InlineData(MixEnum.XX, false)]
    [InlineData(MixEnum.Prime2, false)]
    [Trait("Verifies", "NAV-004")]
    public void EveryOtherMixHasThePiuScoresPartAlone(MixEnum mix, bool hasWeeklyBoard)
    {
        Toggles.Set(FeatureToggle.Leaderboards, FeatureState.Live);

        Assert.Equal(hasWeeklyBoard ? OursWithBoards : Ours, Menu(mix));
        Assert.Equal(hasWeeklyBoard ? OursWithBoards : Ours, Sheet(mix));
    }

    [Theory]
    [InlineData(MixEnum.Phoenix, true)]
    [InlineData(MixEnum.Phoenix2, true)]
    [InlineData(MixEnum.Rise, false)]
    [InlineData(MixEnum.XX, false)]
    [Trait("Verifies", "TOGGLE-003")]
    public void WhileItIsHiddenTheMenuIsAsItWasForEverybodyButTheOwner(MixEnum mix, bool hasOfficialBoards)
    {
        Toggles.Set(FeatureToggle.Leaderboards, FeatureState.SemiDark);

        Assert.Equal(hasOfficialBoards ? Official : null, Menu(mix));
        Assert.Equal(hasOfficialBoards ? Official : null, Sheet(mix));

        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(c => c.User).Returns(Owner);

        Assert.Equal(Ours, Menu(mix)!.Take(2));
        Assert.Equal(Ours, Sheet(mix)!.Take(2));
    }
}
