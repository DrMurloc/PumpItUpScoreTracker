using Microsoft.EntityFrameworkCore;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Domain;
using ScoreTracker.Recaps.Infrastructure;
using ScoreTracker.Recaps.Infrastructure.Entities;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.Integration.Fixtures;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class RecapRepositoryTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Monday = new(2026, 12, 14, 11, 45, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Tuesday = Monday.AddDays(1);
    private static readonly Guid PlayerOne = Guid.NewGuid();
    private static readonly Guid PlayerTwo = Guid.NewGuid();
    private static readonly Guid Chart = Guid.NewGuid();

    private readonly SqlServerFixture _fixture;
    private readonly EFRecapRepository _recaps;

    public RecapRepositoryTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
        _recaps = new EFRecapRepository(fixture.DbContextFactory);
    }

    public Task InitializeAsync() => _fixture.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    private Task Save(DateTimeOffset at, params (Guid UserId, int Plays)[] players)
    {
        return Save("2026", at, players);
    }

    private Task Save(string edition, DateTimeOffset at, params (Guid UserId, int Plays)[] players)
    {
        return _recaps.Save(edition, at, players.Select(p => new Recap(p.UserId, new RecapSummary(false),
            new RecapDeck(new[]
            {
                new PlainFacts(MixEnum.Phoenix2, p.Plays, 0, 0, 0, 0, 0, new HardestPass(Chart, 21, null), null, null)
            }))).ToArray(), CancellationToken.None);
    }

    private async Task<IReadOnlyList<(string Edition, Guid UserId, string Deck, DateTimeOffset WorkedOutAt)>> Kept()
    {
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        return (await database.Set<RecapEntity>().AsNoTracking().ToArrayAsync())
            .Select(r => (r.Edition, r.UserId, r.Deck, r.WorkedOutAt)).OrderBy(r => r.WorkedOutAt).ToArray();
    }

    private static string DeckOf(int plays)
    {
        return $"{{\"facts\":[{{\"mix\":\"Phoenix2\",\"plays\":{plays},\"chartsPassed\":0,\"sessions\":0,\"days\":0,"
               + $"\"hoursInSessions\":0,\"hoursOfSongs\":0,\"hardestPass\":{{\"chartId\":\"{Chart}\",\"level\":21}}}}]}}";
    }

    [Fact]
    [Trait("Verifies", "DECK-004")]
    [Trait("Verifies", "DECK-005")]
    public async Task ARunReplacesAPlayersRecapWholeAndAddsTheOnesThatAreNew()
    {
        await Save(Monday, (PlayerOne, 441));
        await Save("winter-2027", Monday.AddMinutes(-1), (PlayerOne, 9));

        await Save(Tuesday, (PlayerOne, 442), (PlayerTwo, 7));

        Assert.Equal(new[]
        {
            ("winter-2027", PlayerOne, DeckOf(9), Monday.AddMinutes(-1)), ("2026", PlayerOne, DeckOf(442), Tuesday),
            ("2026", PlayerTwo, DeckOf(7), Tuesday)
        }.ToHashSet(), (await Kept()).ToHashSet());
    }

    [Fact]
    [Trait("Verifies", "DECK-006")]
    public async Task AnOlderRunNeitherReplacesNorDeletesWhatIsWorkedOutFromNewerScores()
    {
        await Save(Tuesday, (PlayerOne, 445));

        await Save(Monday, (PlayerOne, 442), (PlayerTwo, 7));
        await _recaps.DeleteAllBut("2026", Monday, new HashSet<Guid> { PlayerTwo }, CancellationToken.None);

        Assert.Equal(new[] { (PlayerTwo, DeckOf(7)), (PlayerOne, DeckOf(445)) },
            (await Kept()).Select(r => (r.UserId, r.Deck)));
    }

    [Fact]
    [Trait("Verifies", "DECK-005")]
    public async Task WhoShouldHaveNoneAnyMoreLosesTheirsOfThatRecapAlone()
    {
        await Save(Monday, (PlayerOne, 441), (PlayerTwo, 7));
        await Save("winter-2027", Monday.AddMinutes(-1), (PlayerOne, 9));

        await _recaps.DeleteAllBut("2026", Tuesday, new HashSet<Guid> { PlayerTwo }, CancellationToken.None);

        Assert.Equal(new[] { ("winter-2027", PlayerOne), ("2026", PlayerTwo) },
            (await Kept()).Select(r => (r.Edition, r.UserId)));
    }

    [Fact]
    [Trait("Verifies", "DECK-009")]
    public async Task ADeletedRecapIsGoneWhole()
    {
        await Save(Monday, (PlayerOne, 441), (PlayerTwo, 7));

        await _recaps.Delete("2026", PlayerOne, CancellationToken.None);

        Assert.Equal(PlayerTwo, Assert.Single(await Kept()).UserId);
    }

    [Fact]
    [Trait("Verifies", "DECK-006")]
    public async Task WhatEveryDeckSharesIsOneRowThatAnOlderRunLeavesAlone()
    {
        await _recaps.SaveShared("2026", Monday, new RecapShared(1_146), CancellationToken.None);
        await _recaps.SaveShared("2026", Tuesday, new RecapShared(1_147)
        {
            BadgeHolders = new Dictionary<Badge2026, int> { [Badge2026.PumpMashter] = 49 },
            AchievementHolders = new Dictionary<Achievement2026, int> { [Achievement2026.TacoCat] = 152 }
        }, CancellationToken.None);
        await _recaps.SaveShared("2026", Monday, new RecapShared(3), CancellationToken.None);

        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        var row = Assert.Single(await database.Set<RecapEditionEntity>().ToArrayAsync());
        Assert.Equal(("2026",
                "{\"players\":1147,\"badgeHolders\":{\"PumpMashter\":49},\"achievementHolders\":{\"TacoCat\":152}}", Tuesday),
            (row.Edition, row.Shared, row.WorkedOutAt));
    }

    [Fact]
    [Trait("Verifies", "DECK-013")]
    public async Task ADeckComesBackAsItWasSaved()
    {
        var saved = new RecapDeck(Array.Empty<PlainFacts>())
        {
            Cover = new CoverSlide(new[] { MixEnum.RiseArcade, MixEnum.Prime2 }, true),
            Goodbye = new GoodbyeSlide(2_853, new LastSong(new DateOnly(2025, 12, 10), Chart)),
            Year = new YearSlide(new WhatHappened.TheGrudgeMatch(Chart, new[] { false, true }),
                new Dictionary<KindOfYear2026, int> { [KindOfYear2026.TheGrudgeMatch] = 53 }, new[] { PlayerTwo }),
            Type = new TypeSlide(PlayerType2026.Regular,
                new[] { new Habit(new BadgeProof.CantItsThursday(new[] { new SetDay(8, 11, DayOfWeek.Saturday) }), .97) },
                new Dictionary<PlayerType2026, int> { [PlayerType2026.Regular] = 64 }, Array.Empty<Guid>()),
            Card = new CardSlide(new Proof[] { new PlainProof.PlaceInTheWorld(1, Chart), new AchievementProof.HandHolders() })
        };
        await _recaps.Save("2026", Monday, new[] { new Recap(PlayerOne, new RecapSummary(false), saved) },
            CancellationToken.None);
        await Save("winter-2027", Monday, (PlayerOne, 9));

        var read = await _recaps.GetDeck("2026", PlayerOne, CancellationToken.None);

        Assert.NotNull(read);
        Assert.Equal(Monday, read.WorkedOutAt);
        Assert.Equal(saved.Cover.Mixes, read.Deck.Cover!.Mixes);
        Assert.True(read.Deck.Cover.IsOnKeyboard);
        Assert.Equal(saved.Goodbye, read.Deck.Goodbye);
        Assert.Equal(new[] { false, true }, Assert.IsType<WhatHappened.TheGrudgeMatch>(read.Deck.Year!.What).Passes);
        Assert.Equal(53, read.Deck.Year.Players[KindOfYear2026.TheGrudgeMatch]);
        Assert.Equal(new[] { PlayerTwo }, read.Deck.EverybodyInIt());
        Assert.Equal(new SetDay(8, 11, DayOfWeek.Saturday),
            Assert.Single(Assert.IsType<BadgeProof.CantItsThursday>(Assert.Single(read.Deck.Type!.Habits).Proof).Days));
        Assert.Equal(saved.Card.Proofs, read.Deck.Card!.Proofs);
        Assert.Null(await _recaps.GetDeck("2026", PlayerTwo, CancellationToken.None));
    }

    [Fact]
    [Trait("Verifies", "DECK-008")]
    public async Task ADeckSavedBeforeASlideExistedStillOpens()
    {
        await Save(Monday, (PlayerOne, 441));

        var read = await _recaps.GetDeck("2026", PlayerOne, CancellationToken.None);

        Assert.Equal(441, Assert.Single(read!.Deck.Facts).Plays);
        Assert.Null(read.Deck.Cover);
        Assert.Null(read.Deck.Card);
        Assert.Empty(read.Deck.EverybodyInIt());
    }

    [Fact]
    [Trait("Verifies", "PURGE-004")]
    [Trait("Verifies", "DECK-009")]
    public async Task APurgedAccountHasNoRecapLeft()
    {
        await Save(Monday, (PlayerOne, 441), (PlayerTwo, 7));
        await Save("winter-2027", Monday, (PlayerOne, 9));

        await new EFAccountPurgeRepository(_fixture.DbContextFactory).DeleteAllForUser(PlayerOne);

        Assert.Equal(PlayerTwo, Assert.Single(await Kept()).UserId);
    }
}
