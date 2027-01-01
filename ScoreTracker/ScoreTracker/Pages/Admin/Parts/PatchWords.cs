using System.Globalization;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Components;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Pages.Admin.Parts;

public static class PatchWords
{
    private const int MixesNamed = 3;

    private static readonly string[] Numbers = ["no", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten"];

    private static readonly IReadOnlyList<(PatchStep Step, string Title)> Steps =
    [
        (PatchStep.Notice, "Read PIUGAME’s notice"), (PatchStep.Videos, "Find the videos on YouTube"), (PatchStep.Boards, "Take names and jackets from PIUGAME"), (PatchStep.Catalog, "Look for them in the catalog"), (PatchStep.Agreement, "Settle what doesn’t agree")
    ];

    public static IReadOnlyList<TickStep> InSteps(this PatchGatheringRecord gathering)
    {
        if (gathering.Notice == null) return [new TickStep("Read PIUGAME’s notices", StateOf(PatchStep.Notice)) { Note = gathering.Nothing?.InWords() ?? gathering.StoppedBy?.AsASentence() }];
        return Steps.Select(each => new TickStep(each.Title, StateOf(each.Step)) { Note = FoundBy(each.Step) ?? gathering.StoppedBy?.AsASentence() }).ToArray();

        TickState StateOf(PatchStep step) => step < gathering.Step || gathering is { IsOver: true, StoppedBy: null } ? TickState.Done : step > gathering.Step ? TickState.Waiting : gathering.StoppedBy != null ? TickState.Failed : TickState.Running;

        string? FoundBy(PatchStep step) => step switch
        {
            PatchStep.Notice => gathering.Notice.InWords(), PatchStep.Videos => gathering.Videos?.InWords(), PatchStep.Boards => gathering.Boards?.InWords(), PatchStep.Catalog => gathering.Catalog?.InWords(),
            _ => gathering.Disagreements switch { null => null, 0 => "Everything agrees", 1 => "1 thing doesn’t agree", { } many => $"{many} things don’t agree" }
        };
    }

    public static string InWords(this IReadOnlyList<PatchDisagreement> disagreements)
    {
        var notFilmed = disagreements.OfType<NotOneVideo>().Where(each => each.Videos.Count == 0).ToArray();
        var others = notFilmed.Length < 2 ? disagreements : disagreements.Except(notFilmed);
        return string.Join(" ", (notFilmed.Length < 2 ? [] : new[] { $"{Named(notFilmed.Select(each => each.Chart))} have no official video." }).Concat(others.Select(InWords)));
    }

    private static string InWords(PatchDisagreement disagreement) => disagreement switch
    {
        NotOneVideo { Videos.Count: 0 } none => $"{none.Chart} has no official video.",
        NotOneVideo several => $"{several.Chart} has {Number(several.Videos.Count)} videos: {Listed(several.Videos.Select(Quoted))}.",
        VideoOfNoChart { Chart: { } chart } video => $"A video shows {chart}, which the notice doesn’t list: {Quoted(video.Video)}.",
        VideoOfNoChart video => $"A video doesn’t say in its title which chart it shows: {Quoted(video.Video)}.",
        VideosOfNoSong videos => $"{(videos.Videos.Count == 1 ? "A video shows" : $"{Number(videos.Videos.Count).AsAStart()} videos show")} “{videos.Song}”, which the notice doesn’t name and Phoenix 2 doesn’t have{(videos.Charts.Count == 0 ? "" : $": {Named(videos.Charts)}")}.",
        OtherChartsOnTheBoards charts => Apart("PIUGAME’s boards have", charts.OnlyOnTheBoards, charts.OnlyInTheUpdate, "PIUGAME’s boards don’t"),
        NotOneBoardSong { OnTheBoards.Count: 0 } => "It isn’t on PIUGAME’s boards, so it has no jacket and no Korean name.",
        NotOneBoardSong several => $"PIUGAME’s boards have {Number(several.OnTheBoards.Count)} songs of that name: {Listed(several.OnTheBoards)}.",
        TwoSpeeds speeds => $"{(speeds.Notice == null ? "Its videos don’t agree on the BPM." : $"The notice says {speeds.Notice} BPM.")} {InVideos(speeds.InVideos)}",
        NothingSays missing => Missing(missing),
        KoreanNameTaken taken => $"Its Korean name, {taken.KoreanName}, is also that of {Listed(taken.By)}.",
        SomethingLikeIt like => $"The catalog has {Listed(like.Names)} by the same artist. It may be the same song.",
        SeveralInTheCatalog several => $"The catalog has {Number(several.Names.Count)} songs of that name.",
        OtherChartsOnPhoenix2 charts => $"Phoenix 2 has it already, with other charts. {Apart("The catalog has", charts.OnlyInTheCatalog, charts.OnlyInTheUpdate, "the catalog doesn’t")}",
        OnOtherMixes { Mixes.Count: 0 } => "The catalog has it already, without a chart.",
        OnOtherMixes other => $"The catalog has it already, on {Listed(other.Mixes.OrderByDescending(mix => mix.DisplayOrder()).Take(MixesNamed).Select(mix => mix.GetName()).Concat(other.Mixes.Count > MixesNamed ? [$"{other.Mixes.Count - MixesNamed} more"] : []))}.",
        SameNameByAnother another => $"The catalog has “{another.Name}” from RISE, by {another.Artist}. It may be another song.",
        RiseSinglesLeft left => $"RISE also has {Listed(left.Levels.Select(level => $"S{level}"))}, which no chart of the update comes from.",
        PairLeftOpen open => $"{open.Chart} is more than one level from the RISE single it may come from: {Listed(open.RiseLevels.Select(level => $"S{level}"))}.",
        NoticeUnread unread => $"The notice says “{unread.Words}”, which can’t be read.",
        SongsMissing songs => $"The notice says {songs.Promised} songs, and {songs.Listed} could be read.",
        _ => throw new ArgumentOutOfRangeException(nameof(disagreement))
    };

    public static string InOneLine(this PatchSongRecord song)
    {
        return string.Join(" · ", new[]
        {
            song.Artist ?? "no artist", song.Channel?.GetName() ?? (song.Category == null ? "no channel" : $"no channel for “{song.Category}”"), song.Bpm is { } bpm ? $"{string.Join(" to ", new[] { bpm.Min, bpm.Max }.Distinct().Select(speed => speed.ToString("0.##", CultureInfo.InvariantCulture)))} BPM" : "no BPM", song.Standing == PatchStanding.Joins ? "from RISE" : null
        }.OfType<string>());
    }

    public static string Songs(int songs, int charts) => $"{TroubleWords.Times(songs, "song")}, {TroubleWords.Times(charts, "chart")}";

    private static string InWords(this NothingNewer nothing) => $"Nothing newer than {nothing.Than}{(nothing.WithoutSongs.Count == 0 ? "" : $" with a song in it. {Listed(nothing.WithoutSongs)} only {(nothing.WithoutSongs.Count == 1 ? "changes" : "change")} what’s there")}";

    private static string InWords(this NoticeInNumbers notice) => $"{notice.Version}: {(notice.SongsWithCharts == notice.Songs ? Songs(notice.Songs, notice.Charts) : $"{TroubleWords.Times(notice.Songs, "song")}, {notice.SongsWithCharts} of them with their charts")}";

    private static string InWords(this VideosInNumbers found)
    {
        var without = found.Charts - found.ChartsWithOne;
        return found.Charts == 0 ? TroubleWords.Times(found.Videos, "video") : $"{TroubleWords.Times(found.Videos, "video")}, {(without == 0 ? "and every chart has exactly one" : without == found.Charts ? $"and none of {TroubleWords.Times(found.Charts, "chart")} has exactly one" : $"and all but {Number(without)} of {found.Charts} charts have exactly one")}";
    }

    private static string InWords(this BoardsInNumbers found) => $"{TroubleWords.Times(found.Jackets, "jacket")}, {TroubleWords.Times(found.KoreanNames, "Korean name")}";

    private static string InWords(this CatalogInNumbers found)
    {
        return string.Join(". ", new[]
        {
            Said(found.New, "is new", "are new"), Said(found.Joining, "came from RISE and joins its charts", "came from RISE and join their charts"), Said(found.InAlready, "is in already", "are in already"), Said(found.Doubtful, "may be in the catalog already", "may be in the catalog already")
        }.OfType<string>());

        static string? Said(int count, string one, string many) => count == 0 ? null : $"{count} {(count == 1 ? one : many)}";
    }

    private static string InVideos(IReadOnlyList<(string Bpm, int Videos)> speeds)
    {
        return speeds switch
        {
            [(var bpm, 1)] => $"Its one video says {bpm}.",
            [(var bpm, var many)] => $"All {Number(many)} videos say {bpm}.",
            _ => $"Of its videos, {Listed(speeds.Select(each => $"{Number(each.Videos)} {(each.Videos == 1 ? "says" : "say")} {each.Bpm}"))}."
        };
    }

    private static string Missing(NothingSays missing) => missing.What switch
    {
        PatchDetail.KoreanName => "PIUGAME’s boards give it no Korean name.", PatchDetail.Jacket => "PIUGAME’s boards have no jacket for it.", PatchDetail.Artist => "Neither the notice nor a video names its artist.",
        PatchDetail.Bpm => "Neither the notice nor a video says its BPM.", PatchDetail.Length => "No video says how long it is.", PatchDetail.Charts => "Neither the notice nor a video names a chart of it.",
        _ => $"No video says who made {Named(missing.Charts)}."
    };

    private static string Apart(string othersHave, IReadOnlyList<UpdateChart> theirs, IReadOnlyList<UpdateChart> ours, string othersDoNot)
    {
        return string.Join(" ", new[] { theirs.Count > 0 ? $"{othersHave} {Named(theirs)}, and the update doesn’t." : null, ours.Count > 0 ? $"The update has {Named(ours)}, and {othersDoNot}." : null }.OfType<string>());
    }

    private static string Named(IEnumerable<UpdateChart> charts) => Listed(charts.Select(chart => chart.ToString()));

    private static string Quoted(PatchVideoRecord video) => $"“{video.Title}”";

    private static string Listed(IEnumerable<string> each) => each.ToArray() switch { [] => "", [var one] => one, [.. var first, var last] => $"{string.Join(", ", first)} and {last}" };

    private static string Number(int count) => count < Numbers.Length ? Numbers[count] : count.ToString(CultureInfo.InvariantCulture);

    private static string AsASentence(this string reason) => reason.ReplaceLineEndings("\n").Split('\n')[0];
}
