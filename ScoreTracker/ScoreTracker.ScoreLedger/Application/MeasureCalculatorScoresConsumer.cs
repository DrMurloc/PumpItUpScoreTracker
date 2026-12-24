using MassTransit;
using Microsoft.Extensions.Logging;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.ScoreLedger.Contracts.Messages;
using ScoreTracker.ScoreLedger.Domain;

namespace ScoreTracker.ScoreLedger.Application;

internal sealed class MeasureCalculatorScoresConsumer(IScorePopulationRepository repository,
    IDateTimeOffsetAccessor clock, ILogger<MeasureCalculatorScoresConsumer> logger)
    : IConsumer<MeasureCalculatorScoresCommand>
{
    public async Task Consume(ConsumeContext<MeasureCalculatorScoresCommand> context)
    {
        var mix = context.Message.Mix;
        var cancellationToken = context.CancellationToken;
        logger.LogInformation("Calculator scores of {Mix} started", mix);
        try
        {
            var bests = await repository.ReadBests(mix, cancellationToken);
            await repository.Keep(mix, new CalculatorScores(bests.ByLevel, JudgementSpreads.Of(bests.Judged, mix)),
                clock.Now, cancellationToken);
            logger.LogInformation("Calculator scores of {Mix} finished: {Bests} bests, {Judged} with their judgements",
                mix, bests.ByLevel.Sum(l => (long)l.Total), bests.Judged.Count);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            logger.LogError(e, "Calculator scores of {Mix} failed; the calculator keeps the last ones", mix);
            throw;
        }
    }
}
