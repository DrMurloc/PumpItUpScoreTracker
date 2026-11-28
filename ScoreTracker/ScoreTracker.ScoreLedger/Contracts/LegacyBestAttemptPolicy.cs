using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.ScoreLedger.Contracts;

public static class LegacyBestAttemptPolicy
{
    public static bool GradeBeats(XXLetterGrade storedGrade, bool storedIsBroken,
        XXLetterGrade incomingGrade, bool incomingIsBroken)
    {
        if (storedIsBroken != incomingIsBroken) return storedIsBroken;

        return incomingGrade > storedGrade;
    }

    public static bool ScoreBeats(XXScore? storedScore, XXScore? incomingScore)
    {
        if (incomingScore == null) return false;
        if (storedScore == null) return true;

        return (int)incomingScore.Value > (int)storedScore.Value;
    }

    public static bool Beats(XXChartAttempt? stored, XXChartAttempt incoming)
    {
        if (stored == null) return true;

        return GradeBeats(stored.LetterGrade, stored.IsBroken, incoming.LetterGrade, incoming.IsBroken)
               || ScoreBeats(stored.Score, incoming.Score);
    }

    public static XXChartAttempt Merge(XXChartAttempt? stored, XXChartAttempt incoming,
        DateTimeOffset recordedOn)
    {
        if (stored == null) return incoming;

        var gradeImproved = GradeBeats(stored.LetterGrade, stored.IsBroken,
            incoming.LetterGrade, incoming.IsBroken);
        var scoreImproved = ScoreBeats(stored.Score, incoming.Score);
        if (!gradeImproved && !scoreImproved) return stored;

        return new XXChartAttempt(
            gradeImproved ? incoming.LetterGrade : stored.LetterGrade,
            gradeImproved ? incoming.IsBroken : stored.IsBroken,
            scoreImproved ? incoming.Score : stored.Score,
            recordedOn);
    }
}
