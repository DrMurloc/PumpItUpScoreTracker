using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using AngleSharp.Dom;
using Bunit;
using Bunit.TestDoubles;
using MediatR;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using MudBlazor;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.CommunityTools.Contracts.Queries;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Identity.Contracts;
using ScoreTracker.Identity.Contracts.Commands;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.Web.Services;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components.Account;
using ScoreTracker.Web.Services.Contracts;
using Xunit;



using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components;

public sealed class ProfilePanelTests : ComponentTestBase
{
    private static readonly Guid UserId = Guid.NewGuid();

    private readonly Mock<IMediator> _mediator = new();
    private readonly Mock<IUiSettingsAccessor> _uiSettings = new();
    private readonly Mock<IUserRepository> _users = new();

    public ProfilePanelTests()
    {
        CurrentUser.Setup(c => c.IsLoggedIn).Returns(true);
        CurrentUser.Setup(c => c.User).Returns(new User(UserId, Name.From("Jordan Alvarez"), true, null,
            new Uri("https://example.invalid/a.png"), null));

        _users.Setup(u => u.GetCountries(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<CountryRecord>());
        _mediator.Setup(m => m.Send(It.IsAny<GetMyToolConnectionsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<PlayerToolConnectionRecord>());

        Services.AddSingleton(_mediator.Object);
        Services.AddSingleton(_uiSettings.Object);
        Services.AddSingleton(_users.Object);
    }

    private IRenderedComponent<ProfilePanel> RenderWithStoredLanguage(string? culture)
    {
        _uiSettings.Setup(u => u.GetSetting("Culture", It.IsAny<CancellationToken>(), null))
            .ReturnsAsync(culture);
        return RenderComponent<ProfilePanel>();
    }

    private static MudSelect<string> LanguageField(IRenderedComponent<ProfilePanel> panel)
    {
        return panel.FindComponents<MudSelect<string>>()
            .Select(f => f.Instance)
            .Single(f => f.Label == "Language");
    }

    private Task ChooseAsync(IRenderedComponent<ProfilePanel> panel, string value)
    {
        return panel.InvokeAsync(() => LanguageField(panel).ValueChanged.InvokeAsync(value));
    }

    private bool NavigatedTo(string fragment)
    {
        return Services.GetRequiredService<FakeNavigationManager>().History
            .Any(h => h.Uri.Contains(fragment, StringComparison.Ordinal));
    }

    [Fact]
    [Trait("Verifies", "LANG-007")]
    public void ShowsAutomaticWhenNoLanguageHasEverBeenChosen()
    {
        var panel = RenderWithStoredLanguage(null);

        Assert.Equal(SupportedCultures.Automatic, LanguageField(panel).Value);
    }

    [Fact]
    [Trait("Verifies", "LANG-007")]
    public void ShowsTheSavedLanguage()
    {
        var panel = RenderWithStoredLanguage("ja-JP");

        Assert.Equal("ja-JP", LanguageField(panel).Value);
    }

    [Fact]
    [Trait("Verifies", "LANG-007")]
    public void ResolvesALegacyStoredCodeToTheEntryThatRepresentsIt()
    {
        var panel = RenderWithStoredLanguage("es");

        Assert.Equal("es-ES", LanguageField(panel).Value);
    }

    [Fact]
    [Trait("Verifies", "LANG-007")]
    public async Task ChoosingALanguageSavesItAndReloadsThroughTheCultureEndpoint()
    {
        var panel = RenderWithStoredLanguage(null);

        await ChooseAsync(panel, "ko-KR");

        _uiSettings.Verify(u => u.SetSetting("Culture", "ko-KR", It.IsAny<CancellationToken>()), Times.Once);
        Assert.True(NavigatedTo("/Culture/Set?culture=ko-KR"));
    }

    [Fact]
    [Trait("Verifies", "LANG-007")]
    public async Task ChoosingAutomaticClearsTheSettingAndTheCookie()
    {
        var panel = RenderWithStoredLanguage("ja-JP");

        await ChooseAsync(panel, SupportedCultures.Automatic);

        _uiSettings.Verify(u => u.ClearSetting("Culture", It.IsAny<CancellationToken>()), Times.Once);
        _uiSettings.Verify(u => u.SetSetting("Culture", It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
        Assert.True(NavigatedTo("/Culture/Clear"));
    }

    [Fact]
    [Trait("Verifies", "LANG-007")]
    public async Task NeverSendsTheSentinelToTheCultureEndpoint()
    {
        var panel = RenderWithStoredLanguage("ja-JP");

        await ChooseAsync(panel, SupportedCultures.Automatic);

        Assert.False(NavigatedTo("/Culture/Set"));
    }

    private MudSwitch<bool> Switch(IRenderedComponent<ProfilePanel> panel, string label)
    {
        return panel.FindComponents<MudSwitch<bool>>().Select(s => s.Instance).Single(s => s.Label == label);
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-007")]
    [Trait("Verifies", "HARDMODE-014")]
    public async Task HardmodeStartsOffAndItsSwitchWritesAndClearsTheOptIn()
    {
        var panel = RenderWithStoredLanguage(null);
        Assert.False(Switch(panel, "Hardmode").Value);

        await panel.InvokeAsync(() => Switch(panel, "Hardmode").ValueChanged.InvokeAsync(true));
        await panel.InvokeAsync(() => Switch(panel, "Hardmode").ValueChanged.InvokeAsync(false));

        _uiSettings.Verify(u => u.SetSetting(HardmodeOptIn.SettingKey, "true", It.IsAny<CancellationToken>()),
            Times.Once);
        _uiSettings.Verify(u => u.ClearSetting(HardmodeOptIn.SettingKey, It.IsAny<CancellationToken>()), Times.Once);
        Assert.False(NavigatedTo("/Account"));
    }

    private void IPlayIn(string? country, string? state)
    {
        CurrentUser.Setup(c => c.User).Returns(new User(UserId, Name.From("Jordan Alvarez"), true, null,
            new Uri("https://example.invalid/a.png"), country, State: state == null ? null : UsState.From(state)));
    }

    private static MudSelect<string>? Field(IRenderedComponent<ProfilePanel> panel, string label)
    {
        return panel.FindComponents<MudSelect<string>>().Select(f => f.Instance).SingleOrDefault(f => f.Label == label);
    }

    private static Task PickAsync(IRenderedComponent<ProfilePanel> panel, string label, string? value)
    {
        return panel.InvokeAsync(() => Field(panel, label)!.ValueChanged.InvokeAsync(value));
    }

    private UpdateUserCommand LastSave =>
        _mediator.Invocations.Select(call => call.Arguments[0]).OfType<UpdateUserCommand>().Last();

    [Fact]
    [Trait("Verifies", "ACCOUNT-026")]
    public async Task TheStateStandsUnderCountryWhileThatIsTheUnitedStatesAndIsSavedAtOnce()
    {
        Toggles.Set(FeatureToggle.CommunityMap, FeatureState.Live);
        IPlayIn("Chile", null);
        var panel = RenderWithStoredLanguage(null);
        Assert.Null(Field(panel, "State"));

        await PickAsync(panel, "Country", Places.UnitedStates);
        Assert.Equal(new UpdateUserCommand("Jordan Alvarez", true, Places.UnitedStates), LastSave);
        Assert.Equal(new[] { "Country", "State", "Language" },
            panel.FindComponents<MudSelect<string>>().Select(f => f.Instance.Label).Take(3));
        Assert.Equal("Whoever sees your country sees your state too.", Field(panel, "State")!.HelperText);

        await PickAsync(panel, "State", "OR");
        Assert.Equal(new UpdateUserCommand("Jordan Alvarez", true, Places.UnitedStates, new StatePick(UsState.From("OR"))),
            LastSave);
        Assert.Equal("OR", Field(panel, "State")!.Value);

        await PickAsync(panel, "State", "none");
        Assert.Equal(new UpdateUserCommand("Jordan Alvarez", true, Places.UnitedStates, new StatePick(null)), LastSave);

        await PickAsync(panel, "State", "OR");
        await PickAsync(panel, "Country", null);
        Assert.Equal(new UpdateUserCommand("Jordan Alvarez", true, null), LastSave);
        Assert.Null(Field(panel, "State"));
        await PickAsync(panel, "Country", Places.UnitedStates);
        Assert.Equal("none", Field(panel, "State")!.Value);
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-026")]
    public async Task AnotherTabAndBackTheStateIsStillTheOnePicked()
    {
        Toggles.Set(FeatureToggle.CommunityMap, FeatureState.Live);
        CurrentUser.Setup(c => c.SetScopedUser(It.IsAny<User>())).Callback((User saved) => CurrentUser.Setup(c => c.User).Returns(saved));
        IPlayIn("Chile", null);
        var panel = RenderWithStoredLanguage(null);
        await PickAsync(panel, "Country", Places.UnitedStates);
        await PickAsync(panel, "State", "OR");

        var after = RenderWithStoredLanguage(null);

        Assert.Equal((Places.UnitedStates, "OR"), (Field(after, "Country")!.Value, Field(after, "State")!.Value));
    }

    [Theory]
    [InlineData(FeatureState.Live, "Peru")]
    [InlineData(FeatureState.Dark, "Chile")]
    [Trait("Verifies", "ACCOUNT-006")]
    public async Task ASaveOfTheNameOrOfPublicLeavesTheCountryAsItIsStored(FeatureState map, string saved)
    {
        Toggles.Set(FeatureToggle.CommunityMap, map);
        IPlayIn("Chile", null);
        _mediator.Setup(m => m.Send(new GetUserByIdQuery(UserId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(CurrentUser.Object.User with { Country = "Peru" });
        var provider = RenderComponent<MudDialogProvider>();
        var panel = RenderWithStoredLanguage(null);

        await panel.InvokeAsync(() => panel.FindComponents<MudTextField<string>>().Single(f => f.Instance.Label == "Username")
            .Instance.ValueChanged.InvokeAsync("MURLOCSLAYER"));
        Assert.Equal(new UpdateUserCommand("MURLOCSLAYER", true, saved), LastSave);

        await panel.InvokeAsync(() => Switch(panel, "Public").ValueChanged.InvokeAsync(false));
        await provider.FindAll("button").Single(button => button.TextContent.Trim() == "Make Private").ClickAsync(new());
        Assert.Equal(new UpdateUserCommand("MURLOCSLAYER", false, saved), LastSave);
        Assert.Equal(saved, Field(panel, "Country")!.Value);
    }

    [Fact]
    public async Task WhileTheMapIsHiddenTheProfileShowsNoStateAndItsSavesLeaveItAlone()
    {
        IPlayIn(Places.UnitedStates, "OR");
        var panel = RenderWithStoredLanguage(null);
        Assert.Null(Field(panel, "State"));

        await panel.InvokeAsync(() => panel.FindComponents<MudTextField<string>>().Single(f => f.Instance.Label == "Username")
            .Instance.ValueChanged.InvokeAsync("MURLOCSLAYER"));

        Assert.Equal(new UpdateUserCommand("MURLOCSLAYER", true, Places.UnitedStates), LastSave);
    }

    private const string RiseCaption = "Some Phoenix 2 songs open only with a linked RISE account. While this is off, " +
                                       "tier lists and suggestions leave them out.";

    private const string OnFromTheirScores = "It's on because you have a score on one of their doubles.";

    private static string AsShown(IElement element) => Regex.Replace(element.TextContent, @"\s+", " ").Trim();

    private void HoldsARiseChart(ChartType type, bool isBroken, string? saved = null)
    {
        var chart = ScoreFileRoundTrip.CatalogChart(MixEnum.Phoenix2, "Skybound", type, 20);
        chart = chart with { Song = chart.Song with { Channel = Channel.RiseVol1 } };
        _uiSettings.Setup(u => u.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(MixEnum.Phoenix);
        _uiSettings.Setup(u => u.GetSetting(RiseLink.SettingKey, It.IsAny<CancellationToken>(), null))
            .ReturnsAsync(saved);
        _mediator.Setup(m => m.Send(It.Is<GetChartsQuery>(q => q.Mix == MixEnum.Phoenix2), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { chart });
        _mediator.Setup(m => m.Send(new GetPhoenixRecordsQuery(UserId, MixEnum.Phoenix2, false),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new RecordedPhoenixScore(chart.Id, 702_300, null, isBroken, Recorded) });
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Trait("Verifies", "ACCOUNT-018")]
    [Trait("Verifies", "CHANNEL-015")]
    public void UntouchedTheRiseSwitchIsOnForAScoreOnADoubleWhateverMixIsInViewAndSaysWhy(bool isBroken)
    {
        HoldsARiseChart(ChartType.Double, isBroken);

        var panel = RenderWithStoredLanguage(null);

        Assert.True(Switch(panel, "RISE linked").Value);
        Assert.Contains($"{RiseCaption} {OnFromTheirScores}", panel.FindAll("p").Select(AsShown));
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-018")]
    [Trait("Verifies", "CHANNEL-015")]
    public void UntouchedTheRiseSwitchIsOffForAPlayerWithOnlyASingleThere()
    {
        HoldsARiseChart(ChartType.Single, isBroken: false);

        var panel = RenderWithStoredLanguage(null);

        Assert.False(Switch(panel, "RISE linked").Value);
        Assert.Contains(RiseCaption, panel.FindAll("p").Select(AsShown));
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-018")]
    public async Task PressingTheRiseSwitchSavesTheChoiceEitherWayAndNoLongerPointsAtTheScores()
    {
        HoldsARiseChart(ChartType.Double, isBroken: false);
        var panel = RenderWithStoredLanguage(null);

        await panel.InvokeAsync(() => Switch(panel, "RISE linked").ValueChanged.InvokeAsync(false));

        Assert.False(Switch(panel, "RISE linked").Value);
        _uiSettings.Verify(u => u.SetSetting(RiseLink.SettingKey, "False", It.IsAny<CancellationToken>()), Times.Once);

        await panel.InvokeAsync(() => Switch(panel, "RISE linked").ValueChanged.InvokeAsync(true));

        Assert.True(Switch(panel, "RISE linked").Value);
        Assert.DoesNotContain(OnFromTheirScores, panel.Markup);
        _uiSettings.Verify(u => u.SetSetting(RiseLink.SettingKey, "True", It.IsAny<CancellationToken>()), Times.Once);
        Assert.False(NavigatedTo("/Account"));
    }

    [Theory]
    [InlineData("False", false)]
    [InlineData("True", true)]
    [Trait("Verifies", "ACCOUNT-018")]
    [Trait("Verifies", "CHANNEL-015")]
    public void ASavedChoiceWinsOverTheScoresWhichAreThenNotEvenRead(string saved, bool on)
    {
        HoldsARiseChart(ChartType.Double, isBroken: false, saved);

        var panel = RenderWithStoredLanguage(null);

        Assert.Equal(on, Switch(panel, "RISE linked").Value);
        Assert.DoesNotContain(OnFromTheirScores, panel.Markup);
        _mediator.Verify(m => m.Send(It.IsAny<GetPhoenixRecordsQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private static readonly DateTimeOffset Recorded = new(2026, 10, 18, 0, 0, 0, TimeSpan.Zero);

    private async Task<BunitJSModuleInterop> DownloadScoresAsync(IRenderedComponent<ProfilePanel> panel)
    {
        var helpers = JSInterop.SetupModule("./js/helpers.js");
        helpers.SetupVoid("downloadFileFromStream", _ => true).SetVoidResult();
        await panel.FindAll("button").First(b => b.TextContent.Contains("Download Scores"))
            .ClickAsync(new MouseEventArgs());
        return helpers;
    }

    [Theory]
    [InlineData(MixEnum.Phoenix2)]
    [InlineData(MixEnum.Rise)]
    [Trait("Verifies", "SHEET-012")]
    [Trait("Verifies", "ACCOUNT-010")]
    public async Task DownloadScoresHandsBackAFileTheUploadReads(MixEnum mix)
    {
        var passed = ScoreFileRoundTrip.CatalogChart(mix, "Conflict", ChartType.Single, 17);
        var broken = ScoreFileRoundTrip.CatalogChart(mix, "Switronic", ChartType.Single, 18);
        _uiSettings.Setup(u => u.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(mix);
        _mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { passed, broken });
        _mediator.Setup(m => m.Send(It.IsAny<GetPhoenixRecordsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new RecordedPhoenixScore(passed.Id, 991250, PhoenixPlate.UltimateGame, false, Recorded),
                new RecordedPhoenixScore(broken.Id, 702300, null, true, Recorded)
            });
        var panel = RenderWithStoredLanguage(null);

        var helpers = await DownloadScoresAsync(panel);

        var file = ScoreFileRoundTrip.DownloadedBytes(helpers.VerifyInvoke("downloadFileFromStream"));
        var (scores, errors) = await ScoreFileRoundTrip.ReadBack(file, mix, new[] { passed, broken });
        Assert.Empty(errors);
        var pass = Assert.Single(scores, s => s.ChartId == passed.Id);
        Assert.Equal(991250, (int)pass.Score!.Value);
        Assert.Equal(PhoenixPlate.UltimateGame, pass.Plate);
        Assert.True(Assert.Single(scores, s => s.ChartId == broken.Id).IsBroken);
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-010")]
    [Trait("Verifies", "GHOST-003")]
    public async Task DownloadScoresHoldsTheScoresOnGhostChartsToo()
    {
        var ghost = ScoreFileRoundTrip.CatalogChart(MixEnum.Rise, "Midnight Sonata", ChartType.Single, 23)
            with { IsGhost = true };
        _uiSettings.Setup(u => u.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(MixEnum.Rise);
        _mediator.Setup(m => m.Send(It.Is<GetChartsQuery>(q => q.IncludeGhosts), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { ghost });
        _mediator.Setup(m => m.Send(It.Is<GetPhoenixRecordsQuery>(q => q.IncludeGhosts), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new RecordedPhoenixScore(ghost.Id, 962000, null, false, Recorded) });
        var panel = RenderWithStoredLanguage(null);

        var helpers = await DownloadScoresAsync(panel);

        var file = ScoreFileRoundTrip.DownloadedBytes(helpers.VerifyInvoke("downloadFileFromStream"));
        var (scores, errors) = await ScoreFileRoundTrip.ReadBack(file, MixEnum.Rise, new[] { ghost });
        Assert.Empty(errors);
        Assert.Equal(962000, (int)Assert.Single(scores).Score!.Value);
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-010")]
    public async Task DownloadScoresOnAnOlderMixReadsThatMixsRecords()
    {
        _uiSettings.Setup(u => u.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(MixEnum.Prime2);
        _mediator.Setup(m => m.Send(It.IsAny<GetXXBestChartAttemptsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<BestXXChartAttempt>());
        var panel = RenderWithStoredLanguage(null);

        await DownloadScoresAsync(panel);

        _mediator.Verify(m => m.Send(It.Is<GetXXBestChartAttemptsQuery>(q => q.Mix == MixEnum.Prime2),
            It.IsAny<CancellationToken>()), Times.Once);
        _mediator.Verify(m => m.Send(It.IsAny<GetPhoenixRecordsQuery>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
