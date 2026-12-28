using Moq;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Randomizer.Contracts;
using ScoreTracker.Randomizer.Infrastructure;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.Integration.Fixtures;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class EFMatchTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Friday = new(2026, 12, 25, 22, 0, 0, TimeSpan.Zero);

    private static readonly DrawPlan Plan = DrawPlan.From([DrawBucket.From(1, 5, "level between S20-S22")]);

    private readonly Mock<IDateTimeOffsetAccessor> _clock = new();
    private readonly EFDrawRepository _draws;
    private readonly SqlServerFixture _fixture;
    private readonly ReadWatch _reads = new();
    private readonly Guid _tournament = Guid.NewGuid();
    private readonly SqlWatch _writes = new();

    private DateTimeOffset _now = Friday;

    public EFMatchTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
        _clock.SetupGet(c => c.Now).Returns(() => _now);
        _draws = new EFDrawRepository(_reads.On(fixture, _writes), _clock.Object);
    }

    public Task InitializeAsync() => _fixture.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    [Trait("Verifies", "TDRAW-004")]
    [Trait("Verifies", "TDRAW-023")]
    [Trait("Verifies", "SPECTATE-011")]
    public async Task ANewMatchHasItsCardsItsPlanItsNumberAndOneTimeNotTwo()
    {
        var draw = ADraw(43);

        var match = await Draw("Pools", draw, "Pool A 매치 <b>");

        Assert.Equal(("Pools #1", "Pool A 매치 <b>", MixEnum.Phoenix2, _tournament, Plan, null),
            (match.Name, match.WhosPlaying, match.Mix, match.TournamentId, match.Plan, match.DoneAt));
        Assert.Equal((Friday, Friday), (match.CreatedAt, match.UpdatedAt));
        Assert.Equal(CardsOf(draw), match.Cards);
        AssertSame(match, await _draws.GetBySlug(match.Slug, default));
        AssertSame(match, Assert.Single(await _draws.GetTournamentDraws(_tournament, default)));
    }

    [Theory]
    [InlineData("Pools", "Pools #1")]
    [InlineData("Pools", "Pools #13", "Pools #3", "pools #12", "Pools", "Pools #", "Pools #4b", "Pools #-20", "Pools # 30",
        "Pools #1.5", "Pools #99999999999", "Big Pools #40", "Pools A #50")]
    [InlineData("Pools A", "Pools A #51", "Pools #3", "Pools A #50")]
    [InlineData("Top 16 #8", "Top 16 #8 #1", "Top 16 #8", "Top 16 #9")]
    [InlineData("100%_[a-z]", "100%_[a-z] #3", "100%_[a-z] #2", "100% _b #9")]
    [InlineData("準決勝", "準決勝 #8", "準決勝 #7")]
    [Trait("Verifies", "TDRAW-023")]
    public async Task AMatchIsNumberedAfterTheHighestAndThePageCountsAsTheServerDoes(string preset, string expected,
        params string[] there)
    {
        foreach (var name in there) await _draws.CreateTournamentDraw(_tournament, name, MixEnum.Phoenix2, [], default);
        await _draws.CreateTournamentDraw(Guid.NewGuid(), $"{preset} #70", MixEnum.Phoenix2, [], default);

        Assert.Equal(expected, NamesOfDraws.NextFor(preset, there));
        Assert.Equal(expected, (await Draw(preset, ADraw(1))).Name);
    }

    [Fact]
    [Trait("Verifies", "TDRAW-023")]
    public async Task PhonesThatPressAtTheSameMomentGetANumberEach()
    {
        const int phones = 8;
        using var together = new Barrier(phones);

        var matches = await Task.WhenAll(Enumerable.Range(0, phones).Select(_ => Task.Factory.StartNew(() =>
        {
            together.SignalAndWait();
            return Draw("Pools", ADraw(5));
        }, TaskCreationOptions.LongRunning).Unwrap()));

        Assert.Equal(Enumerable.Range(1, phones).Select(number => $"Pools #{number}"),
            matches.Select(match => match.Name).Order());
        Assert.All(matches, match => Assert.Equal(5, match.Cards.Count));
    }

    [Theory]
    [InlineData(4)]
    [InlineData(60)]
    [Trait("Verifies", "TDRAW-019")]
    public async Task AllMatchesAreReadInTwoStatements(int matches)
    {
        for (var i = 0; i < matches; i++) await Draw("Pools", ADraw(5));
        _reads.Reads.Clear();

        var all = (await _draws.GetTournamentDraws(_tournament, default)).ToArray();

        Assert.Equal(2, _reads.Reads.Count);
        Assert.Equal((matches, matches * 5), (all.Length, all.Sum(match => match.Cards.Count)));
        Assert.All(all, match => Assert.Equal([1, 2, 3, 4, 5], match.Cards.Select(card => card.Order)));

        _reads.Reads.Clear();
        await _draws.GetBySlug(all[0].Slug, default);
        Assert.Equal(2, _reads.Reads.Count);
    }

    [Fact]
    [Trait("Verifies", "TDRAW-024")]
    [Trait("Verifies", "TDRAW-026")]
    public async Task ACardThatStaysKeepsTheMarkTheServerHasAndANewOneHasNone()
    {
        var draw = ADraw(4);
        var match = await Draw("Pools", draw);
        await Mark(match, (0, DrawCardState.Protected), (1, DrawCardState.Vetoed), (3, DrawCardState.Cleared));
        _now += TimeSpan.FromMinutes(5);

        var stale = draw.Cards.Select(card => card with { State = DrawCardState.Vetoed }).ToArray();
        await _draws.KeepMatch(match.Id, draw with { Cards = [ACard(), stale[3], stale[0] with { IsKept = true }] }, default);

        var kept = (await _draws.GetDraw(match.Id, default))!;
        Assert.Equal([DrawCardState.None, DrawCardState.Cleared, DrawCardState.Protected], kept.Cards.Select(card => card.State));
        Assert.Equal([draw.Cards[3].Id, draw.Cards[0].Id], kept.Cards.Skip(1).Select(card => card.PullId));
        Assert.Equal((Friday, _now, match.Name, match.Slug), (kept.CreatedAt, kept.UpdatedAt, kept.Name, kept.Slug));
    }

    [Fact]
    [Trait("Verifies", "TDRAW-024")]
    public async Task CardsThatComeBackBringTheirMarksAlong()
    {
        var draw = ADraw(5);
        var match = await Draw("Quarterfinals", draw);
        await Mark(match, (2, DrawCardState.Protected));
        var before = (await _draws.GetDraw(match.Id, default))!;
        await _draws.KeepMatch(match.Id, ADraw(5), default);

        await _draws.KeepMatch(match.Id, OpenDraw.From(before), default);

        Assert.Equal(before.Cards, (await _draws.GetDraw(match.Id, default))!.Cards);
    }

    [Fact]
    [Trait("Verifies", "TDRAW-026")]
    public async Task WhenSeveralDrawAtOnceOneDrawStandsWholeAndNobodySeesAnError()
    {
        var match = await Draw("Pools", ADraw(5));
        for (var round = 0; round < 20; round++)
        {
            var draws = Enumerable.Range(3, 6).Select(ADraw).ToArray();
            using var together = new Barrier(draws.Length + 1);
            var stands = (await _draws.GetDraw(match.Id, default))!;
            await Task.WhenAll(draws.Select(draw => Task.Factory.StartNew(() =>
            {
                together.SignalAndWait();
                return _draws.KeepMatch(match.Id, draw, default);
            }, TaskCreationOptions.LongRunning).Unwrap()).Append(Task.Factory.StartNew(() =>
            {
                together.SignalAndWait();
                return Mark(stands, (0, DrawCardState.Vetoed));
            }, TaskCreationOptions.LongRunning).Unwrap()));

            var now = (await _draws.GetDraw(match.Id, default))!;
            Assert.Equal(CardsOf(Assert.Single(draws, draw => draw.Cards.Count == now.Cards.Count)), now.Cards);
        }
    }

    [Fact]
    [Trait("Verifies", "TDRAW-026")]
    public async Task TwoPeopleWhoMarkTwoChartsAtOnceBothFindBothMarks()
    {
        for (var round = 0; round < 20; round++)
        {
            var match = await Draw("Pools", ADraw(5));
            using var together = new Barrier(2);

            await Task.WhenAll(new[] { 1, 3 }.Select(card => Task.Factory.StartNew(() =>
            {
                together.SignalAndWait();
                return Mark(match, (card, DrawCardState.Vetoed));
            }, TaskCreationOptions.LongRunning).Unwrap()));

            Assert.Equal([false, true, false, true, false],
                (await _draws.GetDraw(match.Id, default))!.Cards.Select(card => card.State.IsVetoed()));
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Trait("Verifies", "TDRAW-018")]
    [Trait("Verifies", "TDRAW-022")]
    [Trait("Verifies", "TDRAW-026")]
    public async Task AMatchThatIsDoneTakesNoMarksAndNoCards(bool isEnded)
    {
        var match = await Draw("Pools", ADraw(5));
        if (isEnded) await _draws.EndMatch(match.Id, default);
        else _now += TimeSpan.FromHours(24);
        var ended = (await _draws.GetDraw(match.Id, default))!;
        Assert.Equal(isEnded ? Friday : Friday.AddDays(1), ended.EndedAt(_now));

        _now += TimeSpan.FromMinutes(1);
        await Mark(match, (0, DrawCardState.Vetoed));
        await _draws.KeepMatch(match.Id, ADraw(3), default);
        await _draws.EndMatch(match.Id, default);

        AssertSame(ended, await _draws.GetDraw(match.Id, default));
    }

    [Fact]
    [Trait("Verifies", "TDRAW-018")]
    [Trait("Verifies", "TDRAW-022")]
    public async Task RestoreIsAChangeAndTakingBackTheEndIsNone()
    {
        var match = await Draw("Pools", ADraw(5));
        await Mark(match, (0, DrawCardState.Protected), (1, DrawCardState.Vetoed));
        var before = (await _draws.GetDraw(match.Id, default))!;
        _now += TimeSpan.FromHours(3);

        await _draws.EndMatch(match.Id, default);
        Assert.Equal(_now, (await _draws.GetDraw(match.Id, default))!.DoneAt);
        await _draws.RestoreMatch(match.Id, true, default);
        AssertSame(before, await _draws.GetDraw(match.Id, default));

        await _draws.EndMatch(match.Id, default);
        _now += TimeSpan.FromDays(40);
        await _draws.RestoreMatch(match.Id, false, default);
        AssertSame(before with { UpdatedAt = _now }, await _draws.GetDraw(match.Id, default));
        await Mark(match, (4, DrawCardState.Vetoed));
        Assert.Equal(DrawCardState.Vetoed, (await _draws.GetDraw(match.Id, default))!.Cards[4].State);
    }

    [Fact]
    [Trait("Verifies", "TDRAW-008")]
    [Trait("Verifies", "TDRAW-018")]
    public async Task AnotherNameIsNoChange()
    {
        var match = await Draw("Finals", ADraw(5), "PlayerTwo vs PlayerThree");
        _now += TimeSpan.FromHours(2);

        await _draws.EditMatch(match.Id, "Grand Final", null, default);

        AssertSame(match with { Name = "Grand Final", WhosPlaying = null }, await _draws.GetDraw(match.Id, default));
    }

    [Fact]
    [Trait("Verifies", "TDRAW-026")]
    public async Task WhenTwoEditTheNameTheLaterOneStandsAndTheCardsOfNeitherAreTouched()
    {
        var match = await Draw("Finals", ADraw(5));

        await _draws.EditMatch(match.Id, "Grand Final", "Pool A", default);
        await Mark(match, (2, DrawCardState.Vetoed));
        await _draws.EditMatch(match.Id, "The Final", null, default);

        var now = (await _draws.GetDraw(match.Id, default))!;
        Assert.Equal(("The Final", null, DrawCardState.Vetoed), (now.Name, now.WhosPlaying, now.Cards[2].State));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Trait("Verifies", "TDRAW-010")]
    public async Task ADeletedMatchComesBackAsItWasAndOnlyOnce(bool hasAPlan)
    {
        var match = hasAPlan
            ? await Draw("Pools", ADraw(5), "Pool B")
            : await _draws.CreateTournamentDraw(_tournament, "Round 1 - Singles", MixEnum.XX, [Guid.NewGuid(), Guid.NewGuid()], default);
        await Mark(match, (1, DrawCardState.Vetoed));
        await _draws.EndMatch(match.Id, default);
        var before = (await _draws.GetDraw(match.Id, default))!;
        _now += TimeSpan.FromMinutes(1);

        await _draws.DeleteDraw(match.Id, default);
        Assert.Null(await _draws.GetBySlug(match.Slug, default));
        await _draws.PutBackMatch(before, default);
        await _draws.PutBackMatch(before, default);

        AssertSame(before, await _draws.GetBySlug(match.Slug, default));
        Assert.Single(await _draws.GetTournamentDraws(_tournament, default));
    }

    [Fact]
    public async Task APlayersOwnDrawTakesMarksHoweverOldItIs()
    {
        var player = Guid.NewGuid();
        var draw = ADraw(2);
        var kept = await _draws.Keep(player, draw, null, null, null, default);
        _now += TimeSpan.FromDays(9);

        await _draws.Mark(kept.Id, new Dictionary<Guid, DrawCardState> { [draw.Cards[0].Id] = DrawCardState.Vetoed }, default);

        Assert.Equal(DrawCardState.Vetoed, (await _draws.GetDraw(kept.Id, default))!.Cards[0].State);
    }

    private Task<DrawDto> Draw(string preset, OpenDraw draw, string? who = null)
    {
        return _draws.DrawMatch(_tournament, draw, NamesOfDraws.NumberedFor(preset), who, default);
    }

    private Task Mark(DrawDto match, params (int Card, DrawCardState State)[] marks)
    {
        return _draws.Mark(match.Id, marks.ToDictionary(mark => match.Cards[mark.Card].PullId, mark => mark.State), default);
    }

    private static void AssertSame(DrawDto expected, DrawDto? match)
    {
        Assert.Equal(expected.Cards, match!.Cards);
        Assert.Equal(expected with { Cards = match.Cards }, match);
    }

    private static DrawCardDto[] CardsOf(OpenDraw draw)
    {
        return draw.Cards.Select((card, i) => new DrawCardDto(card.Id, card.ChartId, i + 1, card.State, card.Bucket, card.IsKept)).ToArray();
    }

    private static OpenDraw ADraw(int cards)
    {
        return new OpenDraw(MixEnum.Phoenix2, Plan, Enumerable.Range(0, cards).Select(_ => ACard()).ToArray());
    }

    private static OpenCard ACard()
    {
        return new OpenCard(Guid.NewGuid(), Guid.NewGuid(), Plan.Buckets[0]);
    }
}
