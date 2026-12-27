using System.Text.Json;
using AngleSharp.Dom;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Communities.Contracts;
using ScoreTracker.Communities.Contracts.Queries;
using ScoreTracker.Data.Configuration;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.Leaderboards.Contracts;
using ScoreTracker.Leaderboards.Contracts.Queries;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using CommunitiesPage = ScoreTracker.Web.Pages.Communities.Communities;

namespace ScoreTracker.Tests.Components;

public abstract class CommunityMapTestBase : ComponentTestBase
{
    protected static readonly DateTimeOffset Now = new(2026, 12, 22, 20, 0, 0, TimeSpan.Zero);
    protected static readonly DateOnly Today = new(2026, 12, 22);
    protected static readonly Guid MyId = Guid.Parse("4b0c7a1e-59d2-4f7e-9b1a-c2d60e8f3a75");

    private readonly List<CommunityActivityRecord> _communities = [];

    protected CommunityMapTestBase()
    {
        Toggles.Set(FeatureToggle.CommunityMap, FeatureState.Live);
        Toggles.Set(FeatureToggle.Leaderboards, FeatureState.Live);
        Services.AddSingleton(Mock.Of<IUserRepository>());
        Services.AddSingleton(Mock.Of<IDateTimeOffsetAccessor>(clock => clock.Now == Now));
        Services.Configure<DiscordConfiguration>(discord => discord.ClientId = "a-bot");
        UiSettings.Setup(u => u.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(() => Mix);
        Mediator.Setup(m => m.Send(It.IsAny<GetActivityEverywhereQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new ActivityEverywhereRecord(Today, _communities.ToArray(), NotSet));
        Mediator.Setup(m => m.Send(It.IsAny<GetLatestSessionsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(() => Latest);
        Mediator.Setup(m => m.Send(It.IsAny<GetCountriesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Places.All.Where(place => place.IsCountry && place.Name != "Nepal")
                .Select(place => new CountryRecord(place.Name, new Uri($"https://example.invalid/{Uri.EscapeDataString(place.Name)}.png"))).ToArray());
        Mediator.Setup(m => m.Send(It.IsAny<GetPlayerStandingsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new PlayerStandings(MyPlaceInWorld is { } place ? [place] : [], null));
        Mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<Chart>());
    }

    protected MixEnum Mix { get; set; } = MixEnum.Phoenix2;

    protected CountedPlayersRecord? NotSet { get; set; }

    protected LatestSessionRecord[] Latest { get; set; } = [];

    protected PlayerPlace? MyPlaceInWorld { get; set; }

    protected void SignIn(bool isPublic = true, string? country = null, string? state = null)
    {
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(c => c.User).Returns(new User(MyId, Name.From("NIGHTJAR"), isPublic, null,
            new Uri("https://example.invalid/nightjar.png"), country == null ? (Name?)null : Name.From(country), State: state == null ? null : UsState.From(state)));
    }

    protected CommunityActivityRecord Add(string name, int players = 5, ActivityRecord? activity = null, CommunityPrivacyType privacy = CommunityPrivacyType.Public,
        CommunityRole? role = null, bool isAGuest = false, int guests = 0, BoardPlaceRecord? yours = null, DateTimeOffset? last = null, Dictionary<string, int>? homes = null)
    {
        var made = new CommunityActivityRecord(Guid.NewGuid(), Name.From(name), Places.Of(name, Places.Named(name.Replace(" (Region)", "")) != null), privacy,
            new CountedPlayersRecord(players, activity ?? Of()), players, guests, homes ?? [], last, role, isAGuest, yours);
        _communities.Add(made);
        return made;
    }

    protected void Take(string name)
    {
        _communities.RemoveAll(community => community.Name == name);
    }

    protected static ActivityRecord Of(double played = 0, double titles = 0, double pumbility = 0, double passes = 0, double folders = 0, double levels = 0)
    {
        var week = new ActivityMoment(new[] { played, titles, pumbility, passes, folders, levels }
            .Select(sum => new ActivityCount(sum, 0, sum > 0 ? (int)Math.Max(1, played) : 0)).ToArray());
        var nothing = new ActivityMoment(Enumerable.Repeat(new ActivityCount(0, 0, 0), 6).ToArray());
        return new ActivityRecord(week, Enumerable.Repeat(week, 1).Concat(Enumerable.Repeat(nothing, 27)).ToArray());
    }

    protected static LatestSessionRecord Session(string player, DateTimeOffset at, string[] isIn, double[]? sums = null, bool isPublic = true, bool isFirst = false,
        string? country = null, string? state = null, Guid? id = null, params SignificantWin[] wins)
    {
        return new LatestSessionRecord(new SessionPlayerRecord(id ?? new Guid(System.Security.Cryptography.MD5.HashData(System.Text.Encoding.UTF8.GetBytes(player))), Name.From(player),
                new Uri("https://example.invalid/face.png"), isPublic, country == null ? (Name?)null : Name.From(country), state == null ? null : UsState.From(state),
                isIn.Select(Name.From).ToArray()),
            at, DateOnly.FromDateTime(at.UtcDateTime), isFirst, 0, sums ?? [1, 0, 0, 3, 0, 0], wins);
    }

    protected IRenderedComponent<CommunitiesPage> Open(string address = "/Communities")
    {
        Services.GetRequiredService<Bunit.TestDoubles.FakeNavigationManager>().NavigateTo(address);
        this.RenderInteractive();
        return RenderComponent<CommunitiesPage>();
    }

    protected static IElement Card(IRenderedFragment page, string name)
    {
        return page.FindAll("[data-cm-card]").Single(card => card.GetAttribute("aria-label") == name);
    }

    protected static string[] Buttons(IElement of)
    {
        return of.QuerySelectorAll(".piu-actions .piu-btn").Where(button => button.Closest(".ask") == null).Select(button => button.TextContent.Trim()).ToArray();
    }

    protected static JsonElement Numbers(IRenderedFragment page)
    {
        return JsonDocument.Parse(page.Find("[data-cm-numbers]").GetAttribute("data-cm-numbers")!).RootElement;
    }

    protected static JsonElement Group(IRenderedFragment page, string key)
    {
        return Numbers(page).GetProperty("groups").EnumerateArray().Single(group => group.GetProperty("key").GetString() == key);
    }
}
