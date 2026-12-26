using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Domain;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Recaps.Application;

internal sealed class WhatToShowInstead(EverybodyReader reader, IRecapRepository recaps, IDateTimeOffsetAccessor dateTime)
{
    public async Task<InPlaceOfARecap> OfTheRecapOf(Guid userId, RecapEdition edition, CancellationToken cancellationToken)
    {
        var scores = await reader.ReadScoresOf(edition, userId, cancellationToken);
        if (edition.IsFinalAt(dateTime.Now))
            return new InPlaceOfARecap.TooLate(scores?.Mixes.Values.Sum(mix => mix.Plays.Count(play => edition.Covers(play.At))) ?? 0);

        if (scores is not { HasPassedAChart: true })
            return new InPlaceOfARecap.NothingOnRecord((await recaps.GetShared(edition.Key, cancellationToken))?.UsualImport);

        return scores.HasARecap ? new InPlaceOfARecap.OnItsWay() : LeftOnPhoenix(scores);
    }

    private static InPlaceOfARecap.NothingThisYear LeftOnPhoenix(PlayerScores scores)
    {
        if (scores.Mixes.GetValueOrDefault(MixEnum.Phoenix) is not { } phoenix) return new InPlaceOfARecap.NothingThisYear(0, 0, null);

        return new InPlaceOfARecap.NothingThisYear(phoenix.PassedCharts.Count,
            phoenix.PassedCharts.Values.Count(passed => passed.BestScore == RecapPlay.PerfectScore),
            HardestFirst.Of(phoenix) is [{ BestScore: { } score, Chart: var chart }, ..] ? new ScoreOnAMix(MixEnum.Phoenix, chart.Id, score) : null);
    }
}
