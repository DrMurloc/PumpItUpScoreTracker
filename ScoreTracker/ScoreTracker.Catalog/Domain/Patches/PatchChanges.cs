using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Catalog.Domain.Patches;

internal static class PatchChanges
{
    public static PatchSongRecord ComparedWith(this PatchSongRecord song, PatchSongRecord shown)
    {
        var askedAgain = PatchQuestions.Of(song).Select(question => question.Key).ToHashSet();
        var typed = shown.Settled.Where(each => each.WasTyped() && askedAgain.Contains(each.Question.Key)).ToArray();
        var changes = Between(shown, song).Where(change => !typed.Any(each => CameWith(each, change))).ToArray();
        return changes.Length == 0 ? song : song with { Disagreements = [.. song.Disagreements, new ChangedSince(changes)] };
    }

    private static IEnumerable<PatchChange> Between(PatchSongRecord shown, PatchSongRecord now)
    {
        return
        [
            .. Said(PatchFact.KoreanName, shown.KoreanName, now.KoreanName), .. Said(PatchFact.Artist, shown.Artist, now.Artist), .. Said(PatchFact.Channel, shown.Channel?.GetName(), now.Channel?.GetName()), .. Said(PatchFact.Bpm, shown.Bpm?.ToString(), now.Bpm?.ToString()),
            .. Said(PatchFact.Type, shown.Type?.ToString(), now.Type?.ToString()), .. Said(PatchFact.Length, $"{shown.Length:m\\:ss}", $"{now.Length:m\\:ss}"), .. Said(PatchFact.Jacket, shown.Jacket?.ToString(), now.Jacket?.ToString()),
            .. shown.Charts.SelectMany(was => now.Charts.FirstOrDefault(each => each.Chart == was.Chart) is not { } chart ? [new PatchChange(PatchFact.Chart, was.Chart, was.Chart.ToString(), null)]
                : Said(PatchFact.Video, was.VideoId, chart.VideoId, was.Chart).Concat(Said(PatchFact.StepArtist, was.StepArtist, chart.StepArtist, was.Chart)).Concat(Said(PatchFact.Place, was.Joins?.ToString(), chart.Joins?.ToString(), was.Chart))),
            .. shown.Standing == now.Standing && shown.SongId == now.SongId ? Array.Empty<PatchChange>() : [new PatchChange(PatchFact.Place, null, shown.Standing.ToString(), now.Standing.ToString())]
        ];
    }

    private static bool CameWith(PatchSettlement typed, PatchChange change) => change.What == PatchFact.Place || change.Is == null && typed.Question switch
    {
        { Key: PatchQuestions.KoreanName } => change.What is PatchFact.KoreanName or PatchFact.Type,
        { Key: PatchQuestions.Artist } => change.What == PatchFact.Artist,
        { Key: PatchQuestions.Jacket } => change.What == PatchFact.Jacket,
        { Key: PatchQuestions.Bpm } => change.What == PatchFact.Bpm,
        { Key: PatchQuestions.Length } => change.What == PatchFact.Length,
        { Key: PatchQuestions.StepArtist } => change.What == PatchFact.StepArtist,
        { About: NotOneVideo video } => change.What is PatchFact.Video or PatchFact.StepArtist && change.Chart == video.Chart,
        { About: NotOnRise } => change.What == PatchFact.Chart,
        _ => change is { What: PatchFact.Chart, Chart: { } chart } && Settling.ChartsIn(typed.Choice)?.Contains(chart) == true
    };

    private static IEnumerable<PatchChange> Said(PatchFact what, string? was, string? now, UpdateChart? chart = null) => string.IsNullOrEmpty(was) || was == now ? [] : [new PatchChange(what, chart, was, string.IsNullOrEmpty(now) ? null : now)];
}
