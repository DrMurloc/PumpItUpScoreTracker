using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MassTransit;
using Moq;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.ScoreLedger.Application;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Commands;
using ScoreTracker.ScoreLedger.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class WipeUserScoresHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 7, 31, 12, 0, 0, TimeSpan.Zero);

    private static readonly MixEnum[] BothParallel = { MixEnum.Phoenix, MixEnum.Phoenix2 };

    private static (WipeUserScoresHandler Handler, Context Ctx) Build()
    {
        var ctx = new Context();
        return (new WipeUserScoresHandler(ctx.PhoenixScores.Object, ctx.XxScores.Object, ctx.PlayerStats.Object,
            ctx.Titles.Object, ctx.Journal.Object, ctx.Bus.Object, FakeDateTime.At(Now).Object), ctx);
    }

    [Fact]
    [Trait("Verifies", "BEST-013")]
    public async Task DeletingBestScoresAloneLeavesTheJournalStanding()
    {
        var (handler, ctx) = Build();
        var userId = Guid.NewGuid();

        await handler.Handle(new WipeUserScoresCommand(userId, BothParallel, ScoreDeletionItems.BestScores),
            CancellationToken.None);

        foreach (var mix in BothParallel)
        {
            ctx.PhoenixScores.Verify(p => p.DeleteAllForUser(userId, mix, It.IsAny<CancellationToken>()),
                Times.Once);
            ctx.XxScores.Verify(p => p.DeleteAllForUser(userId, mix, It.IsAny<CancellationToken>()), Times.Once);
        }
        ctx.Journal.Verify(j => j.DeleteForUser(It.IsAny<Guid>(), It.IsAny<MixEnum?>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "BEST-013")]
    public async Task PlayHistoryDeletesTheJournal()
    {
        var (handler, ctx) = Build();
        var userId = Guid.NewGuid();

        await handler.Handle(new WipeUserScoresCommand(userId, BothParallel, ScoreDeletionItems.PlayHistory),
            CancellationToken.None);

        foreach (var mix in BothParallel)
            ctx.Journal.Verify(j => j.DeleteForUser(userId, mix, It.IsAny<CancellationToken>()), Times.Once);
        ctx.PhoenixScores.Verify(p => p.DeleteAllForUser(It.IsAny<Guid>(), It.IsAny<MixEnum?>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [Trait("Verifies", "NUMBERS-008")]
    [InlineData(ScoreDeletionItems.PlayHistory)]
    [InlineData(ScoreDeletionItems.BestScores)]
    [InlineData(ScoreDeletionItems.Everything)]
    public async Task DeletingScoresOrPlaysSaysTheStoredScoresChangedOncePerMix(ScoreDeletionItems items)
    {
        var (handler, ctx) = Build();
        var userId = Guid.NewGuid();

        await handler.Handle(new WipeUserScoresCommand(userId, BothParallel, items), CancellationToken.None);

        foreach (var mix in BothParallel)
            ctx.Bus.Verify(b => b.Publish(new StoredScoresChangedEvent(userId, mix), It.IsAny<CancellationToken>()),
                Times.Once);
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-008")]
    public async Task DeletingNeitherScoresNorPlaysSaysNothingAboutThem()
    {
        var (handler, ctx) = Build();

        await handler.Handle(new WipeUserScoresCommand(Guid.NewGuid(), BothParallel,
            ScoreDeletionItems.RatingHistory | ScoreDeletionItems.Highlights | ScoreDeletionItems.Milestones),
            CancellationToken.None);

        ctx.Bus.Verify(b => b.Publish(It.IsAny<StoredScoresChangedEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "BEST-013")]
    [Trait("Verifies", "RATING-018")]
    public async Task AMixScopedWipeOnlyResetsThatMix()
    {
        var (handler, ctx) = Build();
        var userId = Guid.NewGuid();

        await handler.Handle(new WipeUserScoresCommand(userId, new[] { MixEnum.Phoenix2 }, ScoreDeletionItems.BestScores),
            CancellationToken.None);

        ctx.PhoenixScores.Verify(p => p.DeleteAllForUser(userId, MixEnum.Phoenix2, It.IsAny<CancellationToken>()),
            Times.Once);
        ctx.PlayerStats.Verify(p => p.DeleteStats(MixEnum.Phoenix2, userId, It.IsAny<CancellationToken>()),
            Times.Once);
        ctx.PlayerStats.Verify(p => p.DeleteStats(MixEnum.Phoenix, userId, It.IsAny<CancellationToken>()),
            Times.Never);
        ctx.Titles.Verify(t => t.DeleteHighestTitle(MixEnum.Phoenix, userId, It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "BEST-013")]
    [Trait("Verifies", "RATING-018")]
    public async Task EveryMixResetsBothParallelPipelines()
    {
        var (handler, ctx) = Build();
        var userId = Guid.NewGuid();

        await handler.Handle(new WipeUserScoresCommand(userId, BothParallel, ScoreDeletionItems.BestScores),
            CancellationToken.None);

        foreach (var mix in new[] { MixEnum.Phoenix, MixEnum.Phoenix2 })
        {
            ctx.PlayerStats.Verify(p => p.DeleteStats(mix, userId, It.IsAny<CancellationToken>()), Times.Once);
            ctx.Titles.Verify(t => t.DeleteHighestTitle(mix, userId, It.IsAny<CancellationToken>()), Times.Once);
            ctx.Bus.Verify(b => b.Publish(
                It.Is<PlayerScoresUpdatedEvent>(e => e.UserId == userId && e.Mix == mix && !e.Changes.Any()),
                It.IsAny<CancellationToken>()), Times.Once);
        }
    }

    [Theory]
    [Trait("Verifies", "BEST-013")]
    [InlineData(ScoreDeletionItems.BestScores)]
    [InlineData(ScoreDeletionItems.PlayHistory)]
    [InlineData(ScoreDeletionItems.RatingHistory)]
    [InlineData(ScoreDeletionItems.Highlights)]
    [InlineData(ScoreDeletionItems.Milestones)]
    [InlineData(ScoreDeletionItems.Milestones | ScoreDeletionItems.Highlights)]
    [InlineData(ScoreDeletionItems.Everything)]
    public async Task WhicheverItemWasTickedItsDeletionIsToldOncePerMix(ScoreDeletionItems items)
    {
        var (handler, ctx) = Build();
        var userId = Guid.NewGuid();

        await handler.Handle(new WipeUserScoresCommand(userId, BothParallel, items), CancellationToken.None);

        foreach (var mix in BothParallel)
            ctx.Bus.Verify(b => b.Publish(new PlayerScoreDataDeletedEvent(userId, mix,
                    items.HasFlag(ScoreDeletionItems.BestScores), items.HasFlag(ScoreDeletionItems.PlayHistory),
                    items.HasFlag(ScoreDeletionItems.RatingHistory), items.HasFlag(ScoreDeletionItems.Highlights),
                    items.HasFlag(ScoreDeletionItems.Milestones)), It.IsAny<CancellationToken>()), Times.Once);
        ctx.Bus.Verify(b => b.Publish(It.IsAny<PlayerScoreDataDeletedEvent>(), It.IsAny<CancellationToken>()),
            Times.Exactly(BothParallel.Length));
    }

    [Fact]
    [Trait("Verifies", "BEST-013")]
    public async Task ChoosingNoMixDeletesNothingEvenWithItemsTicked()
    {
        var (handler, ctx) = Build();

        await handler.Handle(new WipeUserScoresCommand(Guid.NewGuid(), Array.Empty<MixEnum>(),
            ScoreDeletionItems.Everything), CancellationToken.None);

        ctx.PhoenixScores.VerifyNoOtherCalls();
        ctx.Journal.VerifyNoOtherCalls();
        ctx.Bus.VerifyNoOtherCalls();
    }

    [Fact]
    [Trait("Verifies", "BEST-013")]
    public async Task ChoosingNothingDoesNothing()
    {
        var (handler, ctx) = Build();

        await handler.Handle(new WipeUserScoresCommand(Guid.NewGuid(), BothParallel, ScoreDeletionItems.None),
            CancellationToken.None);

        ctx.PhoenixScores.VerifyNoOtherCalls();
        ctx.Journal.VerifyNoOtherCalls();
        ctx.Bus.VerifyNoOtherCalls();
    }

    private sealed class Context
    {
        public Mock<IPhoenixRecordRepository> PhoenixScores { get; } = new();
        public Mock<IXXChartAttemptRepository> XxScores { get; } = new();
        public Mock<IPlayerStatsRepository> PlayerStats { get; } = new();
        public Mock<ITitleRepository> Titles { get; } = new();
        public Mock<IScoreJournalRepository> Journal { get; } = new();
        public Mock<IBus> Bus { get; } = new();
    }
}
