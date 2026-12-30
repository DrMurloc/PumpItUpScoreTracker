using ScoreTracker.Components;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Services;

namespace ScoreTracker.Web.Components.ChartDetails;

public static class ScoreEntries
{
    public static ScoreEntry? Of(OwnBest? best) => best switch
    {
        { InLetters: { } letters } => new ScoreEntry(letters.LetterGrade, letters.Score, letters.IsBroken),
        { InPoints: { } points } => Of(points),
        _ => null
    };

    public static ScoreEntry Of(RecordedPhoenixScore best) => InPoints(best.Score, best.Plate, best.IsBroken);

    public static ScoreEntry Of(ScoreJournalEntry play) => play is { LegacyGrade: { } grade } && play.Mix.UsesLegacyScoring()
        ? new ScoreEntry(grade, play.LegacyScore, play.IsBroken)
        : InPoints(play.Score, play.Plate, play.IsBroken);

    private static ScoreEntry InPoints(PhoenixScore? score, PhoenixPlate? plate, bool isBroken) => score switch
    {
        { } number => new ScoreEntry(number, isBroken ? ScoreResult.Broken : plate),
        _ => new ScoreEntry(isBroken ? ScoreResult.Broken : plate)
    };
}
