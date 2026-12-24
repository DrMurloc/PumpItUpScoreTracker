using MassTransit;
using Microsoft.Extensions.Logging;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Domain.Services;
using ScoreTracker.ScoreLedger.Contracts.Messages;
using ScoreTracker.ScoreLedger.Domain;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ScoreLedger.Application;

internal sealed class BackfillMaxCombosConsumer(IMaxComboRepository combos, IChartRepository charts,
        ILogger<BackfillMaxCombosConsumer> logger)
    : IConsumer<BackfillMaxCombosCommand>
{
    public async Task Consume(ConsumeContext<BackfillMaxCombosCommand> context)
    {
        var cancellationToken = context.CancellationToken;
        var noteCounts = new Dictionary<(MixEnum Mix, Guid ChartId), int?>();
        var filled = new SortedDictionary<MixEnum, int>();
        var unsolved = 0;
        logger.LogInformation("Max combo backfill started");
        try
        {
            await foreach (var missing in combos.GetMissing(cancellationToken))
            {
                var chart = (missing.Mix, missing.ChartId);
                if (!noteCounts.TryGetValue(chart, out var noteCount))
                    noteCounts[chart] = noteCount = await NoteCountWatch.NoteCountFor(charts, missing.Mix,
                        missing.ChartId, cancellationToken);

                if (PhoenixComboSolver.MaxComboFor(missing.Judgements, missing.Score, noteCount, missing.IsBroken)
                    is not { } maxCombo)
                {
                    unsolved++;
                    continue;
                }

                await combos.Fill(missing, maxCombo, cancellationToken);
                filled[missing.Mix] = filled.GetValueOrDefault(missing.Mix) + 1;
            }
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            logger.LogError(e, "Max combo backfill failed; what it filled in stays ({Filled})", PerMix(filled));
            throw;
        }

        logger.LogInformation("Max combo backfill finished: filled in {Filled}; {Unsolved} can't be solved",
            PerMix(filled), unsolved);
    }

    private static string PerMix(IReadOnlyDictionary<MixEnum, int> filled)
    {
        return filled.Count == 0 ? "none" : string.Join(", ", filled.Select(mix => $"{mix.Key} {mix.Value}"));
    }
}
