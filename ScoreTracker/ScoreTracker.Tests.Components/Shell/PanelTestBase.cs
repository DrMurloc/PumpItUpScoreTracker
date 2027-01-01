using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Communities.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.Components.Search;
using ScoreTracker.Web.Services;
using ScoreTracker.Web.Services.Navigation;
using ScoreTracker.Web.Services.Search;
using ScoreTracker.Web.Services.UiNotifications;

namespace ScoreTracker.Tests.Components.Shell;

public abstract class PanelTestBase : ComponentTestBase
{
    protected static readonly User PlayerSix = new(Guid.Parse("66666666-6666-6666-6666-666666666666"), "PlayerSix", true,
        "EXAMPLE", new Uri("https://piu.test/six.png"), null);

    private readonly Mock<IDateTimeOffsetAccessor> _clock = new();

    protected PanelTestBase()
    {
        _clock.SetupGet(c => c.Now).Returns(new DateTimeOffset(2026, 12, 24, 15, 0, 0, TimeSpan.Zero));
        CultureInfo.CurrentUICulture = CultureInfo.CurrentCulture = new CultureInfo("en-US");
        foreach (var toggle in Enum.GetValues<FeatureToggle>()) Toggles.Set(toggle, FeatureState.Live);
        Mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((GetChartsQuery q, CancellationToken _) => new[] { ChartSlugsTests.BuildChart(song: "Gargoyle", mix: q.Mix) });
        Mediator.Setup(m => m.Send(It.IsAny<GetTranslatedSongNamesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Name, Name>());
        Mediator.Setup(m => m.Send(It.IsAny<GetPublicCommunitiesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<CommunityOverviewRecord>());
        GivenLevels(22.4, 22.6);
        GivenCommunities();
        Services.AddSingleton(SearchDestinationsBuilderTests.Texts);
        Services.AddMemoryCache();
        Services.AddScoped<SearchFiles>().AddScoped<PanelModelFactory>().AddSingleton(_clock.Object).AddSingleton<AdminNews>();
        Services.AddSingleton(Mock.Of<IImportCredentialClientStore>()).AddSingleton<IUiNotificationHub, UiNotificationHub>()
            .AddScoped<BrokenScorePreference>().AddTransient<ScoreImport>();
    }

    protected void GivenCommunities(params (string Name, int Members)[] communities)
    {
        Mediator.Setup(m => m.Send(It.IsAny<GetMyCommunitiesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(communities.Select(c =>
                new CommunityOverviewRecord(c.Name, CommunityPrivacyType.Private, c.Members, false, Guid.NewGuid())).ToArray());
    }

    protected void GivenLevels(double singles, double doubles)
    {
        Mediator.Setup(m => m.Send(It.IsAny<GetPlayerStatsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((GetPlayerStatsQuery q, CancellationToken _) =>
                new PlayerStatsRecord(q.UserId, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, singles, doubles));
    }

    protected Task<PanelModel> BuildAsync(MixEnum mix = MixEnum.Phoenix2, bool isSignedIn = true, string address = "/About",
        bool hasRecap = false, string? lastFolder = null, params TournamentRecord[] tournaments)
    {
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(isSignedIn);
        CurrentUser.SetupGet(c => c.User).Returns(PlayerSix);
        return Services.GetRequiredService<PanelModelFactory>().BuildAsync(new ShellViewModel(isSignedIn,
            isSignedIn ? PlayerSix.Id : null, "https://piu.test/six.png", mix, mix,
            hasRecap, tournaments, address.Split('?')[0], address) { LastFolder = lastFolder });
    }

    protected static TournamentRecord Tournament(string name, TournamentType type = TournamentType.Match, string? link = null,
        bool isMoM = false, Guid? id = null)
    {
        return new TournamentRecord(id ?? Guid.NewGuid(), name, 8, type, "Remote", true, link == null ? null : new Uri(link),
            null, null, isMoM);
    }

    protected static string[] Names(PanelModel model, DestinationGroup group)
    {
        return model.Menu[group].Select(entry => entry.Name).ToArray();
    }
}
