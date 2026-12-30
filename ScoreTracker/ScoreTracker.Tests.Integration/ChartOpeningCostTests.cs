using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Catalog.Domain;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.Rivals.Contracts;
using ScoreTracker.Rivals.Contracts.Queries;
using ScoreTracker.Rivals.Domain;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.ScoreLedger.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.Integration.Fixtures;
using ScoreTracker.Tests.Integration.TestData;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class ChartOpeningCostTests(SqlServerFixture fixture) : IAsyncLifetime
{
    private readonly TestDataSeeder _seed = new(fixture.DbContextFactory);
    private readonly TheSite _site = new(fixture);
    private Guid _chart;
    private Guid _rival;
    private Guid _viewer;

    public async Task InitializeAsync()
    {
        await fixture.ResetAsync();
        _chart = await _seed.SeedPhoenixChartAsync(20);
        _viewer = await _seed.SeedUserAsync();
        _rival = await _seed.SeedUserAsync("PlayerTwo");
        await Passed(_viewer, 955_000);
        await Passed(_rival, 970_000);
        await Passed(await _seed.SeedUserAsync(isPublic: false), 960_000);
        await _site.Get<IRivalRepository>().Add(new RivalEdge(Guid.NewGuid(), _viewer, _rival, null, _site.Now), CancellationToken.None);
        await _site.Get<IScoreJournalRepository>().AppendObservations(new[]
        {
            new ScoreJournalEntry(_site.Now, ScoreJournalEntry.OfficialImportSource, _viewer, _chart, null, null, true, MixEnum.Phoenix,
                Judgements: new JudgementCounts(2, 0, 0, 0, 1), IsBest: false, IsStageBroken: true)
        }, CancellationToken.None);
        await _site.Get<IChartStepChartRepository>().Replace(new Dictionary<Guid, BankedStepChart>
        {
            [_chart] = new("82626", _site.Now, StepChartPayloadCodec.Encode(new EnrichedStepChart(5, true,
                Enumerable.Range(1, 40).Select(second => new EnrichedRow(second) { PanelMask = 1 }).ToList(), [], [],
                [new SnapshotSegment(0m, 40m, 5m, ["drill"], 20m, null)], [],
                new Dictionary<MixEnum, StepChartVerdict> { [MixEnum.Phoenix] = new(StepChartVisibility.Full, 40, 40) }, 40, 0)))
        });
    }

    public async Task DisposeAsync() => await _site.DisposeAsync();

    [Fact]
    public async Task OpeningAChartAgainCostsAVisitorNothing()
    {
        await Open();

        Assert.Empty(await _site.Statements(Open));
        var standing = (await Among()).Standings[960_000];
        Assert.Equal((2, 3), (standing.Place, standing.Cohort));
    }

    [Fact]
    public async Task OpeningAChartAgainCostsAPlayerOnlyWhoTheyKnowAndWhetherTheyPlayedIt()
    {
        _site.Player = await _site.Get<IUserReader>().GetUser(_viewer);
        await Open();

        var again = await _site.Statements(Open);

        Assert.Equal(_rival, (await Among()).JustAhead!.UserId);
        Assert.Equal(4, again.Count);
        foreach (var table in new[] { "Rival", "CommunityMembership", "User", "ScoreEventJournal" })
            Assert.Single(again, sql => sql.Contains($"FROM [scores].[{table}]"));
    }

    private Task<ScoresAmongPeers> Among()
    {
        return _site.Send(new GetScoresAmongPeersQuery(MixEnum.Phoenix, _chart, [960_000]));
    }

    private async Task Open()
    {
        Assert.True((await _site.Send(new GetSongLineQuery(_chart, MixEnum.Phoenix)))!.HasMarkers);
        Assert.Single((await _site.Send(new GetChartStageBreaksQuery(_chart, MixEnum.Phoenix, _site.Player?.Id))).Breaks);
        Assert.NotNull(await _site.Send(new GetChartStepChartQuery(_chart, MixEnum.Phoenix)));
        Assert.Equal(_site.Player != null, await _site.Send(new HasPlayedChartQuery(_chart)));
        await Among();
        if (_site.Player is not { } player) return;
        Assert.Equal(1, (await _site.Send(new GetScoreWorthsQuery(player.Id, _chart, MixEnum.Phoenix, [955_000]))).ByScore[955_000].PlaceInTop50);
    }

    private async Task Passed(Guid player, int score)
    {
        await _site.Get<IPhoenixRecordRepository>().UpdateBestAttempt(MixEnum.Phoenix, player,
            new RecordedPhoenixScore(_chart, score, PhoenixPlate.FairGame, false, _site.Now));
    }
}
