using ScoreTracker.Domain.Records;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ScoreLedger.Domain;

internal static class PlayClassifier
{
    public static IEnumerable<RecentSessionsPage.ScoreEventRecord> Classify(IEnumerable<ScoreJournalEntry> playsOnTheMix,
        IReadOnlySet<Guid> passedOnOtherMixes)
    {
        return playsOnTheMix.GroupBy(play => play.ChartId)
            .SelectMany(chart => ClassifyOneChart(chart, passedOnOtherMixes.Contains(chart.Key)));
    }

    private static IEnumerable<RecentSessionsPage.ScoreEventRecord> ClassifyOneChart(
        IEnumerable<ScoreJournalEntry> plays, bool isPassedOnOtherMix)
    {
        var earlier = new EarlierPlays();
        foreach (var moment in plays.GroupBy(play => play.OccurredAt).OrderBy(moment => moment.Key))
        {
            var number = earlier.Count + moment.Count();
            foreach (var play in moment)
            {
                var classification = ClassifyOne(play, earlier);
                yield return new RecentSessionsPage.ScoreEventRecord(play.ChartId, play.OccurredAt, (int?)play.Score,
                    play.Plate?.ToString(), play.IsBroken, play.Source, play.SessionId, classification,
                    earlier.BestPass,
                    isPassedOnOtherMix && classification == ScoreEventClassification.NewPass, play.IsStageBroken,
                    play.Judgements?.NoteCount, play.Judgements,
                    play.Cause.IsNonLifebarBreak, play.Cause.PassPlate?.GetName(), play.Cause.PassGrade?.GetName(),
                    play.Cause.IsWalkOff, number);
            }

            earlier = moment.Aggregate(earlier, (plays, play) => plays.And(play));
        }
    }

    private static ScoreEventClassification ClassifyOne(ScoreJournalEntry play, EarlierPlays earlier)
    {
        if (!play.IsBest) return ScoreEventClassification.Played;
        if (play.IsBroken) return ScoreEventClassification.Break;
        if (!earlier.HoldAPass) return ScoreEventClassification.NewPass;
        if ((int?)play.Score is not { } score) return ScoreEventClassification.Played;

        return earlier.BestPass == null || score > earlier.BestPass ||
               (score == earlier.BestPass && play.Plate > earlier.BestPlate)
            ? ScoreEventClassification.Upscore
            : ScoreEventClassification.Played;
    }

    private sealed record EarlierPlays(int Count = 0, bool HoldAPass = false, int? BestPass = null,
        PhoenixPlate? BestPlate = null)
    {
        public EarlierPlays And(ScoreJournalEntry play)
        {
            if (!play.IsBest || play.IsBroken) return this with { Count = Count + 1 };

            return new EarlierPlays(Count + 1, true,
                (int?)play.Score is { } score && !(score <= BestPass) ? score : BestPass,
                play.Plate is { } plate && !(plate <= BestPlate) ? plate : BestPlate);
        }
    }
}
