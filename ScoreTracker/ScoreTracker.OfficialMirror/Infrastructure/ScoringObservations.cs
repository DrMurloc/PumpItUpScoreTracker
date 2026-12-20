using Microsoft.Extensions.Logging;
using ScoreTracker.OfficialMirror.Infrastructure.Apis.Dtos;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.OfficialMirror.Infrastructure;

internal static class ScoringObservations
{
    private const double PumbilityTolerance = 0.011;

    private const int UnverifiedGradeCeiling = 800_000;

    public static void ObserveGrades(ILogger logger, MixEnum mix,
        IEnumerable<PiuGameGetRecentScoresResult> plays)
    {
        if (!logger.IsEnabled(LogLevel.Information)) return;

        foreach (var play in plays)
        {
            if (play.Grade == null || play.Score == null) continue;

            var ours = play.Score.Value.LetterGradeFor(mix);
            var disagrees = play.Grade.Value != ours;

            if (!disagrees && (int)play.Score.Value >= UnverifiedGradeCeiling) continue;

            logger.LogInformation(
                "ScoringObservation {Observation}: {Mix} {Score} printed {SiteGrade}, we say {OurGrade} " +
                "({Verdict}); the floor we ship for the printed grade is {OurFloor}. broken={IsBroken}",
                disagrees ? "GradeDisagreement" : "LowBandGrade", mix, (int)play.Score,
                play.Grade.Value.GetName(), ours.GetName(), disagrees ? "MISMATCH" : "agrees",
                (int)play.Grade.Value.GetMinimumScoreFor(mix), play.IsBroken);
        }
    }

    public static void ObservePumbility(ILogger logger, MixEnum mix,
        IEnumerable<PiuGameGetPumbilityResult.Entry> entries)
    {
        if (!logger.IsEnabled(LogLevel.Information)) return;

        var config = ScoringConfiguration.PumbilityScoring(mix, false);
        foreach (var entry in entries)
        {
            if (entry.Value <= 0 || entry.Grade == null) continue;

            var plate = entry.Plate ?? PhoenixPlate.RoughGame;
            var grade = entry.Grade.Value;
            var ours = config.GetScore(entry.ChartType, entry.Level, grade.GetMinimumScoreFor(mix), plate);

            var shippedGrade = config.LetterGradeModifierFor(grade, entry.ChartType);
            var shippedPlate = config.PlateModifierFor(plate, entry.ChartType);

            var divisor = shippedGrade + shippedPlate;
            var unit = divisor > 0 ? ours / divisor : 0;

            logger.LogInformation(
                "ScoringObservation {Observation}: {Plate} {ChartType} lvl {Level} grade {Grade} — " +
                "official {Official}, ours {Ours}, delta {Delta}, verdict {Verdict}. " +
                "implied grade multiplier {ImpliedGrade} (ship {ShippedGrade}), " +
                "implied plate bonus {ImpliedPlate} (ship {ShippedPlate})",
                "PumbilityRow", plate.GetShorthand(), entry.ChartType, entry.Level, grade.GetName(),
                entry.Value.ToString("F2"), ours.ToString("F2"), (ours - entry.Value).ToString("F2"),
                Math.Abs(ours - entry.Value) <= PumbilityTolerance ? "match" : "MISMATCH",
                unit <= 0 ? "?" : (entry.Value / unit - shippedPlate).ToString("F4"),
                shippedGrade.ToString("F2"),
                unit <= 0 ? "?" : (entry.Value / unit - shippedGrade).ToString("F4"),
                shippedPlate.ToString("F3"));
        }
    }
}
