using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.Extensions.Caching.Memory;
using Moq;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Contracts.Queries;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.Rivals.Application;
using ScoreTracker.Rivals.Contracts;
using ScoreTracker.Rivals.Contracts.Queries;
using ScoreTracker.Rivals.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class PeersInCountsTests
{
    private const int Mine = 980_000;

    private static readonly Guid Me = Guid.NewGuid();
    private static readonly Guid Club = Guid.NewGuid();
    private static readonly Guid Country = Guid.NewGuid();
    private static readonly Guid World = Guid.NewGuid();
    private static readonly Guid GhostEdge = Guid.NewGuid();
    private static readonly DateTimeOffset At = new(2026, 9, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly PeerSourceSelection Everybody = new(true, true, true, new HashSet<Guid> { Club, Country, World });

    private readonly Mock<IChartRepository> _charts = new();
    private readonly Mock<ICommunityReader> _communities = new();
    private readonly Mock<ICurrentUserAccessor> _currentUser = new();
    private readonly Mock<IMediator> _mediator = new();
    private readonly Mock<IRivalRepository> _rivals = new();
    private readonly Mock<IScoreReader> _scores = new();
    private readonly Mock<IPlayerStatsReader> _stats = new();
    private readonly Mock<IUserReader> _users = new();
    private readonly Mock<IOfficialPlacementReader> _official = new();
    private readonly Dictionary<string, Guid> _players = new();
    private readonly List<(Guid Player, Guid Chart, int Score)> _passes = new();
    private readonly List<(Guid, Guid)> _broken = new();
    private readonly List<RivalEdge> _edges = new();
    private readonly List<Guid> _band = new();
    private readonly Dictionary<Guid, List<Guid>> _members = new() { [Club] = new(), [Country] = new(), [World] = new() };
    private readonly List<PeerVoice> _pumbility = new();
    private readonly List<Chart> _all = new();
    private readonly PeerStandingReader _reader;

    public PeersInCountsTests()
    {
        _currentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        _currentUser.SetupGet(c => c.User).Returns(new UserBuilder().WithId(Me).Build());
        _mediator.Setup(m => m.Send(It.Is<GetPumbilityPeersQuery>(q => q.ChartType == ChartType.Single), It.IsAny<CancellationToken>())).ReturnsAsync(() => _pumbility.ToArray());
        _mediator.Setup(m => m.Send(It.Is<GetPumbilityPeersQuery>(q => q.ChartType != ChartType.Single), It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<PeerVoice>());
        _mediator.Setup(m => m.Send(It.IsAny<ResolveOfficialPlayersQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new OfficialPlayerResolution("PUMPKING#1", null, null, true) });
        _mediator.Setup(m => m.Send(It.IsAny<GetOfficialScoresForTagsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new OfficialTagScores(At, new[] { new OfficialTagScore("PUMPKING#1", _all[0].Id, 1, 998_000) }));
        _official.Setup(o => o.GetBoardScoresOn(It.IsAny<MixEnum>(), It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new BoardScoreReadings(At, new[] { new BoardScoreReading(7, _all[0].Id, 21, 991_000) }));
        _charts.Setup(c => c.GetCharts(It.IsAny<MixEnum>(), null, null, It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum _, DifficultyLevel? _, ChartType? _, IEnumerable<Guid>? ids, CancellationToken _) => _all.Where(chart => ids!.Contains(chart.Id)).ToArray());
        _rivals.Setup(r => r.GetRivalsOwnedBy(Me, It.IsAny<CancellationToken>())).ReturnsAsync(() => _edges.ToArray());
        _users.Setup(u => u.GetUsers(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IEnumerable<Guid> ids, CancellationToken _) => ids.Select(id => new UserBuilder().WithId(id).Build()).ToArray());
        _users.Setup(u => u.GetPublicUserIds(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyCollection<Guid> among, CancellationToken _) => among.ToArray());
        _communities.Setup(c => c.GetUserCommunities(Me, It.IsAny<CancellationToken>())).ReturnsAsync(new[]
        {
            new CommunityOverviewRecord("World", CommunityPrivacyType.Public, 9, true, World), new CommunityOverviewRecord("Brazil", CommunityPrivacyType.Public, 9, true, Country),
            new CommunityOverviewRecord("NorCal Pump", CommunityPrivacyType.Private, 9, false, Club)
        });
        _communities.Setup(c => c.GetMembers(It.IsAny<Name>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Name name, CancellationToken _) => _members[name == "World" ? World : name == "Brazil" ? Country : Club].ToArray());
        _stats.Setup(s => s.GetStats(It.IsAny<MixEnum>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum _, Guid id, CancellationToken _) => new PlayerStatsRecord(id, 1000, 21, 100, 0, 0, 800, 900000, 21, 800, 900000, 21, 700, 880000, 20, 21.3, 21.3, 20.3));
        _stats.Setup(s => s.GetPlayersByCompetitiveRange(It.IsAny<MixEnum>(), It.IsAny<ChartType?>(), It.IsAny<double>(), .5, It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum _, ChartType? type, double _, double _, CancellationToken _) => type == ChartType.Single ? _band.ToArray() : _band.Take(1).ToArray());
        _scores.Setup(s => s.GetPlayerScores(It.IsAny<MixEnum>(), It.IsAny<IEnumerable<Guid>>(), It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum _, IEnumerable<Guid> players, IEnumerable<Guid> charts, CancellationToken _) => _passes.Where(pass => players.Contains(pass.Player) && charts.Contains(pass.Chart))
                .Select(pass => new UserPhoenixScore(pass.Player, pass.Chart, "a peer", PhoenixScore.From(pass.Score), null, false)).ToArray());
        _scores.Setup(s => s.GetBrokenBests(It.IsAny<MixEnum>(), It.IsAny<IEnumerable<Guid>>(), It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>())).ReturnsAsync(() => _broken.ToArray());
        _reader = new PeerStandingReader(_rivals.Object, new RivalSubjectResolver(_users.Object, _mediator.Object), new RivalScoreReader(_scores.Object, _mediator.Object), _communities.Object,
            _stats.Object, _scores.Object, _charts.Object, _users.Object, Mock.Of<IPlayerVisibilityReader>(), _mediator.Object, _currentUser.Object, new MemoryCache(new MemoryCacheOptions()), _official.Object);
    }

    private Chart AChart(ChartType type = ChartType.Single)
    {
        var chart = new ChartBuilder().WithType(type).WithLevel(21).Build();
        _all.Add(chart);
        return chart;
    }

    private Guid Player(string name) => _players.TryGetValue(name, out var id) ? id : _players[name] = Guid.NewGuid();

    private void Rivals(params string[] names) => _edges.AddRange(names.Select(name => new RivalEdge(Guid.NewGuid(), Me, Player(name), null, At)));

    private void Passed(Chart chart, params (string Player, int Score)[] passes) => _passes.AddRange(passes.Select(pass => (Player(pass.Player), chart.Id, pass.Score)));

    private Chart AnyMixOfPeers()
    {
        var chart = AChart();
        Rivals("rival", "rival in the club");
        _edges.Add(new RivalEdge(GhostEdge, Me, null, "PUMPKING#1", At));
        _members[Club].AddRange(new[] { Me, Player("clubmate"), Player("rival in the club"), Player("clubmate from here") });
        _members[Country].AddRange(new[] { Me, Player("countryman"), Player("clubmate from here") });
        _members[World].AddRange(new[] { Me, Player("clubmate"), Player("countryman"), Player("stranger"), Player("broke it"), Player("never played it"), Player("peer") });
        _band.AddRange(new[] { Me, Player("peer"), Player("broke it"), Player("rival") });
        _pumbility.AddRange(new[] { PeerVoice.Account(Player("peer")), PeerVoice.FromBoard(7, "ONTHEBOARD") });
        _broken.AddRange(new[] { (Player("broke it"), chart.Id), (Player("rival"), chart.Id), (Me, chart.Id) });
        Passed(chart, ("rival", 975_500), ("rival in the club", 1_000_000), ("clubmate", Mine), ("clubmate from here", 640_000), ("countryman", 981_000), ("stranger", 1_000_000), ("peer", 979_999));
        _passes.Add((Me, chart.Id, Mine));
        return chart;
    }

    private Task<PeersInCounts> Ask(PeerSourceSelection? ticked = null, params (Chart Chart, int Score)[] mine) =>
        _reader.Handle(new GetMyPeersInCountsQuery(MixEnum.Phoenix2, mine.Select(score => new ScoreOnChart(score.Chart.Id, score.Score)).ToArray(), ticked ?? Everybody), CancellationToken.None);

    private static IEnumerable<PeerSourceSelection> EveryTick()
    {
        var communities = new[] { Club, Country, World };
        return Enumerable.Range(0, 64).Select(bits => new PeerSourceSelection((bits & 1) > 0, (bits & 2) > 0, (bits & 4) > 0, communities.Where((_, at) => (bits & (8 << at)) > 0).ToHashSet()));
    }

    [Fact]
    [Trait("Verifies", "PEERS-007")]
    [Trait("Verifies", "PEERS-022")]
    public async Task WhateverIsTickedTheWindowSaysWhatEveryOtherPageSays()
    {
        var chart = AnyMixOfPeers();
        var onChart = (await Ask(null, (chart, Mine))).OnChart!;

        foreach (var ticked in EveryTick())
        {
            var elsewhere = (await _reader.GetStandingsForScores(Me, MixEnum.Phoenix2, new[] { new ScoreOnChart(chart.Id, Mine) }, ticked)).Values.SingleOrDefault();
            var here = onChart.Among(ticked);

            Assert.Equal(elsewhere?.Sources, here?.Sources);
            Assert.Equal(elsewhere == null ? null : elsewhere with { Sources = Array.Empty<PeerStandingSource>() }, here == null ? null : here with { Sources = Array.Empty<PeerStandingSource>() });
            Assert.Equal(here?.Passed ?? 0, onChart.StepByStep(ticked).Sum(step => step.All));
        }
    }

    [Fact]
    [Trait("Verifies", "PEERS-005")]
    public async Task WhateverIsTickedThePeersAreCountedOnceForSinglesAndForDoubles()
    {
        var chart = AnyMixOfPeers();
        var counts = await Ask(null, (chart, Mine));
        var catalog = await _reader.Handle(new GetPeerSourceCatalogQuery(MixEnum.Phoenix2), CancellationToken.None);

        Assert.Equal(catalog.Options.Select(option => (option.Kind, option.Available, option.SinglesMembers.Count, option.DoublesMembers.Count, option.BoardOnlyRivals)),
            counts.Sources.Select(source => (source.Source.Kind, source.Available, source.Singles, source.Doubles, source.BoardOnly)));
        foreach (var ticked in EveryTick())
        {
            var options = catalog.Options.Where((_, at) => counts.Sources[at].Source.IsTickedIn(ticked)).ToArray();

            Assert.Equal(options.SelectMany(option => option.SinglesMembers).Distinct().Count(), Together(counts.Singles));
            Assert.Equal(options.SelectMany(option => option.DoublesMembers).Distinct().Count(), Together(counts.Doubles));

            int Together(IReadOnlyList<PeerCrowd> crowds) => crowds.Where(crowd => crowd.In.Any(at => counts.Sources[at].Source.IsTickedIn(ticked))).Sum(crowd => crowd.Players);
        }
    }

    [Fact]
    [Trait("Verifies", "PEERS-022")]
    public void TheAnswerHasRoomForNothingButCounts()
    {
        var known = new[] { typeof(int), typeof(bool), typeof(PeerSourceKind) };
        var allowed = new HashSet<string>
        {
            $"{nameof(PeersOnChart)}.{nameof(PeersOnChart.ChartId)}", $"{nameof(PeersOnChart)}.{nameof(PeersOnChart.OfficialAsOf)}",
            $"{nameof(PeerSource)}.{nameof(PeerSource.CommunityId)}", $"{nameof(PeerSource)}.{nameof(PeerSource.Name)}"
        };
        var (seen, left, others) = (new HashSet<Type>(), new Queue<Type>(new[] { typeof(PeersInCounts) }), new List<string>());
        while (left.TryDequeue(out var type))
        {
            if (!seen.Add(type)) continue;
            foreach (var property in type.GetProperties().Where(property => property.GetMethod!.IsPublic && !property.GetMethod.IsStatic))
            {
                var held = Held(property.PropertyType);
                if (known.Contains(held) || allowed.Contains($"{type.Name}.{property.Name}")) continue;
                if (held.Namespace == typeof(PeersInCounts).Namespace) left.Enqueue(held);
                else others.Add($"{type.Name}.{property.Name} is a {held.Name}");
            }
        }

        Assert.True(others.Count == 0, "No name, id or score of a peer leaves the query. This could carry one: " + string.Join(", ", others));
        Assert.Contains(typeof(PeerCrowdOnChart), seen);

        static Type Held(Type type) => typeof(IEnumerable).IsAssignableFrom(type) && type.IsGenericType ? Held(type.GetGenericArguments()[0]) : Nullable.GetUnderlyingType(type) ?? type;
    }

    [Fact]
    [Trait("Verifies", "PEERS-022")]
    public async Task APeersScoreIsOnlyItsStep()
    {
        var chart = AnyMixOfPeers();
        var steps = (await Ask(null, (chart, Mine))).OnChart!.StepByStep(Everybody);

        Assert.Equal(new Dictionary<int, PeersAtAStep>
        {
            [0] = new(1, 0, 0), [37] = new(0, 1, 0), [39] = new(0, 0, 1), [40] = new(1, 0, 1), [45] = new(0, 0, 1), [49] = new(0, 2, 1)
        }, steps.Select((step, at) => (step, at)).Where(each => each.step.All > 0).ToDictionary(each => each.at, each => each.step));
        Assert.Equal(PeersOnChart.Steps, steps.Count);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(899_999, 0)]
    [InlineData(901_999, 0)]
    [InlineData(902_000, 1)]
    [InlineData(998_000, 49)]
    [InlineData(1_000_000, 49)]
    public void AScoreHasOneOfFiftySteps(int score, int step)
    {
        Assert.Equal(step, PeersOnChart.StepOf(score));
    }

    [Fact]
    [Trait("Verifies", "PEERS-022")]
    public async Task ACountrysAndTheWorldsMembersHaveNoColorOfTheirOwn()
    {
        var chart = AChart();
        _members[Country].Add(Player("countryman"));
        _members[World].Add(Player("stranger"));
        Passed(chart, ("countryman", 970_000), ("stranger", 970_000));

        var steps = (await Ask(null, (chart, Mine))).OnChart!.StepByStep(Everybody);

        Assert.Equal(new PeersAtAStep(0, 0, 2), steps[35]);
    }

    [Fact]
    [Trait("Verifies", "PEERS-022")]
    public async Task TheScoreShownIsOneThatManyPeersPassedAndHasPeersOnBothSides()
    {
        var (first, last, few, many) = (AChart(), AChart(), AChart(), AChart());
        _band.AddRange(new[] { "a", "b", "c", "d" }.Select(Player));
        Passed(first, ("a", 900_000), ("b", 900_000), ("c", 900_000), ("d", 900_000));
        Passed(last, ("a", 990_000), ("b", 990_000), ("c", 990_000), ("d", 990_000));
        Passed(few, ("a", 990_000), ("b", 900_000));
        Passed(many, ("a", 990_000), ("b", 900_000), ("c", 900_000));

        Assert.Equal(many.Id, (await Ask(PeerSourceSelection.Default, (first, Mine), (last, Mine), (few, Mine), (many, Mine))).OnChart!.ChartId);
        Assert.Equal(first.Id, (await Ask(PeerSourceSelection.Default, (first, Mine), (last, Mine))).OnChart!.ChartId);
    }

    [Fact]
    [Trait("Verifies", "PEERS-022")]
    public async Task WithNobodyTickedOrNobodyOfThemOnItTheScoreShownIsOneThatTheOthersPassed()
    {
        var (alone, passed) = (AChart(), AChart());
        Rivals("rival");
        _band.AddRange(new[] { "a", "b" }.Select(Player));
        Passed(passed, ("a", 990_000), ("b", 900_000));

        foreach (var ticked in new[] { PeerSourceSelection.Nothing, new PeerSourceSelection(true, false, false, new HashSet<Guid>()) })
            Assert.Equal(passed.Id, (await Ask(ticked, (alone, Mine), (passed, Mine))).OnChart!.ChartId);
    }

    [Fact]
    [Trait("Verifies", "PEERS-010")]
    public async Task FiftyScoresAreReadForTheTickedAloneTheOneShownForEverybodyAndBothFromMemoryTheNextTime()
    {
        AnyMixOfPeers();
        var mine = Enumerable.Range(0, 50).Select(_ => (AChart(), Mine)).ToArray();

        await Ask(PeerSourceSelection.Default, mine);
        await Ask(PeerSourceSelection.Default, mine);

        Assert.Equal(new[] { (3, 50), (9, 1) }, _scores.Invocations.Where(call => call.Method.Name == nameof(IScoreReader.GetPlayerScores))
            .Select(call => (((IEnumerable<Guid>)call.Arguments[1]).Count(id => id != Me), ((IEnumerable<Guid>)call.Arguments[2]).Count())));
        _scores.Verify(s => s.GetBrokenBests(It.IsAny<MixEnum>(), It.IsAny<IEnumerable<Guid>>(), It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
        _communities.Verify(c => c.GetMembers(It.IsAny<Name>(), It.IsAny<CancellationToken>()), Times.Exactly(3));
    }

    [Fact]
    public async Task WithoutAScoreOnASinglesOrDoublesChartThereIsNoneToShowAndAVisitorHasNoPeers()
    {
        _band.Add(Player("a"));

        Assert.Null((await Ask()).OnChart);
        Assert.Null((await Ask(null, (AChart(ChartType.CoOp), Mine))).OnChart);

        _currentUser.SetupGet(c => c.IsLoggedIn).Returns(false);
        Assert.Same(PeersInCounts.Empty, await Ask(null, (AChart(), Mine)));
    }
}
