using Bunit;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Catalog.Contracts;
using Moq;
using System.Threading;
using System.Linq;
using System;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using MudBlazor;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class RandomizerSettingsPanelTests : ComponentTestBase
{
    // Every fact here drives the panel through ClickAsync/ChangeAsync rather than the
    // synchronous Click()/Change(). The synchronous overloads post the event to the
    // renderer's dispatcher and return without waiting for it, so on a busy thread pool
    // the assertion on the next line reads the pre-event render — and a tap that depends
    // on the one before it (open Advanced, then open the selector, then pick a level)
    // reads a screen the earlier tap has not drawn yet.

    // The selector popup renders through MudPopoverProvider (same as on the live page,
    // where MainLayout hosts it), so the fragment carries a provider sibling and facts
    // search the whole fragment.
    private IRenderedFragment Render(RandomSettings settings,
        MixEnum mix = MixEnum.Phoenix, bool loggedIn = true)
    {
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(loggedIn);
        return base.Render(builder =>
        {
            builder.OpenComponent<MudPopoverProvider>(0);
            builder.CloseComponent();
            builder.OpenComponent<RandomizerSettingsPanel>(1);
            builder.AddAttribute(2, nameof(RandomizerSettingsPanel.Settings), settings);
            builder.AddAttribute(3, nameof(RandomizerSettingsPanel.Mix), mix);
            builder.CloseComponent();
        });
    }

    private static RandomSettings WithSinglesRange(int min, int max)
    {
        var settings = new RandomSettings();
        foreach (var key in settings.LevelWeights.Keys.ToArray())
            settings.LevelWeights[key] = key >= min && key <= max ? 1 : 0;
        foreach (var key in settings.SongTypeWeights.Keys.ToArray())
            settings.SongTypeWeights[key] = 1;
        return settings;
    }

    [Fact]
    [Trait("Verifies", "DRAWSET-005")]
    public async Task CountPresetWritesTheSettingsCount()
    {
        var settings = new RandomSettings();
        var cut = Render(settings);

        // Presets are 3/5/7/10 in order.
        await cut.FindAll(".rand-count-preset")[2].ClickAsync(new MouseEventArgs());

        Assert.Equal(7, settings.Count);
    }

    [Fact]
    [Trait("Verifies", "DRAWSET-006")]
    public async Task TogglingSinglesOnWritesAContiguousDefaultRange()
    {
        var settings = new RandomSettings();
        var cut = Render(settings);

        await cut.FindComponents<MudSwitch<bool>>()[0].Find("input")
            .ChangeAsync(new ChangeEventArgs { Value = true });

        var active = settings.LevelWeights.Where(kv => kv.Value > 0).Select(kv => kv.Key).OrderBy(k => k).ToArray();
        Assert.Equal(new[] { 15, 16, 17, 18 }, active);
    }

    [Fact]
    [Trait("Verifies", "DRAWSET-006")]
    public async Task CoOpChipTogglesThePlayerCountWeight()
    {
        var settings = new RandomSettings();
        var cut = Render(settings);

        await cut.FindAll(".rand-coop-chip")[1].ClickAsync(new MouseEventArgs());

        Assert.Equal(1, settings.PlayerCountWeights[3]);
    }

    [Fact]
    [Trait("Verifies", "DRAWSET-019")]
    public async Task AdvancedShowsSectionsWithoutTogglesAndNoWeightRowsInSliderMode()
    {
        var cut = Render(WithSinglesRange(15, 18));
        await cut.Find(".rand-advanced-toggle").ClickAsync(new MouseEventArgs());

        // Weighted Levels, Minimum Counts, Personal Scores — all visible, no opt-in toggles.
        Assert.Equal(3, cut.FindAll(".rand-adv-section").Count);
        // Slider mode: no weight rows yet, just the entry button.
        Assert.Empty(cut.FindAll(".weight-row"));
        Assert.NotEmpty(cut.FindAll(".weight-add-btn"));
    }

    [Fact]
    [Trait("Verifies", "DRAWSET-008")]
    public async Task OpeningTheSelectorHighlightsSliderLevelsWithoutEngagingWeightedMode()
    {
        var settings = WithSinglesRange(15, 18);
        var cut = Render(settings);
        await cut.Find(".rand-advanced-toggle").ClickAsync(new MouseEventArgs());

        await cut.Find(".weight-add-btn").ClickAsync(new MouseEventArgs());

        // The sliders' range arrives highlighted; looking around changes nothing.
        Assert.Equal(4, cut.FindAll(".folder-picker-current").Count);
        Assert.Empty(cut.FindAll(".weight-row"));
        Assert.Empty(cut.FindAll(".rand-owned-note"));
    }

    [Fact]
    [Trait("Verifies", "DRAWSET-008")]
    public async Task TogglingALevelInTheSelectorEngagesWeightedMode()
    {
        var settings = WithSinglesRange(15, 18);
        var cut = Render(settings);
        await cut.Find(".rand-advanced-toggle").ClickAsync(new MouseEventArgs());
        await cut.Find(".weight-add-btn").ClickAsync(new MouseEventArgs());

        await cut.FindAll(".folder-picker-level").First(b => b.TextContent == "20")
            .ClickAsync(new MouseEventArgs());

        Assert.Equal(1, settings.LevelWeights[20]);
        // Weighted mode: rows for 15-18 + 20, and the basic controls hand over.
        Assert.Equal(5, cut.FindAll(".weight-row").Count);
        Assert.NotEmpty(cut.FindAll(".rand-owned-note"));
    }

    [Fact]
    [Trait("Verifies", "DRAWSET-008")]
    public async Task BackToSlidersTakesTwoTapsAndSnapsToTheContiguousRange()
    {
        // Gaps + a weight above 1: weighted mode derives itself on.
        var settings = WithSinglesRange(15, 15);
        settings.LevelWeights[18] = 3;
        var cut = Render(settings);

        Assert.NotEmpty(cut.FindAll(".weight-row"));

        await cut.Find(".rand-back-to-sliders").ClickAsync(new MouseEventArgs());
        Assert.Contains("Tap again to clear weights", cut.Markup);
        Assert.Equal(3, settings.LevelWeights[18]);

        await cut.Find(".rand-back-to-sliders").ClickAsync(new MouseEventArgs());
        Assert.Equal(new[] { 15, 16, 17, 18 },
            settings.LevelWeights.Where(kv => kv.Value > 0).Select(kv => kv.Key).OrderBy(k => k).ToArray());
        Assert.All(settings.LevelWeights.Where(kv => kv.Value > 0), kv => Assert.Equal(1, kv.Value));
        Assert.Empty(cut.FindAll(".weight-row"));
    }

    [Fact]
    [Trait("Verifies", "DRAWSET-007")]
    public async Task SongTypeChipsLiveInBasicAndTheLastActiveTypeCannotBeRemoved()
    {
        var settings = WithSinglesRange(15, 18);
        var cut = Render(settings);

        // Basic filters now — no Advanced expansion needed.
        await cut.FindAll(".rand-song-chips .rand-grade-chip")[0].ClickAsync(new MouseEventArgs()); // Arcade off
        Assert.Equal(0, settings.SongTypeWeights[SongType.Arcade]);

        // Turning the rest off leaves the final type lit.
        await cut.FindAll(".rand-song-chips .rand-grade-chip")[1].ClickAsync(new MouseEventArgs());
        await cut.FindAll(".rand-song-chips .rand-grade-chip")[2].ClickAsync(new MouseEventArgs());
        await cut.FindAll(".rand-song-chips .rand-grade-chip")[3].ClickAsync(new MouseEventArgs());
        Assert.Equal(1, settings.SongTypeWeights.Values.Count(v => v > 0));
    }

    [Fact]
    public async Task MinimumCountsRenderWithoutAnOptInToggle()
    {
        var cut = Render(WithSinglesRange(15, 18));
        await cut.Find(".rand-advanced-toggle").ClickAsync(new MouseEventArgs());

        Assert.NotEmpty(cut.FindAll(".rand-min-mode"));
        Assert.Contains("Guarantee at least", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "DRAWSET-012")]
    [Trait("Verifies", "DRAWSET-019")]
    public void PersonalScoreFiltersAreGatedOffPhoenixScoring()
    {
        var settings = new RandomSettings { ClearStatus = false };
        settings.LetterGrades.Add(PhoenixLetterGrade.SSS);
        var cut = Render(settings, MixEnum.XX);

        // Advanced derives itself open from the data; XX shows the reason.
        Assert.NotEmpty(cut.FindAll(".rand-gated-reason"));
        Assert.Empty(cut.FindAll(".rand-personal-segs"));
    }

    [Fact]
    [Trait("Verifies", "DRAWSET-012")]
    public async Task LoggedOutHidesPersonalScoreFiltersEntirely()
    {
        var cut = Render(new RandomSettings(), loggedIn: false);
        await cut.Find(".rand-advanced-toggle").ClickAsync(new MouseEventArgs());

        Assert.DoesNotContain("Filter By Personal Scores", cut.Markup);
        Assert.Equal(2, cut.FindAll(".rand-adv-section").Count);
    }

    [Fact]
    [Trait("Verifies", "DRAWSET-019")]
    public async Task AllowRepeatsLivesInAdvancedNow()
    {
        var settings = new RandomSettings();
        var cut = Render(settings);
        await cut.Find(".rand-advanced-toggle").ClickAsync(new MouseEventArgs());

        var repeats = cut.FindComponents<MudSwitch<bool>>().First(s => s.Instance.Label == "Allow Repeat Charts");
        await repeats.Find("input").ChangeAsync(new ChangeEventArgs { Value = true });

        Assert.True(settings.AllowRepeats);
    }

    // ── The patches a draw may pull from (docs/design/chart-versions.md §4) ─────────────────

    private void SeedVersions(params (string Name, int Order)[] versions)
    {
        SeedVersions(1, versions);
    }

    private void SeedVersions(int chartCount, params (string Name, int Order)[] versions)
    {
        Mediator.Setup(m => m.Send(It.IsAny<GetMixVersionsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(versions.Select(v => new MixVersionRecord(MixEnum.Phoenix, v.Name, null, v.Order, chartCount)).ToArray());
    }

    [Fact]
    [Trait("Verifies", "VERSION-008")]
    public void AddedInRowHidesUntilSomeChartCarriesAPatch()
    {
        SeedVersions(0, ("1.00.0", 10), ("1.01.0", 20));

        var cut = Render(new RandomSettings());

        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".rand-song-chips")));
        Assert.Empty(cut.FindAll(".rand-version-chips"));
    }

    [Fact]
    [Trait("Verifies", "VERSION-008")]
    public void AddedInRowHidesWhenTheMixHasASinglePatch()
    {
        SeedVersions(("Release", 10));

        var cut = Render(new RandomSettings());

        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".rand-song-chips")));
        Assert.Empty(cut.FindAll(".rand-version-chips"));
    }

    [Fact]
    [Trait("Verifies", "VERSION-008")]
    public async Task VersionChipsWriteTheExactSetIntoTheSettings()
    {
        SeedVersions(("1.00.0", 10), ("1.01.0", 20), ("2.00.0", 30));
        var settings = new RandomSettings();
        var cut = Render(settings);
        cut.WaitForAssertion(() => Assert.Equal(3, cut.FindAll(".rand-version-chips .rand-grade-chip").Count));
        Assert.Contains("Nothing picked draws from every version.", cut.Markup);

        await cut.FindAll(".rand-version-chips .rand-grade-chip").Single(c => c.TextContent.Trim() == "1.01.0")
            .ClickAsync(new MouseEventArgs());

        Assert.Equal(new[] { "1.01.0" }, settings.Versions);
        cut.WaitForAssertion(() => Assert.Contains("Draws from v1.01.0.", cut.Markup));
    }

    [Fact]
    [Trait("Verifies", "VERSION-008")]
    public async Task ThroughSelectPicksEverythingUpToTheChoiceAndTheHintSaysSo()
    {
        SeedVersions(("1.00.0", 10), ("1.01.0", 20), ("2.00.0", 30));
        var settings = new RandomSettings();
        var cut = Render(settings);
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".rand-through-select")));

        await cut.Find(".rand-through-select").ChangeAsync(new ChangeEventArgs { Value = "1.01.0" });

        Assert.Equal(new[] { "1.00.0", "1.01.0" }, settings.Versions.OrderBy(v => v));
        cut.WaitForAssertion(() => Assert.Contains("Draws from everything through v1.01.0.", cut.Markup));

        await cut.FindAll(".rand-through-btn").Single(b => b.TextContent.Trim() == "Clear").ClickAsync(new MouseEventArgs());

        Assert.Empty(settings.Versions);
    }

    // ── The channels a draw may pull from (docs/design/song-channels.md §5) ────────────────

    private void SeedChannels(params Channel[] channels)
    {
        Mediator.Setup(m => m.Send(It.IsAny<GetMixChannelsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(channels.Select(c => new MixChannelRecord(MixEnum.Phoenix, c, 1, 1)).ToArray());
    }

    [Fact]
    [Trait("Verifies", "CHANNEL-003")]
    public void ChannelsRowHidesUntilSomeSongCarriesAChannel()
    {
        SeedChannels();

        var cut = Render(new RandomSettings());

        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".rand-song-chips")));
        Assert.Empty(cut.FindAll(".rand-channel-chips"));
    }

    [Fact]
    [Trait("Verifies", "CHANNEL-014")]
    public async Task ChannelChipsWriteTheExactSetIntoTheSettingsAndTheHintSaysSo()
    {
        SeedChannels(Channel.Original, Channel.KPop, Channel.WorldMusic, Channel.Xross);
        var settings = new RandomSettings();
        var cut = Render(settings);
        cut.WaitForAssertion(() => Assert.Equal(4, cut.FindAll(".rand-channel-chips .rand-grade-chip").Count));
        Assert.Contains("Nothing picked draws from every channel.", cut.Markup);
        // The mix's own set, in the game's order, by display name.
        Assert.Equal(new[] { "Channel: Original", "Channel: K-Pop", "Channel: World Music", "Channel: Xross" },
            cut.FindAll(".rand-channel-chips .rand-grade-chip").Select(c => c.TextContent.Trim()));

        await cut.FindAll(".rand-channel-chips .rand-grade-chip").Single(c => c.TextContent.Trim() == "Channel: K-Pop")
            .ClickAsync(new MouseEventArgs());

        Assert.Equal(new[] { Channel.KPop }, settings.Channels);
        cut.WaitForAssertion(() => Assert.Contains("Draws from Channel: K-Pop only.", cut.Markup));
    }

    [Fact]
    [Trait("Verifies", "CHANNEL-014")]
    public async Task AllAndClearSetAndEmptyTheChannelPicks()
    {
        SeedChannels(Channel.Original, Channel.KPop);
        var settings = new RandomSettings();
        var cut = Render(settings);
        cut.WaitForAssertion(() => Assert.Equal(2, cut.FindAll(".rand-channel-chips .rand-grade-chip").Count));

        await cut.FindAll(".rand-channel-chips").Single().ParentElement!
            .QuerySelectorAll(".rand-through-btn").First(b => b.TextContent.Trim() == "All").ClickAsync(new MouseEventArgs());
        Assert.Equal(new[] { Channel.Original, Channel.KPop }, settings.Channels.OrderBy(c => c));

        await cut.FindAll(".rand-channel-chips").Single().ParentElement!
            .QuerySelectorAll(".rand-through-btn").First(b => b.TextContent.Trim() == "Clear").ClickAsync(new MouseEventArgs());
        Assert.Empty(settings.Channels);
    }

    // ── Minimum Counts: Buckets ─────────────────────────────────────────────────────────────

    private static Task TapBuckets(IRenderedFragment cut)
    {
        return cut.FindAll(".rand-min-mode .rand-seg").Single(b => b.TextContent.Trim() == "Buckets")
            .ClickAsync(new MouseEventArgs());
    }

    [Fact]
    [Trait("Verifies", "DRAWSET-014")]
    public async Task BucketAddWaitsForALevelAndWritesThePickedLevels()
    {
        var settings = WithSinglesRange(15, 18);
        var cut = Render(settings);
        await cut.Find(".rand-advanced-toggle").ClickAsync(new MouseEventArgs());
        await TapBuckets(cut);

        Assert.True(cut.Find(".rand-bucket-add").HasAttribute("disabled"));

        await cut.FindAll(".mud-chip").First(c => c.TextContent.Trim() == "S15").ClickAsync(new MouseEventArgs());
        await cut.FindAll(".mud-chip").First(c => c.TextContent.Trim() == "S17").ClickAsync(new MouseEventArgs());
        await cut.Find(".rand-bucket-add").ClickAsync(new MouseEventArgs());

        var key = Assert.Single(settings.CustomMinimums).Key;
        Assert.Equal(new[] { "S15", "S17" }, key.Split(',').OrderBy(s => s));
    }

    [Fact]
    [Trait("Verifies", "DRAWSET-014")]
    public async Task ABucketKeyThatIsNotABucketRendersAsARemovableRow()
    {
        // A minimum derives Advanced open, so the mode buttons are on screen from the start.
        var settings = WithSinglesRange(15, 18);
        settings.CustomMinimums[""] = 1;
        var cut = Render(settings);

        await TapBuckets(cut);

        await cut.Find(".rand-bucket-remove").ClickAsync(new MouseEventArgs());
        Assert.Empty(settings.CustomMinimums);
    }
}
