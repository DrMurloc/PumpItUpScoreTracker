using Bunit;
using Bunit.TestDoubles;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Communities.Contracts.Queries;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.CommunityTools.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Identity.Contracts;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.Leaderboards.Contracts;
using ScoreTracker.Leaderboards.Contracts.Queries;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.Rivals.Contracts;
using ScoreTracker.Rivals.Contracts.Queries;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Services;
using AccountOfToday = ScoreTracker.Web.Pages.Account;

namespace ScoreTracker.Tests.Components;

public abstract class AccountTestBase : ComponentTestBase
{
    protected static readonly Guid MyId = Guid.Parse("4b0c7a1e-59d2-4f7e-9b1a-c2d60e8f3a75");

    private protected ClockInHand Clock { get; } = new();

    protected BunitJSModuleInterop Script { get; }

    protected Dictionary<string, string> Settings { get; } = new(StringComparer.OrdinalIgnoreCase);

    protected string[] Tools { get; set; } = Array.Empty<string>();

    protected string[] ToolsIConnected { get; set; } = Array.Empty<string>();

    protected bool IShareWithAllTools { get; set; }

    protected CountryRecord[] Countries { get; } = new[] { "Brazil", "Chile", "United States of America" }
        .Select(name => new CountryRecord(name, new Uri($"https://example.invalid/{name[..2].ToLowerInvariant()}.png"))).ToArray();

    protected BoardAroundYou Board { get; set; } = new(Array.Empty<LeaderboardRow>(), Array.Empty<LeaderboardRow>(), true, null, new PlayerFigures(), Array.Empty<Name>());

    protected string[] Logins { get; set; } = { "Discord" };

    protected Guid? Token { get; set; }

    protected PendingAccountDeletion? Leaving { get; set; }

    protected User Me { get; set; } = new(MyId, Name.From("NIGHTJAR"), true, Name.From("NIGHTJAR #0001"),
        new Uri("https://example.invalid/nightjar.png"), Name.From("Brazil"));

    protected AccountTestBase()
    {
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(c => c.User).Returns(() => Me);
        UiSettings.Setup(u => u.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(MixEnum.Phoenix2);
        UiSettings.Setup(u => u.GetSetting(It.IsAny<string>(), It.IsAny<CancellationToken>(), It.IsAny<Guid?>()))
            .ReturnsAsync((string key, CancellationToken _, Guid? _) => Settings.GetValueOrDefault(key));
        UiSettings.Setup(u => u.SetSetting(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback((string key, string value, CancellationToken _) => Settings[key] = value).Returns(Task.CompletedTask);
        UiSettings.Setup(u => u.ClearSetting(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback((string key, CancellationToken _) => Settings.Remove(key)).Returns(Task.CompletedTask);

        Mediator.Setup(m => m.Send(It.IsAny<GetUserUiSettingsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new Dictionary<string, string>(Settings, StringComparer.OrdinalIgnoreCase));
        Mediator.Setup(m => m.Send(It.IsAny<GetToolsReadingMeQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new ToolsReadingMe(IShareWithAllTools, ToolsIConnected.Select(tool => new ToolReadingMe(tool, true)).Concat(Tools.Select(tool => new ToolReadingMe(tool, false))).ToArray()));
        Mediator.Setup(m => m.Send(It.IsAny<GetExternalLoginsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => Logins.Select(login => new ExternalLoginRecord(login, "made-up")).ToArray());
        Mediator.Setup(m => m.Send(It.IsAny<GetUserApiTokenQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(() => Token);
        Mediator.Setup(m => m.Send(It.IsAny<GetPendingAccountDeletionQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(() => Leaving);
        Mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<ScoreTracker.SharedKernel.Models.Chart>());
        Mediator.Setup(m => m.Send(It.IsAny<GetPhoenixRecordsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<RecordedPhoenixScore>());
        Mediator.Setup(m => m.Send(It.IsAny<GetMyCommunitiesQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<CommunityOverviewRecord>());
        Mediator.Setup(m => m.Send(It.IsAny<GetMyToolConnectionsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<PlayerToolConnectionRecord>());
        Mediator.Setup(m => m.Send(It.IsAny<GetMixesWithScoresQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<MixScoreCount>());
        Mediator.Setup(m => m.Send(It.IsAny<GetScoreSessionsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<ScoreSessionRecord>());

        Mediator.Setup(m => m.Send(It.IsAny<GetBrokenRecordCountsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<BrokenRecordCount>());
        Mediator.Setup(m => m.Send(It.IsAny<GetCountryImagesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IRequest<IReadOnlyDictionary<Name, Uri>> query, CancellationToken _) => Countries.Where(country => ((GetCountryImagesQuery)query).Countries.Contains(country.Name)).ToDictionary(country => country.Name, country => country.ImagePath));
        Mediator.Setup(m => m.Send(It.IsAny<GetCountriesQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(Countries);
        Mediator.Setup(m => m.Send(It.IsAny<GetBoardAroundYouQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IRequest<BoardAroundYou> query, CancellationToken _) => Board with { SeesYou = ((GetBoardAroundYouQuery)query).IsPublic || ((GetBoardAroundYouQuery)query).Eyes.Whose != WhoseEyes.Anyone });
        Mediator.Setup(m => m.Send(It.IsAny<GetPeerSourceCatalogQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(PeerSourceCatalog.Empty);
        Mediator.Setup(m => m.Send(It.IsAny<GetTop50ForPlayerQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<RecordedPhoenixScore>());
        Mediator.Setup(m => m.Send(It.IsAny<GetMyPeersInCountsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(PeersInCounts.Empty);
        Mediator.Setup(m => m.Send(It.IsAny<GetPeerStandingsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new Dictionary<Guid, PeerStanding>());

        Services.AddSingleton<TimeProvider>(Clock);
        Services.AddSingleton(Mock.Of<IUserRepository>(u => u.GetCountries(It.IsAny<CancellationToken>()) == Task.FromResult(Enumerable.Empty<CountryRecord>())));
        Services.AddMemoryCache();
        Services.AddSingleton<AccountProofService>();
        this.RenderInteractive();
        Script = JSInterop.SetupModule("./js/account.js");
        Script.Mode = JSRuntimeMode.Loose;
        TheWindowIs(wide: true);
        Toggles.Set(FeatureToggle.AccountPage, FeatureState.Live);
    }

    protected static LeaderboardRow Row(int place, string name, PlayerFigures figures, string? country = null) => new(place,
        new User(Guid.NewGuid(), Name.From(name), true, null, new Uri($"https://example.invalid/{name}.png"), country), new PlayerVisibility(true, false, true, false, Array.Empty<Name>()), 0, figures);

    protected void TheWindowIs(bool wide) => Script.Setup<bool>("start", _ => true).SetResult(wide);

    protected IRenderedComponent<AccountOfToday> Open(string address = "/Account")
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo(address);
        return RenderComponent<AccountOfToday>();
    }

    protected FakeNavigationManager Nav => Services.GetRequiredService<FakeNavigationManager>();
}
