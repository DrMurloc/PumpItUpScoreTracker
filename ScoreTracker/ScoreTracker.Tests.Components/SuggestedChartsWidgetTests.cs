using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bunit;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using MudBlazor;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.ChartIntelligence.Contracts;
using ScoreTracker.ChartIntelligence.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.HomePage.Contracts;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Accessors;
using ScoreTracker.Web.Components.HomeWidgets;
using ScoreTracker.Web.Services;
using ScoreTracker.Web.Services.HomeDashboard;
using Xunit;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components;

public sealed class SuggestedChartsWidgetTests : ComponentTestBase
{
    private static readonly DateTimeOffset Now = new(2026, 7, 16, 12, 0, 0, TimeSpan.Zero);

    private readonly Mock<IMediator> _mediator = new();
    private readonly Guid _me = Guid.NewGuid();
    private readonly Chart _seed = MakeChart("District 1", ChartType.Single, 20);
    private readonly Chart _easyMatch = MakeChart("Achluoias", ChartType.Single, 20);
    private readonly Chart _hardMatch = MakeChart("Uh-Heung", ChartType.Single, 20);

    public SuggestedChartsWidgetTests()
    {
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(c => c.User)
            .Returns(new User(_me, "Me", true, null, new Uri("https://piu.test/me.png"), null));

        _mediator.Setup(m => m.Send(It.IsAny<GetChartScoringLevelsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, double>());
        _mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { _seed, _easyMatch, _hardMatch });
        _mediator.Setup(m => m.Send(It.IsAny<GetPhoenixRecordsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<RecordedPhoenixScore>());
        _mediator.Setup(m => m.Send(It.IsAny<GetRecommendedChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<ChartRecommendation>());
        _mediator.Setup(m => m.Send(It.IsAny<GetBlendedTierListQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TierListResult(Array.Empty<SongTierListEntry>(), false));
        Services.AddSingleton(_mediator.Object);
        Services.AddScoped<ChartCatalogCache>();

        var clock = new Mock<IDateTimeOffsetAccessor>();
        clock.SetupGet(c => c.Now).Returns(Now);
        Services.AddSingleton(clock.Object);

        this.RenderInteractive();
    }

    private static Chart MakeChart(string name, ChartType type, int level, MixEnum mix = MixEnum.Phoenix) =>
        new(Guid.NewGuid(), mix,
            new Song(name, SongType.Arcade, new Uri("https://piu.test/art.png"),
                TimeSpan.FromMinutes(2), "Artist", Bpm.From(140, 140)),
            type, level, mix, null, 1200);

    private void SetUpRecommendations(params ChartRecommendation[] recommendations)
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetRecommendedChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(recommendations);
    }

    private void SetUpTiers(params (Guid ChartId, TierListCategory Tier)[] tiers)
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetBlendedTierListQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TierListResult(
                tiers.Select(t => new SongTierListEntry("Pass", t.ChartId, t.Tier, 0)).ToArray(), false));
    }

    private IRenderedComponent<SuggestedChartsWidget> Render(SuggestedChartsConfig? config = null,
        WidgetHeaderSlot? headerSlot = null, MixEnum mix = MixEnum.Phoenix, string size = "1x2",
        bool editMode = false)
    {
        config ??= new SuggestedChartsConfig { Goal = SuggestedGoal.HotStreak };
        var widget = new HomePageWidgetRecord(Guid.NewGuid(), "suggested-charts", null, 0, size,
            WidgetConfigJson.Write(config), 1);
        RenderFragment inner = builder =>
        {
            builder.OpenComponent<MudPopoverProvider>(0);
            builder.CloseComponent();
            builder.OpenComponent<SuggestedChartsWidget>(1);
            builder.AddAttribute(2, nameof(SuggestedChartsWidget.Widget), widget);
            builder.AddAttribute(3, nameof(SuggestedChartsWidget.EffectiveMix), mix);
            builder.AddAttribute(4, nameof(SuggestedChartsWidget.EditMode), editMode);
            builder.CloseComponent();
        };
        return base.Render(builder =>
        {
            if (headerSlot != null)
            {
                builder.OpenComponent<CascadingValue<WidgetHeaderSlot>>(0);
                builder.AddAttribute(1, "Value", headerSlot);
                builder.AddAttribute(2, "ChildContent", inner);
                builder.CloseComponent();
            }
            else
            {
                inner(builder);
            }
        }).FindComponent<SuggestedChartsWidget>();
    }

    private ChartRecommendation HotStreakRec(Guid chartId, double? ranking = 0.94, bool fallback = false) =>
        new(RecommendationCategories.HotStreak, chartId, "More charts like your recent standout plays",
            SeedChartId: _seed.Id, SeedPeerRanking: ranking, SeedIsFallback: fallback);

    [Theory]
    [InlineData(MixEnum.Phoenix2)]
    [InlineData(MixEnum.Rise)]
    [InlineData(MixEnum.RiseArcade)]
    [Trait("Verifies", "SUGGEST-003")]
    public void TitleHuntPicksThroughPumbilityPushWhereNoTitleIsHunted(MixEnum mix)
    {
        Render(new SuggestedChartsConfig { Goal = SuggestedGoal.TitleHunt }, mix: mix);

        _mediator.Verify(m => m.Send(It.Is<GetRecommendedChartsQuery>(q =>
                q.Mix == mix && q.Categories != null && q.Categories.Count == 1
                && q.Categories.Contains(RecommendationCategory.PushPumbility)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(MixEnum.Phoenix2)]
    [InlineData(MixEnum.Rise)]
    [InlineData(MixEnum.RiseArcade)]
    [Trait("Verifies", "SUGGEST-004")]
    [Trait("Verifies", "SUGGEST-005")]
    public void AWidgetSavedWithDoublesAsksForDoublesOnWhicheverMixItsPageShows(MixEnum page)
    {
        Render(new SuggestedChartsConfig { Goal = SuggestedGoal.ScorePush, ChartType = ChartType.Double }, mix: page);

        _mediator.Verify(m => m.Send(It.Is<GetRecommendedChartsQuery>(q =>
            q.Mix == page && q.ChartType == ChartType.Double), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(MixEnum.Phoenix2, ChartType.Double, "1x2", "/Phoenix2/d20.png", "/letters/sss.png")]
    [InlineData(MixEnum.Rise, ChartType.HalfDouble, "1x2", "/Phoenix2/hdb20.png", "/letters/Rise/sss.png")]
    [InlineData(MixEnum.Rise, ChartType.HalfDouble, "4x1", "/Phoenix2/hdb20.png", "/letters/Rise/sss.png")]
    [InlineData(MixEnum.RiseArcade, ChartType.Double, "4x1", "/Phoenix2/d20.png", "/letters/sss.png")]
    [Trait("Verifies", "SUGGEST-019")]
    public void APickIsDrawnWithTheBubbleAndTheLetterOfTheMixTheWidgetShows(MixEnum mix, ChartType type,
        string size, string bubble, string letter)
    {
        var chart = MakeChart("Achluoias", type, 20, mix);
        _mediator.Setup(m => m.Send(It.Is<GetChartsQuery>(q => q.Mix == mix), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { chart });
        _mediator.Setup(m => m.Send(It.Is<GetPhoenixRecordsQuery>(q => q.Mix == mix), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new RecordedPhoenixScore(chart.Id, 991_500, null, false, Now.AddDays(-3)) });
        SetUpRecommendations(new ChartRecommendation(RecommendationCategories.PushPGs, chart.Id, string.Empty));

        var cut = Render(new SuggestedChartsConfig { Goal = SuggestedGoal.ScorePush }, mix: mix, size: size);

        var pictures = cut.FindAll("img").Select(i => i.GetAttribute("src")!).ToArray();
        Assert.Single(pictures, p => p.EndsWith(bubble, StringComparison.Ordinal));
        Assert.Single(pictures, p => p.EndsWith(letter, StringComparison.Ordinal));
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-003")]
    public void TitleHuntKeepsItsTitleCategoriesOnPhoenix()
    {
        Render(new SuggestedChartsConfig { Goal = SuggestedGoal.TitleHunt });

        _mediator.Verify(m => m.Send(It.Is<GetRecommendedChartsQuery>(q =>
                q.Categories != null && q.Categories.Contains(RecommendationCategory.PushLevel)
                && q.Categories.Contains(RecommendationCategory.SkillTitles)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-019")]
    public void GroupedModeCaptionsTheSeedEvenForASingleSectionWithThePeersBarInTheTooltip()
    {
        SetUpRecommendations(HotStreakRec(_easyMatch.Id));

        var cut = Render();

        Assert.Contains("Like District 1 S20", cut.Markup);
        Assert.Contains("You beat 94% of Peers on this.", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-019")]
    public void TargetRowsAlwaysEmitTheSongNameSoWideCellsCanFillTheGap()
    {
        SetUpRecommendations(HotStreakRec(_easyMatch.Id));

        var cut = Render();

        Assert.Contains(cut.FindAll(".dash-target-name"), n => n.TextContent.Contains("Achluoias"));
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-019")]
    public void GroupedRowsOrderBestTierFirstAndSpeakThePumbilityVocabulary()
    {
        SetUpRecommendations(HotStreakRec(_hardMatch.Id), HotStreakRec(_easyMatch.Id));
        SetUpTiers((_hardMatch.Id, TierListCategory.VeryHard), (_easyMatch.Id, TierListCategory.Easy));

        var cut = Render();

        Assert.Contains("Solid", cut.Markup);
        Assert.Contains("Slim", cut.Markup);
        Assert.DoesNotContain("Very Hard", cut.Markup);
        _mediator.Verify(m => m.Send(It.Is<GetBlendedTierListQuery>(q =>
            (string)q.Lens == "PUMBILITY" && q.Personalized), It.IsAny<CancellationToken>()), Times.AtLeastOnce);
        Assert.True(cut.Markup.IndexOf("Achluoias", StringComparison.Ordinal)
                    < cut.Markup.IndexOf("Uh-Heung", StringComparison.Ordinal));
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-019")]
    public void FlatModeCarriesTheSeedInEachRowsDetailInstead()
    {
        SetUpRecommendations(HotStreakRec(_easyMatch.Id));

        var cut = Render(new SuggestedChartsConfig { Goal = SuggestedGoal.HotStreak, GroupBySeed = false });

        Assert.Contains("≈ District 1 S20", cut.Markup);
        Assert.DoesNotContain("Like District 1", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-019")]
    public void OutdatedTargetsKeepTheirStaleScoreAndAge()
    {
        SetUpRecommendations(HotStreakRec(_easyMatch.Id));
        _mediator.Setup(m => m.Send(It.IsAny<GetPhoenixRecordsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new RecordedPhoenixScore(_easyMatch.Id, 871204, PhoenixPlate.SuperbGame, false,
                    Now.AddDays(-400))
            });

        var cut = Render(new SuggestedChartsConfig
        {
            Goal = SuggestedGoal.HotStreak, HotStreakIncludeOldScores = true
        });

        Assert.Contains("871,204", cut.Markup);
        Assert.Contains("400 days old", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-019")]
    public void FallbackSeedsRaiseTheHeaderGlyphAndTheTooltipSaysAllTimeBest()
    {
        SetUpRecommendations(HotStreakRec(_easyMatch.Id, fallback: true));
        var slot = new WidgetHeaderSlot(() => { });

        var cut = Render(headerSlot: slot);

        Assert.NotNull(slot.Content);
        Assert.Contains("Like District 1 S20", cut.Markup);
        Assert.Contains("One of your all-time best — you beat 94% of Peers.", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-019")]
    public void FlagSeededLoadLeavesTheHeaderGlyphEmpty()
    {
        SetUpRecommendations(HotStreakRec(_easyMatch.Id));
        var slot = new WidgetHeaderSlot(() => { });

        var cut = Render(headerSlot: slot);

        Assert.Null(slot.Content);
        Assert.Contains("Like District 1 S20", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-023")]
    public void HotStreakEmptyStateSpeaksToTheGoalNotToMissingScores()
    {
        var cut = Render();

        Assert.Contains("No matching standouts yet, go push yourself to start getting suggestions!", cut.Markup);
        Assert.DoesNotContain("Import Scores", cut.Markup);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Trait("Verifies", "SUGGEST-003")]
    [Trait("Verifies", "SUGGEST-025")]
    public void AToDoWidgetPicksFromTheMarksWithThePassedOnesOnlyWhenItsSettingSaysSo(bool includePassed)
    {
        Render(new SuggestedChartsConfig { Goal = SuggestedGoal.ToDo, IncludePassed = includePassed },
            mix: MixEnum.Rise);

        _mediator.Verify(m => m.Send(It.Is<GetRecommendedChartsQuery>(q => q.Mix == MixEnum.Rise
                && q.Categories != null && q.Categories.SetEquals(new[] { RecommendationCategory.ToDo })
                && q.IncludePassed == includePassed), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData("1x2", ".dash-target-score", MixEnum.Phoenix2, "/letters/aplus_broken.png")]
    [InlineData("4x1", ".dash-card-score", MixEnum.Phoenix2, "/letters/aplus_broken.png")]
    [InlineData("1x2", ".dash-target-score", MixEnum.Rise, "/letters/Rise/aa_broken.png")]
    [InlineData("4x1", ".dash-card-score", MixEnum.Rise, "/letters/Rise/aa_broken.png")]
    [Trait("Verifies", "SUGGEST-019")]
    public void AToDoRowShowsTheBestGradeAndScoreOnTheMixOrADash(string size, string column, MixEnum mix,
        string letter)
    {
        _mediator.Setup(m => m.Send(It.Is<GetPhoenixRecordsQuery>(q => q.Mix == mix), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new RecordedPhoenixScore(_hardMatch.Id, 902_118, null, true, Now) });
        SetUpRecommendations(new ChartRecommendation(RecommendationCategories.ToDo, _easyMatch.Id, string.Empty),
            new ChartRecommendation(RecommendationCategories.ToDo, _hardMatch.Id, string.Empty));

        var columns = Render(new SuggestedChartsConfig { Goal = SuggestedGoal.ToDo }, mix: mix, size: size)
            .FindAll(column);

        Assert.Equal(new[] { "—", "902,118" }, columns.Select(c => c.TextContent.Trim()));
        Assert.Empty(columns[0].QuerySelectorAll("img"));
        Assert.EndsWith(letter, columns[1].QuerySelector("img")!.GetAttribute("src"));
    }

    [Theory]
    [InlineData(SuggestedGoal.ToDo, RecommendationCategories.ToDo, "1x2", 0)]
    [InlineData(SuggestedGoal.ToDo, RecommendationCategories.ToDo, "4x1", 0)]
    [InlineData(SuggestedGoal.PumbilityPush, RecommendationCategories.PushPumbility, "1x2", 1)]
    [InlineData(SuggestedGoal.PumbilityPush, RecommendationCategories.PushPumbility, "4x1", 1)]
    [Trait("Verifies", "SUGGEST-021")]
    public void EditingThePageAsksWhetherARowIsAGoodSuggestionOnEveryGoalButToDo(SuggestedGoal goal,
        string category, string size, int asked)
    {
        SetUpRecommendations(new ChartRecommendation(category, _easyMatch.Id, string.Empty));

        var cut = Render(new SuggestedChartsConfig { Goal = goal }, size: size, editMode: true);

        Assert.Contains("Achluoias", cut.Markup);
        Assert.Equal(asked, cut.FindAll("button[title='Not a good suggestion?']").Count);
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-023")]
    public void AnEmptyToDoWidgetSaysHowToFillItAndLinksToTheCharts()
    {
        var cut = Render(new SuggestedChartsConfig { Goal = SuggestedGoal.ToDo });

        Assert.Equal(new[] { "Nothing here yet.", "Add to ToDo List" },
            cut.FindAll(".dash-widget-message p").Select(p => p.TextContent.Trim()));
        Assert.Equal(Icons.Material.Outlined.BookmarkBorder, Assert.Single(cut.FindComponents<MudIcon>()).Instance.Icon);
        var link = Assert.Single(cut.FindAll("a"));
        Assert.Equal(("Charts", "/Charts"), (link.TextContent.Trim(), link.GetAttribute("href")));
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-001")]
    [Trait("Verifies", "SUGGEST-002")]
    public void EveryLanguageNamesAndDescribesTheCardsAndTellsToDoFromTheGoalSetting()
    {
        var texts = new ResxLocalizedTextAccessor(new ResourceManagerStringLocalizerFactory(
            Options.Create(new LocalizationOptions { ResourcesPath = "Resources" }), NullLoggerFactory.Instance));
        var cards = WidgetRegistry.TryGet("suggested-charts")!.DrawerPresets!
            .SelectMany(c => new[] { c.NameKey, c.DescriptionKey }).ToArray();

        Assert.All(SupportedCultures.All.Select(c => c.Code).Where(c => c != SupportedCultures.Default), language =>
        {
            Assert.All(cards, text => Assert.NotEqual(text, texts.Get(language, text)));
            Assert.NotEqual(texts.Get(language, "Goal"), texts.Get(language, "To Do"));
        });
    }

    private SuggestedChartsConfig? _saved;

    private IRenderedFragment RenderSettings(SuggestedChartsConfig config)
    {
        var widget = new HomePageWidgetRecord(Guid.NewGuid(), "suggested-charts", null, 0, "1x2",
            WidgetConfigJson.Write(config), 1);
        return base.Render(builder =>
        {
            builder.OpenComponent<MudPopoverProvider>(0);
            builder.CloseComponent();
            builder.OpenComponent<SuggestedChartsConfigPanel>(1);
            builder.AddAttribute(2, nameof(SuggestedChartsConfigPanel.Widget), widget);
            builder.AddAttribute(3, nameof(SuggestedChartsConfigPanel.OnSave),
                EventCallback.Factory.Create<(string ConfigJson, int ConfigVersion)>(this,
                    saved => _saved = WidgetConfigJson.Read<SuggestedChartsConfig>(saved.ConfigJson)));
            builder.CloseComponent();
        });
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-002")]
    public void TheMixSettingOffersFollowAndTheFourMixesTheWidgetRunsOn()
    {
        var cut = RenderSettings(new SuggestedChartsConfig());

        Assert.Equal(new MixEnum?[] { null, MixEnum.Phoenix, MixEnum.Phoenix2, MixEnum.Rise, MixEnum.RiseArcade },
            cut.FindComponents<MudSelectItem<MixEnum?>>().Select(i => i.Instance.Value));
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData(MixEnum.Phoenix2, true)]
    [InlineData(MixEnum.Phoenix, false)]
    [InlineData(MixEnum.Rise, false)]
    [InlineData(MixEnum.RiseArcade, false)]
    [Trait("Verifies", "SUGGEST-002")]
    public async Task HardmodeIsGreyedAndOffWhileAnotherMixThanPhoenix2IsPinned(MixEnum? pinned, bool available)
    {
        var cut = RenderSettings(new SuggestedChartsConfig { Mix = pinned, HardmodeOnly = true });
        var box = cut.FindComponents<MudCheckBox<bool>>().Single(b => b.Instance.Label == "Hardmode charts only");

        Assert.Equal((available, !available), (box.Instance.Value, box.Instance.Disabled));

        await cut.InvokeAsync(() => cut.FindComponents<MudButton>().Last().Instance.OnClick.InvokeAsync());
        Assert.Equal((pinned, available), (_saved!.Mix, _saved.HardmodeOnly));
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-002")]
    public void ConfigPanelShowsTheHotStreakKnobsAndHidesLevels()
    {
        var cut = RenderSettings(new SuggestedChartsConfig { Goal = SuggestedGoal.HotStreak });

        Assert.Contains("Standout bar", cut.Markup);
        Assert.Contains("Look back", cut.Markup);
        Assert.Contains("Treat very old scores as unplayed", cut.Markup);
        Assert.Contains("Group by seed chart", cut.Markup);
        Assert.DoesNotContain("Around my level", cut.Markup);
    }

    private static IEnumerable<IRenderedComponent<MudCheckBox<bool>>> IncludePassed(IRenderedFragment settings) =>
        settings.FindComponents<MudCheckBox<bool>>().Where(b => b.Instance.Label == "Include passed");

    private static Task PickGoal(IRenderedFragment settings, SuggestedGoal goal) => settings.InvokeAsync(() =>
        settings.FindComponent<MudSelect<SuggestedGoal>>().Instance.ValueChanged.InvokeAsync(goal));

    private static Task Save(IRenderedFragment settings) => settings.InvokeAsync(() =>
        settings.FindComponents<MudButton>().Last().Instance.OnClick.InvokeAsync());

    [Fact]
    [Trait("Verifies", "SUGGEST-002")]
    public async Task ToDoIsTheLastGoalAndBringsTheLevelsAndAnIncludePassedBoxThatStartsOff()
    {
        var cut = RenderSettings(new SuggestedChartsConfig());
        Assert.Equal(Enum.GetValues<SuggestedGoal>(),
            cut.FindComponents<MudSelectItem<SuggestedGoal>>().Select(i => i.Instance.Value));
        Assert.Empty(IncludePassed(cut));

        await PickGoal(cut, SuggestedGoal.ToDo);

        Assert.Contains("To Do", cut.FindComponent<MudSelect<SuggestedGoal>>().Markup);
        Assert.Single(cut.FindComponents<MudSelect<SuggestedLevelMode>>());
        Assert.False(Assert.Single(IncludePassed(cut)).Instance.Value);
    }

    [Theory]
    [InlineData(SuggestedGoal.ToDo, false, true)]
    [InlineData(SuggestedGoal.ToDo, true, false)]
    [InlineData(SuggestedGoal.FillGaps, true, true)]
    [Trait("Verifies", "SUGGEST-002")]
    public async Task IncludePassedIsKeptAndSavedWithToDoAlone(SuggestedGoal savedGoal, bool before, bool tick)
    {
        var cut = RenderSettings(new SuggestedChartsConfig { Goal = SuggestedGoal.ToDo, IncludePassed = before });
        var box = Assert.Single(IncludePassed(cut)).Instance;
        Assert.Equal(before, box.Value);
        await cut.InvokeAsync(() => box.ValueChanged.InvokeAsync(tick));

        await PickGoal(cut, savedGoal);
        await Save(cut);

        Assert.Equal((savedGoal, tick && savedGoal == SuggestedGoal.ToDo), (_saved!.Goal, _saved.IncludePassed));
    }

    [Fact]
    [Trait("Verifies", "HOME-019")]
    public void FirstLoadShowsTheSpinnerBecauseThereIsNothingToKeep()
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetRecommendedChartsQuery>(), It.IsAny<CancellationToken>()))
            .Returns(new TaskCompletionSource<IEnumerable<ChartRecommendation>>().Task);

        var cut = RenderComponent<SuggestedChartsWidget>(p => p
            .Add(w => w.Widget, WidgetRecord())
            .Add(w => w.EffectiveMix, MixEnum.Phoenix));

        Assert.NotEmpty(cut.FindAll(".mud-progress-circular"));
        Assert.Empty(cut.FindAll(".dash-refreshable"));
    }

    [Fact]
    [Trait("Verifies", "HOME-019")]
    public void RefreshKeepsTheCurrentListDimmedInsteadOfTheSpinner()
    {
        SetUpRecommendations(HotStreakRec(_easyMatch.Id));
        var cut = RenderComponent<SuggestedChartsWidget>(p => p
            .Add(w => w.Widget, WidgetRecord())
            .Add(w => w.EffectiveMix, MixEnum.Phoenix));
        cut.WaitForAssertion(() => Assert.Contains("Achluoias", cut.Markup));

        var pending = new TaskCompletionSource<IEnumerable<ChartRecommendation>>();
        _mediator.Setup(m => m.Send(It.IsAny<GetRecommendedChartsQuery>(), It.IsAny<CancellationToken>()))
            .Returns(pending.Task);
        cut.SetParametersAndRender(p => p.Add(w => w.RefreshToken, 1));

        cut.WaitForAssertion(() =>
        {
            Assert.NotEmpty(cut.FindAll(".dash-stale"));
            Assert.Contains("Achluoias", cut.Markup);
            Assert.Empty(cut.FindAll(".mud-progress-circular"));
        });

        pending.SetResult(new[] { HotStreakRec(_hardMatch.Id) });

        cut.WaitForAssertion(() =>
        {
            Assert.Contains("Uh-Heung", cut.Markup);
            Assert.DoesNotContain("Achluoias", cut.Markup);
            Assert.Empty(cut.FindAll(".dash-stale"));
        });
    }

    private static HomePageWidgetRecord WidgetRecord()
    {
        return new HomePageWidgetRecord(Guid.NewGuid(), "suggested-charts", null, 0, "1x2",
            WidgetConfigJson.Write(new SuggestedChartsConfig { Goal = SuggestedGoal.HotStreak }), 1);
    }
}
