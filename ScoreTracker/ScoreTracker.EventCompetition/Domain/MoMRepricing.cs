using ScoreTracker.Domain.Models;
using ScoreTracker.EventCompetition.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.EventCompetition.Domain;

internal static class MoMRepricing
{
    public static MoMRepricingSplit Split(IReadOnlyList<MoMSessionChart> oldSession, int storedOldTotal,
        TournamentConfiguration oldSeason, TournamentConfiguration newSeason)
    {
        var oldTables = oldSeason.Scoring;
        var newTables = newSeason.Scoring;
        var recomputedOld = Total(oldSession, oldTables);
        var newBalanceOnly = Total(oldSession, WithSnapshot(oldTables, newTables.ChartLevelSnapshot));
        var newTablesOnly = Total(oldSession, WithSnapshot(newTables, oldTables.ChartLevelSnapshot));
        var repriced = Total(oldSession, newTables);
        return new MoMRepricingSplit(
            storedOldTotal,
            recomputedOld,
            newBalanceOnly - recomputedOld,
            newTablesOnly - recomputedOld,
            storedOldTotal + (repriced - recomputedOld));
    }

    private static int Total(IReadOnlyList<MoMSessionChart> charts, ScoringConfiguration scoring)
    {
        return charts.Sum(c => (int)scoring.GetScore(c.Chart, c.Score, c.Plate, c.IsBroken));
    }

    internal static ScoringConfiguration WithSnapshot(ScoringConfiguration source,
        IDictionary<Guid, double>? snapshot)
    {
        return new ScoringConfiguration
        {
            ChartLevelSnapshot = snapshot,
            LevelRatings = new Dictionary<DifficultyLevel, int>(source.LevelRatings),
            SongTypeModifiers = new Dictionary<SongType, double>(source.SongTypeModifiers),
            ChartTypeModifiers = new Dictionary<ChartType, double>(source.ChartTypeModifiers),
            LetterGradeModifiers = new Dictionary<PhoenixLetterGrade, double>(source.LetterGradeModifiers),
            PlateModifiers = new Dictionary<PhoenixPlate, double>(source.PlateModifiers),
            SinglesLetterGradeModifiers = source.SinglesLetterGradeModifiers == null
                ? null
                : new Dictionary<PhoenixLetterGrade, double>(source.SinglesLetterGradeModifiers),
            SinglesPlateModifiers = source.SinglesPlateModifiers == null
                ? null
                : new Dictionary<PhoenixPlate, double>(source.SinglesPlateModifiers),
            PgLetterGradeModifier = source.PgLetterGradeModifier,
            CoOpBaseRating = source.CoOpBaseRating,
            Mix = source.Mix,
            MinimumScore = source.MinimumScore,
            ChartModifiers = new Dictionary<Guid, double>(source.ChartModifiers),
            StageBreakModifier = source.StageBreakModifier,
            CustomAlgorithm = source.CustomAlgorithm,
            Formula = source.Formula,
            AdjustToTime = source.AdjustToTime,
            ContinuousLetterGradeScale = source.ContinuousLetterGradeScale
        };
    }
}
