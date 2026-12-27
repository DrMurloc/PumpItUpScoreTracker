using Microsoft.Extensions.Caching.Memory;
using Moq;
using ScoreTracker.Communities.Domain;
using ScoreTracker.Communities.Infrastructure;
using ScoreTracker.Data.Repositories;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Domain;
using ScoreTracker.PlayerProgress.Infrastructure;
using ScoreTracker.ScoreLedger.Infrastructure;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.Integration.Fixtures;
using ScoreTracker.Tests.Integration.TestData;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class ActivityReadsTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Now = new(2026, 12, 22, 20, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Since = Now.AddDays(-35);
    private static readonly CancellationToken None = CancellationToken.None;

    private readonly SqlServerFixture _fixture;
    private readonly TestDataSeeder _seed;

    public ActivityReadsTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
        _seed = new TestDataSeeder(_fixture.DbContextFactory);
    }

    public Task InitializeAsync() => _fixture.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    private EFScoreSessionRepository Stored() => new(_fixture.DbContextFactory);
    private EFPlayerMilestoneRepository Milestones() => new(_fixture.DbContextFactory);
    private EFPlayerHighlightRepository Highlights() => new(_fixture.DbContextFactory);
    private EFCommunityHighlightRepository Offered() => new(_fixture.DbContextFactory);

    private EFCommunitiesRepository Communities() =>
        new(_fixture.DbContextFactory, Mock.Of<IPlayerStatsReader>(), Mock.Of<IScoreReader>(),
            new MemoryCache(new MemoryCacheOptions()), Mock.Of<IDateTimeOffsetAccessor>(d => d.Now == Now));

    private async Task<Guid> Import(Guid player, DateTimeOffset startedAt, int passes, int upscores = 0,
        MixEnum mix = MixEnum.Phoenix2, string source = "officialImport")
    {
        var id = Guid.NewGuid();
        await Stored().Open(id, player, mix, source, null, null, startedAt);
        if (passes + upscores > 0) await Stored().Touch(id, startedAt.AddMinutes(3), passes, upscores);
        return id;
    }

    private async Task Played(Guid player, DateTimeOffset at, MixEnum mix, Guid? session = null) =>
        await new EFScoreJournalRepository(_fixture.DbContextFactory).Append(new ScoreJournalEntry(at, "officialImport",
            player, await _seed.SeedChartAsync(), PhoenixScore.From(950000), PhoenixPlate.SuperbGame, false, mix, session), None);

    private async Task<IReadOnlyList<PlayedSession>> Read(MixEnum mix = MixEnum.Phoenix2) =>
        (await new EFPlayedSessionReader(_fixture.DbContextFactory).GetSessionsSince(mix, Since))
        .OrderBy(session => session.LastActivityAt).ToArray();

    private Task Made(string name, CommunityPrivacyType privacy, bool isRegional, params CommunityMember[] members) =>
        Communities().SaveCommunity(new Community(name, isRegional ? Guid.Empty : members[0].UserId, privacy, members,
            [], new Dictionary<Guid, DateOnly?>(), isRegional, Community.DefaultAdminPermissionsSeed, null), None);

    private static CommunityMember In(Guid player, CommunityRole role = CommunityRole.Member) =>
        new(player, role, CommunityPermission.None, null, Now);

    [Fact]
    [Trait("Verifies", "ACTIVITY-001")]
    public async Task AnEveningOfImportsIsOneSessionAtItsLastActivity()
    {
        var player = await _seed.SeedUserAsync();
        await Import(player, Now.AddDays(-60), 900);
        var first = await Import(player, Now.AddDays(-2), 4, 1);
        var second = await Import(player, Now.AddDays(-2).AddHours(7), 6, 2, source: "manual");
        await Import(player, Now.AddDays(-1), 3);
        await Import(player, Now.AddDays(-2), 50, mix: MixEnum.Phoenix);

        var sessions = await Read();

        Assert.Equal(2, sessions.Count);
        Assert.Equal((10, 3, false), (sessions[0].NewPasses, sessions[0].Upscores, sessions[0].IsFirst));
        Assert.Equal(new[] { first, second }.Order(), sessions[0].StoredSessionIds.Order());
        Assert.Equal(Now.AddDays(-2).AddHours(7).AddMinutes(3), sessions[0].LastActivityAt);
        Assert.Equal(player, sessions[0].UserId);
    }

    [Fact]
    [Trait("Verifies", "ACTIVITY-004")]
    public async Task TheFirstSessionIsTheFirstEverWithAPlayInIt()
    {
        var (old, fresh) = (await _seed.SeedUserAsync("Old"), await _seed.SeedUserAsync("Fresh"));
        await Import(old, Now.AddDays(-90), 900);
        await Import(old, Now.AddDays(-3), 5);
        await Import(fresh, Now.AddDays(-6), 0);
        await Import(fresh, Now.AddDays(-5), 700, mix: MixEnum.Phoenix);
        await Import(fresh, Now.AddDays(-4), 800);
        await Import(fresh, Now.AddDays(-2), 8);

        Assert.Equal(new[] { (fresh, 800, true), (old, 5, false), (fresh, 8, false) },
            (await Read()).Select(session => (session.UserId, session.NewPasses, session.IsFirst)));
    }

    [Fact]
    [Trait("Verifies", "ACTIVITY-004")]
    public async Task WhoeverPlayedTheMixBeforeSessionsWereKeptIsNoNewcomer()
    {
        var (returning, fresh) = (await _seed.SeedUserAsync("Returning"), await _seed.SeedUserAsync("Fresh"));
        await Played(returning, Now.AddYears(-2), MixEnum.Phoenix);
        await Played(fresh, Now.AddYears(-2), MixEnum.Phoenix2);
        await Import(returning, Now.AddDays(-3), 90, mix: MixEnum.Phoenix);
        await Import(returning, Now.AddDays(-3), 700);
        var session = await Import(fresh, Now.AddDays(-2), 800, mix: MixEnum.Phoenix);
        await Played(fresh, Now.AddDays(-9), MixEnum.Phoenix, session);

        Assert.Equal(new[] { (returning, 90, false), (fresh, 800, true) },
            (await Read(MixEnum.Phoenix)).Select(read => (read.UserId, read.NewPasses, read.IsFirst)));
        Assert.True(Assert.Single(await Read()).IsFirst);
    }

    [Fact]
    public async Task AnImportThatFoundNoPlayIsNoSessionAndOneWithoutANewBestIs()
    {
        var player = await _seed.SeedUserAsync();
        await Import(player, Now.AddDays(-3), 0);
        var replayed = await Import(player, Now.AddDays(-2), 0);
        await Played(player, Now.AddDays(-2), MixEnum.Phoenix2, replayed);

        Assert.Equal(replayed, Assert.Single(Assert.Single(await Read()).StoredSessionIds));
    }

    [Fact]
    [Trait("Verifies", "ACTIVITY-003")]
    public async Task ASessionsMilestonesAreSummedInOneRowAKind()
    {
        var (player, session) = (Guid.NewGuid(), Guid.NewGuid());
        PlayerMilestoneWrite Title(string title) => new(MilestoneKind.TitleCompleted, session, Now, Title: title);
        await Milestones().Append(MixEnum.Phoenix2, player,
        [
            Title("[S] ADVANCED LV.6"), Title("[S] ADVANCED LV.7"), Title("[S] ADVANCED LV.7"), Title("BEGINNER"),
            new(MilestoneKind.FolderPassLamp, session, Now, Detail: "S12"),
            new(MilestoneKind.PumbilityGain, session, Now, 16_000.25, 16_100.5),
            new(MilestoneKind.PumbilityGain, session, Now.AddMinutes(30), 16_100.5, 16_250.75),
            new(MilestoneKind.TitleProgress, session, Now, 0.1, 0.4, "[S] ADVANCED LV.8"),
            new(MilestoneKind.WeeklyPlacement, null, Now, NewValue: 3, Title: "Some Song"),
            new(MilestoneKind.PumbilityGain, Guid.NewGuid(), Since.AddDays(-1), 1, 2)
        ], None);
        await Milestones().Append(MixEnum.Phoenix, player, [Title("INTERMEDIATE LV.1")], None);

        var sums = (await Milestones().GetSessionSums(MixEnum.Phoenix2, Since,
                [MilestoneKind.TitleCompleted, MilestoneKind.FolderPassLamp, MilestoneKind.PumbilityGain], ["BEGINNER"], None))
            .ToDictionary(sum => sum.Kind);

        Assert.All(sums.Values, sum => Assert.Equal((player, session), (sum.UserId, sum.SessionId)));
        Assert.Equal(3, sums.Count);
        Assert.Equal(2, sums[MilestoneKind.TitleCompleted].Titles);
        Assert.Equal(1, sums[MilestoneKind.FolderPassLamp].Details);
        Assert.Equal((250.5, 16_000.25, 16_250.75), (sums[MilestoneKind.PumbilityGain].Rose,
            sums[MilestoneKind.PumbilityGain].From, sums[MilestoneKind.PumbilityGain].To));
    }

    [Fact]
    public async Task WinsAreReadByWinnerSinceADayAndByBatch()
    {
        var (winner, other) = (Guid.NewGuid(), Guid.NewGuid());
        SignificantWin[] wins = [new(WinKind.BigTitle, TitleName: "[S] ADVANCED LV.7")];
        var (recent, old, theirs) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        await Highlights().Add(recent, winner, MixEnum.Phoenix2, Now, Guid.NewGuid(), wins, None);
        await Highlights().Add(old, winner, MixEnum.Phoenix2, Now.AddDays(-9), Guid.NewGuid(), wins, None);
        await Highlights().Add(theirs, other, MixEnum.Phoenix2, Now.AddDays(-9), Guid.NewGuid(), wins, None);
        await Highlights().Add(Guid.NewGuid(), winner, MixEnum.Phoenix, Now, Guid.NewGuid(), wins, None);
        await Highlights().Add(Guid.NewGuid(), other, MixEnum.Phoenix2, Now, Guid.NewGuid(), wins, None);

        var read = await Highlights().GetForSessions(MixEnum.Phoenix2, Now.AddDays(-7), [winner], [theirs], None);

        Assert.Equal(new[] { recent, theirs }.Order(), read.Select(entry => entry.EventId).Order());
        Assert.Equal(wins, read[0].Wins);
    }

    [Fact]
    [Trait("Verifies", "ACTIVITY-005")]
    public async Task EverybodyIsReadWithWhereTheyLiveAndWithoutTheBanned()
    {
        var users = new EFUserRepository(_fixture.DbContextFactory, new MemoryCache(new MemoryCacheOptions()));
        var oregonian = new User(Guid.NewGuid(), "PlayerOne", false, null, new Uri("https://example.invalid/a.png"),
            "United States of America", State: UsState.From("OR"));
        await users.SaveUser(oregonian);
        var creator = await _seed.SeedUserAsync("PlayerTwo");
        var banned = await _seed.SeedUserAsync("PlayerThree");
        await Made("Example Crew", CommunityPrivacyType.Private, false, In(creator, CommunityRole.Creator), In(oregonian.Id),
            In(banned, CommunityRole.Banned));
        await Made("Oregon", CommunityPrivacyType.Public, true, In(oregonian.Id));

        var everybody = (await Communities().GetEverybody(None)).ToDictionary(community => community.People.Name.ToString());

        var crew = everybody["Example Crew"];
        Assert.Equal(CommunityPrivacyType.Private, crew.Privacy);
        Assert.Equal(new[] { creator, oregonian.Id }.Order(), crew.People.Members.Select(member => member.UserId).Order());
        Assert.Equal(CommunityRole.Creator, crew.People.Find(creator)!.Role);
        Assert.Equal(new CommunityPerson(oregonian.Id, CommunityRole.Member, false, "United States of America", UsState.From("OR")).Homes,
            everybody["Oregon"].People.Members.Single().Homes);
        Assert.False(crew.People.Find(oregonian.Id)!.IsPublic);
        Assert.Equal(PlaceKind.State, everybody["Oregon"].People.Place!.Kind);
    }

    [Fact]
    [Trait("Verifies", "BIGWIN-009")]
    public async Task ABatchIsSharedWhereBothAreMembersNowAndItWasOffered()
    {
        var (reader, winner, stranger) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        await Made("Example Crew", CommunityPrivacyType.Public, false, In(stranger, CommunityRole.Creator), In(winner));
        var before = await Win(winner);
        await Made("Night Crew", CommunityPrivacyType.Public, false, In(reader, CommunityRole.Creator), In(winner));
        var offered = await Win(winner);
        await Win(stranger);

        var shared = await Offered().GetEventsSharedWith(reader, [winner, stranger], MixEnum.Phoenix2, Since, None);

        Assert.Equal(offered, Assert.Single(shared));
        Assert.Empty(await Offered().GetEventsSharedWith(reader, [winner], MixEnum.Phoenix, Since, None));
        Assert.Empty(await Offered().GetEventsSharedWith(reader, [winner], MixEnum.Phoenix2, Now.AddDays(1), None));
        await Made("Night Crew", CommunityPrivacyType.Public, false, In(reader, CommunityRole.Creator));
        Assert.Empty(await Offered().GetEventsSharedWith(reader, [winner], MixEnum.Phoenix2, Since, None));
        await Made("Example Crew", CommunityPrivacyType.Public, false, In(stranger, CommunityRole.Creator), In(winner),
            In(reader, CommunityRole.Banned));
        Assert.DoesNotContain(before, await Offered().GetEventsSharedWith(reader, [winner], MixEnum.Phoenix2, Since, None));
    }

    private async Task<Guid> Win(Guid winner)
    {
        var id = Guid.NewGuid();
        await Offered().AddForUserCommunities(id, winner, MixEnum.Phoenix2, Now, None);
        return id;
    }
}
