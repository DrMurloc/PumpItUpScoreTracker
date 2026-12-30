using MediatR;
using Microsoft.Extensions.DependencyInjection;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Communities.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Identity.Contracts.Commands;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.Rivals.Contracts.Queries;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.E2E.Support;
using ScoreTracker.Web.Components.Account.Settings;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class AccountPageTests : IAsyncLifetime
{
    private const int StatementsForTheList = 12;

    private readonly E2EAppFixture _fixture;
    private Guid _player;

    public AccountPageTests(E2EAppFixture fixture)
    {
        _fixture = fixture;
    }

    public async Task InitializeAsync()
    {
        await _fixture.ResetDatabaseAsync();
        await _fixture.Seed.SeedPhoenix2ChartAsync("Conflict", 20, "Single");
        await _fixture.Seed.SeedToggleAsync(nameof(FeatureToggle.AccountPage), nameof(FeatureState.Live));
        _player = await _fixture.Seed.SeedUserAsync("NIGHTJAR");
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    [Trait("Verifies", "ACCOUNT-022")]
    public async Task TheListTakesTwelveStatementsHoweverManyToolsReadThePlayer()
    {
        await _fixture.Seed.SeedToolsReadingEverybodyAsync(_player, "Arrow Count", "Chart Digger", "Combo Coach", "Set Planner");
        using var visit = _fixture.Site.CreateScope();
        var me = new User(_player, "NIGHTJAR", true, null, new Uri("https://e2e-files.invalid/avatar.png"), null);
        visit.ServiceProvider.GetRequiredService<ICurrentUserAccessor>().SetScopedUser(me);
        var mediator = visit.ServiceProvider.GetRequiredService<IMediator>();
        await AccountAnswers.ReadAsync(me, MixEnum.Phoenix2, mediator);
        AccountAnswers answers = null!;

        var statements = await _fixture.Statements.During(async () => answers = await AccountAnswers.ReadAsync(me, MixEnum.Phoenix2, mediator));

        Assert.Equal(new[] { "Arrow Count", "Chart Digger", "Combo Coach", "Set Planner" }, answers.Tools.Select(tool => tool.Name));
        Assert.True(statements.Count == StatementsForTheList, $"{statements.Count} statements:{Environment.NewLine}{string.Join(Environment.NewLine, statements)}");
    }

    private async Task<IReadOnlyList<Guid>> PeersAsync(string named, int players, int charts, int myScore = 982_276)
    {
        var peers = await _fixture.Seed.SeedUsersAsync(Enumerable.Range(0, players).Select(at => $"{named}{at}"));
        foreach (var peer in peers) await _fixture.Seed.SeedRatingsAsync(MixEnum.Phoenix2, peer, 17_000);
        for (var at = 0; at < charts; at++)
        {
            var chart = await _fixture.Seed.SeedPhoenix2ChartAsync($"{named} song {at}", 20, "Single");
            await _fixture.Seed.SeedPhoenix2ScoresAsync(peers.Select((peer, n) => (peer, chart, 987_654 - 1_111 * n * (at % 5 + 1), n % 7 == 6)).Append((_player, chart, myScore - at, false)));
        }

        return peers;
    }

    private async Task AsMeAsync(Func<IMediator, Task> visit)
    {
        using var scope = _fixture.Site.CreateScope();
        scope.ServiceProvider.GetRequiredService<ICurrentUserAccessor>().SetScopedUser(new User(_player, "NIGHTJAR", true, null, new Uri("https://e2e-files.invalid/avatar.png"), null));
        await visit(scope.ServiceProvider.GetRequiredService<IMediator>());
    }

    private async Task<T> SendAsync<T>(MediatR.IRequest<T> query)
    {
        T answer = default!;
        await AsMeAsync(async mediator => answer = await mediator.Send(query));
        return answer;
    }

    private Task SendAsync(MediatR.IRequest command) => AsMeAsync(mediator => mediator.Send(command));

    private async Task<int> StatementsAsync(params object[] asked)
    {
        IReadOnlyList<string> statements = [];
        await AsMeAsync(async mediator => statements = await _fixture.Statements.During(async () =>
        {
            foreach (var query in asked) await mediator.Send(query);
        }));
        return statements.Count;
    }

    [Theory]
    [Trait("Verifies", "ACCOUNT-022")]
    [Trait("Verifies", "PEERS-022")]
    [InlineData(5, 50, true, 14, 3, 11, 3)]
    [InlineData(40, 70, true, 14, 3, 11, 3)]
    [InlineData(5, 50, false, 15, 3, 7, 0)]
    [InlineData(40, 70, false, 15, 3, 7, 0)]
    public async Task YourPeersAndScoreColorsTakeAFewStatementsHoweverManyPeersAndCharts(int players, int charts, bool isEverybodyTicked, int peersAtFirst, int peersAgain, int colorsAtFirst, int colorsAgain)
    {
        await _fixture.Seed.SeedRatingsAsync(MixEnum.Phoenix2, _player, 17_000);
        var peers = await PeersAsync("Peer", players, charts);
        await _fixture.Seed.SeedRivalAsync(_player, peers[0]);
        await _fixture.Seed.SeedWorldAsync(peers.Append(_player).Concat(await _fixture.Seed.SeedUsersAsync(new[] { "Far away" })));
        var world = (await SendAsync(new GetMyCommunitiesQuery())).Single().CommunityId;
        var ticked = isEverybodyTicked ? new PeerSourceSelection(true, true, true, new HashSet<Guid> { world }) : PeerSourceSelection.Default;
        await SendAsync(new SaveUserUiSettingCommand(PeerSourceSelection.SettingKey, ticked.Serialize()));
        var (everyChart, mine, fifty) = (new GetChartsQuery(MixEnum.Phoenix2), new GetPhoenixRecordsQuery(_player, MixEnum.Phoenix2), new GetTop50ForPlayerQuery(_player, null, 50, MixEnum.Phoenix2));
        var scores = (await SendAsync(fifty)).Select(best => new ScoreOnChart(best.ChartId, (int)best.Score!.Value)).ToArray();
        Assert.Equal(50, scores.Length);
        var yourPeers = new object[] { fifty, new GetMyPeersInCountsQuery(MixEnum.Phoenix2, scores, ticked) };
        var scoreColors = new object[] { everyChart, mine, new GetPeerStandingsQuery(MixEnum.Phoenix2, scores.Select(score => score.ChartId).ToArray()) };

        Assert.Equal((peersAtFirst, peersAgain, colorsAtFirst, colorsAgain),
            (await AtFirstAsync(yourPeers), await StatementsAsync(yourPeers), await AtFirstAsync(scoreColors), await StatementsAsync(scoreColors)));

        async Task<int> AtFirstAsync(object[] asked)
        {
            await _fixture.Seed.SeedUserAsync("Anybody");
            await StatementsAsync(everyChart, mine);
            return await StatementsAsync(asked);
        }
    }
}
