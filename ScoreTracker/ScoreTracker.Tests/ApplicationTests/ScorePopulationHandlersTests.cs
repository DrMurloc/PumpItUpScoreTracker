using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using ScoreTracker.Domain.Records;
using ScoreTracker.ScoreLedger.Application;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.ScoreLedger.Domain;
using ScoreTracker.SharedKernel.Enums;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class ScorePopulationHandlersTests
{
    private readonly Mock<IScorePopulationRepository> _repository = new();

    [Fact]
    [Trait("Verifies", "PSCALC-021")]
    [Trait("Verifies", "PSCALC-024")]
    public async Task BothSectionsShowWhatWasLastMeasuredAndNoRequestReadsTheBests()
    {
        var last = new CalculatorScores(new[] { new LevelScorePopulation(18, 100, 1, 10, 20, 25, 24, 12, 8) },
            new[] { new GradeJudgementSpread(PhoenixLetterGrade.S, 120, 959.0, 24.6, 5.2, 3.1, 8.1, 462.7, 100) });
        _repository.Setup(r => r.GetLastMeasured(MixEnum.Phoenix2, It.IsAny<CancellationToken>())).ReturnsAsync(last);

        Assert.Equal((last.Population, last.Spreads), await Ask(MixEnum.Phoenix2));
        Assert.Equal((null, null), await Ask(MixEnum.Phoenix));

        _repository.Verify(r => r.GetLastMeasured(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()),
            Times.Exactly(4));
        _repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task JudgedPlaysPassThroughWithTheLimitClamped()
    {
        var journal = new Mock<IScoreJournalRepository>();
        var userId = Guid.NewGuid();
        var entries = new[]
        {
            new ScoreJournalEntry(DateTimeOffset.UtcNow, ScoreJournalEntry.OfficialImportSource, userId,
                Guid.NewGuid(), 950_000, PhoenixPlate.FairGame, false, MixEnum.Phoenix2)
        };
        journal.Setup(j => j.GetJudgedPlays(userId, MixEnum.Phoenix2, 500, It.IsAny<CancellationToken>()))
            .ReturnsAsync(entries);
        var handler = new GetJudgedPlaysHandler(journal.Object);

        var result = await handler.Handle(new GetJudgedPlaysQuery(userId, MixEnum.Phoenix2, 9_999),
            CancellationToken.None);

        Assert.Equal(entries, result);
        journal.Verify(j => j.GetJudgedPlays(userId, MixEnum.Phoenix2, 500, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    private async Task<(IReadOnlyList<LevelScorePopulation>?, IReadOnlyList<GradeJudgementSpread>?)> Ask(MixEnum mix)
    {
        return (await new GetScorePopulationHandler(_repository.Object)
                .Handle(new GetScorePopulationQuery(mix), CancellationToken.None),
            await new GetJudgementSpreadsHandler(_repository.Object)
                .Handle(new GetJudgementSpreadsQuery(mix), CancellationToken.None));
    }
}
