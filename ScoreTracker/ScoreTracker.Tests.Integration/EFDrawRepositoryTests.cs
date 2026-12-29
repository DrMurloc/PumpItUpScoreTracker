using Microsoft.EntityFrameworkCore;
using Moq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Randomizer.Contracts;
using ScoreTracker.Randomizer.Infrastructure;
using ScoreTracker.Randomizer.Infrastructure.Entities;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.Integration.Fixtures;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class EFDrawRepositoryTests : IAsyncLifetime
{
    private static readonly DrawBucket Singles = DrawBucket.From(3, 2, "level between S20-S21 and song = 'Miss S'' story'",
        odds: new Dictionary<FilterLevel, int>
        {
            [new FilterLevel(ChartTypeCategory.Single, 20)] = 1, [new FilterLevel(ChartTypeCategory.Single, 21)] = 3
        });

    private static readonly DrawPlan Plan = DrawPlan.From([DrawBucket.From(1, 2, "level between D20-D21", true), Singles],
        DrawOrder.EasiestFirst, false, true);

    private readonly SqlWatch _changes = new();
    private readonly Mock<IDateTimeOffsetAccessor> _clock = new();
    private readonly EFDrawRepository _draws;
    private readonly SqlServerFixture _fixture;
    private readonly Guid _player = Guid.NewGuid();
    private readonly ReadWatch _reads = new();

    public EFDrawRepositoryTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
        _clock.SetupGet(c => c.Now).Returns(new DateTimeOffset(2026, 12, 28, 9, 0, 0, TimeSpan.Zero));
        _draws = new EFDrawRepository(_reads.On(fixture, _changes), _clock.Object);
    }

    public Task InitializeAsync() => _fixture.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Theory]
    [InlineData(3)]
    [InlineData(90)]
    [Trait("Verifies", "RAND-004")]
    public async Task KeepingADrawTakesOneReadAndOneWriteAndTouchesOnlyWhatChanged(int cards)
    {
        var draw = ADraw(cards);
        await Keep(draw);

        Assert.Equal(0, await RowsTouchedBy(draw));

        var swapped = draw with { Cards = [..draw.Cards.Skip(1), ACard()] };
        Assert.Equal(1 + 1 + (cards - 1), await RowsTouchedBy(swapped));

        var kept = swapped with { Cards = [swapped.Cards[0] with { IsKept = true }, ..swapped.Cards.Skip(1)] };
        Assert.Equal(1, await RowsTouchedBy(kept));
        return;

        async Task<int> RowsTouchedBy(OpenDraw now)
        {
            _reads.Reads.Clear();
            _changes.Changes.Clear();
            var answer = await Keep(now);
            Assert.Single(_reads.Reads);
            AssertLiesAs(now, answer);
            AssertLiesAs(now, (await _draws.GetDraw(answer.Id, default))!);
            return Assert.Single(_changes.Changes).Rows - 1 - cards;
        }
    }

    [Fact]
    [Trait("Verifies", "RAND-004")]
    public async Task ADrawComesBackWithItsPlanItsNamesAndItsCardsUnderTheSameLink()
    {
        var draw = ADraw(4);
        draw = draw with
        {
            Cards =
            [
                draw.Cards[0] with { From = Singles, IsKept = true }, draw.Cards[1] with { From = null },
                draw.Cards[2] with { State = DrawCardState.Cleared }, draw.Cards[3]
            ]
        };

        var slug = Guid.NewGuid();
        var first = await _draws.Keep(_player, draw, "Finals", "One vs Two", slug, default);
        var again = await _draws.GetActiveDraw(_player, null, default);
        var next = await _draws.Keep(_player, ADraw(2) with { Mix = MixEnum.Rise }, null, null, Guid.NewGuid(), default);

        Assert.Equal(slug, first.Slug);

        AssertLiesAs(draw, again!);
        Assert.Equal((first.Id, first.Slug, MixEnum.Phoenix2, "Finals", "One vs Two", null),
            (again!.Id, again.Slug, again.Mix, again.Name, again.WhosPlaying, again.DoneAt));
        Assert.Equal((first.Id, first.Slug, MixEnum.Rise, null, null),
            (next.Id, next.Slug, next.Mix, next.Name, next.WhosPlaying));
        Assert.Equal(first.Slug, (await _draws.GetBySlug(first.Slug, default))!.Slug);
    }

    [Fact]
    [Trait("Verifies", "RAND-004")]
    public async Task TabsThatKeepADrawAtOnceLeaveOneOfThemWhole()
    {
        for (var round = 0; round < 20; round++)
        {
            Guid[] players = [Guid.NewGuid(), Guid.NewGuid()];
            var tabs = players.SelectMany(player => Enumerable.Range(3, 5).Select(cards => (Player: player, Draw: ADraw(cards))))
                .ToArray();
            for (var time = 0; time < 2; time++)
            {
                using var together = new Barrier(tabs.Length);
                await Task.WhenAll(tabs.Select(tab => Task.Factory.StartNew(() =>
                {
                    together.SignalAndWait();
                    return _draws.Keep(tab.Player, tab.Draw, null, null, null, default);
                }, TaskCreationOptions.LongRunning).Unwrap()));

                foreach (var player in players)
                {
                    var stands = (await _draws.GetActiveDraw(player, null, default))!;
                    AssertLiesAs(Assert.Single(tabs, tab => tab.Player == player && tab.Draw.Cards.Count == stands.Cards.Count)
                        .Draw, stands);
                }
            }
        }
    }

    [Fact]
    [Trait("Verifies", "RAND-006")]
    public async Task MarksGoToTheCardsOfThatDrawAlone()
    {
        var (draw, others) = (ADraw(3), ADraw(1));
        var kept = await Keep(draw);
        var somebodyElses = await _draws.Keep(Guid.NewGuid(), others, null, null, null, default);

        Assert.True(await _draws.Mark(kept.Id, new Dictionary<Guid, DrawCardState>
        {
            [draw.Cards[0].Id] = DrawCardState.Protected, [draw.Cards[1].Id] = DrawCardState.Cleared,
            [others.Cards[0].Id] = DrawCardState.Vetoed
        }, default));

        Assert.Equal([DrawCardState.Protected, DrawCardState.Cleared, DrawCardState.None],
            (await _draws.GetDraw(kept.Id, default))!.Cards.Select(card => card.State));
        Assert.Equal(DrawCardState.None, (await _draws.GetDraw(somebodyElses.Id, default))!.Cards[0].State);
        Assert.Equal((kept.Slug, _player, null), await _draws.GetOwner(kept.Id, default) is { } owner
            ? (owner.Slug, owner.UserId, owner.TournamentId) : default);
    }

    [Fact]
    [Trait("Verifies", "RAND-004")]
    public async Task AMarkOnCardsThatAnotherDeviceHasReplacedFindsNone()
    {
        var (first, second) = (ADraw(3), ADraw(2));
        var kept = await Keep(first);
        await Keep(second);
        var before = (await _draws.GetDraw(kept.Id, default))!;

        Assert.False(await _draws.Mark(kept.Id, new Dictionary<Guid, DrawCardState> { [first.Cards[0].Id] = DrawCardState.Vetoed }, default));
        Assert.Equal(before.Cards, (await _draws.GetDraw(kept.Id, default))!.Cards);
        Assert.True(await _draws.Mark(kept.Id, new Dictionary<Guid, DrawCardState> { [second.Cards[0].Id] = DrawCardState.None }, default));
    }

    [Fact]
    public async Task OnTodaysPageClearedCardsGoWithTheVetoedOnes()
    {
        var draw = ADraw(3);
        var kept = await Keep(draw with
        {
            Cards =
            [
                draw.Cards[0] with { State = DrawCardState.Cleared }, draw.Cards[1] with { State = DrawCardState.Vetoed },
                draw.Cards[2]
            ]
        });

        Assert.Equal([draw.Cards[2].Id], (await _draws.ClearVetoed(kept.Id, default)).Cards.Select(card => card.PullId));
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-014")]
    public async Task ADrawOfTodaysPageHasNoPlanAlsoWhenTheOneBeforeItHad()
    {
        await _draws.Keep(_player, ADraw(3), "Finals", "One vs Two", null, default);

        var today = await _draws.ReplacePersonalDraw(_player, MixEnum.Phoenix2, [Guid.NewGuid()], default);

        Assert.Equal((null, null, null), (today.Plan, today.Name, today.WhosPlaying));
        Assert.Equal((null, false), (today.Cards[0].Bucket, today.Cards[0].IsKept));

        var match = await _draws.CreateTournamentDraw(Guid.NewGuid(), "R1", MixEnum.Phoenix2, [Guid.NewGuid()], default);
        await using (var database = await _fixture.DbContextFactory.CreateDbContextAsync())
        {
            await database.Set<RandomizerDrawEntity>().Where(draw => draw.Id == match.Id)
                .ExecuteUpdateAsync(set => set.SetProperty(draw => draw.Plan, PlanJson.Write(Plan)));
        }

        Assert.Equal(Plan, (await _draws.GetDraw(match.Id, default))!.Plan);
        Assert.Null((await _draws.RedrawCards(match.Id, MixEnum.Phoenix2, [Guid.NewGuid()], default)).Plan);
    }

    private Task<DrawDto> Keep(OpenDraw draw)
    {
        return _draws.Keep(_player, draw, null, null, null, default);
    }

    private static void AssertLiesAs(OpenDraw draw, DrawDto kept)
    {
        Assert.Equal(draw.Plan, kept.Plan);
        Assert.Equal(draw.Cards.Select((card, i) => new DrawCardDto(card.Id, card.ChartId, i + 1, card.State, card.Bucket, card.IsKept)),
            kept.Cards);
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
