using System.Globalization;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Components;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Pages.Admin.Parts;

public static class PatchWords
{
    private const int MixesNamed = 3;
    private const string New = "new";

    private static readonly string[] Numbers = ["no", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten"];

    private static readonly IReadOnlyList<(PatchStep Step, string Title)> Steps =
    [
        (PatchStep.Notice, "Read PIUGAME’s notice"), (PatchStep.Videos, "Find the videos on YouTube"), (PatchStep.Boards, "Take names and jackets from PIUGAME"), (PatchStep.Catalog, "Look for them in the catalog"), (PatchStep.Agreement, "Settle what doesn’t agree"),
        (PatchStep.Adding, "Add them")
    ];

    public static IReadOnlyList<TickStep> InSteps(this PatchGatheringRecord gathering)
    {
        if (gathering.Version == null) return [new TickStep("Read PIUGAME’s notices", StateOf(PatchStep.Notice)) { Note = gathering.Nothing?.InWords() ?? gathering.StoppedBy?.AsASentence() }];
        return Steps.Select(each => new TickStep(each.Title, StateOf(each.Step)) { Note = FoundBy(each.Step) ?? (each.Step == gathering.Step ? gathering.StoppedBy?.AsASentence() : null) }).ToArray();

        TickState StateOf(PatchStep step) => step < gathering.Step || gathering is { IsOver: true, StoppedBy: null } ? TickState.Done : step > gathering.Step ? TickState.Waiting : gathering.StoppedBy != null ? TickState.Failed : TickState.Running;

        string? FoundBy(PatchStep step) => step switch
        {
            PatchStep.Notice => gathering.Notice?.InWords(), PatchStep.Videos => gathering.Videos?.InWords(), PatchStep.Boards => gathering.Boards?.InWords(), PatchStep.Catalog => gathering.Catalog?.InWords(), PatchStep.Agreement => gathering.Settled?.InWords(),
            _ => gathering.Added?.InWords()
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
        ChartsFromVideosAlone => "The notice lists no charts for it, and these are the ones its videos show so far.",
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
        NotOnRise { Chart: null } => "RISE has no half-double on a song of that name.",
        NotOnRise half => $"RISE has no {half.Chart} of it{(half.Others.Count == 0 ? "" : $". It has {Named(half.Others)}")}.",
        ChangedSince changed => $"Since you last saw it, {Listed(changed.Changes.Select(InWords))}.",
        NotWritten failed => $"It couldn’t be added: {failed.Why.AsASentence().TrimEnd('.')}.",
        _ => throw new ArgumentOutOfRangeException(nameof(disagreement))
    };

    private static string InWords(PatchChange change)
    {
        var what = change.What switch
        {
            PatchFact.KoreanName => "its Korean name", PatchFact.Artist => "its artist", PatchFact.Channel => "its channel", PatchFact.Bpm => "its BPM", PatchFact.Type => "its type", PatchFact.Length => "its length", PatchFact.StepArtist => $"{change.Chart}’s step artist",
            _ => ""
        };
        return change.What switch
        {
            PatchFact.Jacket => "its jacket changed", PatchFact.Chart => $"{change.Chart} went away", PatchFact.Video => $"{change.Chart} {(change.Is == null ? "lost its video" : "got another video")}", PatchFact.Place => change.Chart == null ? "its place in the catalog changed" : $"{change.Chart} got another place in the catalog",
            _ => change.Is == null ? $"{what} went away, {change.Was}" : $"{what} changed from {change.Was} to {change.Is}"
        };
    }

    public static string LabelOf(PatchQuestion question) => (question.About, question.Key) switch
    {
        (NotOneVideo { Videos.Count: 0 } none, _) => $"A video for {none.Chart}",
        (NotOneVideo several, _) => $"Which video shows {several.Chart}?",
        (VideoOfNoChart { Chart: { } chart }, _) => $"Does the song have {chart}?",
        (VideoOfNoChart, _) => "Which chart does the video show?",
        (OtherChartsOnTheBoards, _) => "Which charts does it have?",
        (TwoSpeeds, _) => "Its BPM",
        (NothingSays { What: PatchDetail.StepArtist } nobody, _) => $"Who made {Named(nobody.Charts)}",
        (NothingSays { What: PatchDetail.Bpm }, _) => "Its BPM",
        (NothingSays { What: PatchDetail.Artist }, _) => "Its artist",
        (NothingSays { What: PatchDetail.Length }, _) => "Its length",
        (NothingSays { What: PatchDetail.Charts } missing, _) => missing.Charts.Count == 0 ? "Its charts" : "Its other charts",
        (NothingSays { What: PatchDetail.Jacket }, _) or (NotOneBoardSong, "jacket") => "Its jacket’s address",
        (NothingSays or NotOneBoardSong or KoreanNameTaken, _) => "Its Korean name, as PIUGAME writes it",
        (SomethingLikeIt or SameNameByAnother, _) => "Is it the same song?",
        (RiseSinglesLeft, _) => "What about them?",
        (SeveralInTheCatalog or OnOtherMixes, _) => "What is it?",
        (PairLeftOpen open, _) => $"Which RISE chart is {open.Chart}?",
        (NoticeUnread unread, _) => $"What “{unread.Words}” means",
        (NotOnRise { Chart: null }, _) => "Its name on RISE",
        (NotOnRise half, _) => $"Which one is {half.Chart}?",
        _ => throw new ArgumentOutOfRangeException(nameof(question))
    };

    public static string? ExampleOf(PatchQuestion question) => question.About switch
    {
        NotOneVideo => "YouTube address", NothingSays { What: PatchDetail.Bpm } => "175, or 90 to 180", NothingSays { What: PatchDetail.Length } => "2:05", NothingSays { What: PatchDetail.Charts } or NoticeUnread => "S4, D12, CO-OP x2", _ => null
    };

    public static string WordsFor(PatchQuestion question, string choice) => question.About switch
    {
        NotOneVideo or VideoOfNoChart { Chart: null } when choice.Length == 0 => "None of them",
        VideoOfNoChart or NotOnRise when choice.Length == 0 => "None, leave it out",
        NotOneVideo several => several.Videos.First(video => video.Id == choice).Title,
        VideoOfNoChart { Chart: { } chart } => $"Yes, add {chart}",
        OtherChartsOnTheBoards others => choice == "boards" ? $"The boards’{(others.OnlyOnTheBoards.Count == 0 ? "" : $": {Named(others.OnlyOnTheBoards)}")}" : $"The notice’s{(others.OnlyInTheUpdate.Count == 0 ? "" : $": {Named(others.OnlyInTheUpdate)}")}",
        TwoSpeeds speeds => $"{choice}, {(choice == speeds.Notice ? "as the notice says" : "as its videos say")}",
        SomethingLikeIt or SameNameByAnother => choice == New ? "No, it’s another song" : $"Yes, it’s {choice}",
        RiseSinglesLeft => "They stay on RISE alone",
        SeveralInTheCatalog or OnOtherMixes => "A new song, beside what the catalog has",
        PairLeftOpen => choice == New ? "None, it’s a new chart" : $"RISE’s S{choice}",
        _ => choice
    };

    public static string InWords(this PatchSettlement settled, bool isIn)
    {
        var (about, choice, goes) = (settled.Question.About, settled.Choice, isIn ? "went" : "goes");
        var outcome = about switch
        {
            TwoSpeeds => $"It {goes} in with {choice}.",
            NotOneVideo video => $"{video.Chart} {goes} in {(choice.Length == 0 ? "without a video" : $"with “{(settled.Video ?? video.Videos.First(each => each.Id == choice)).Title}”")}.",
            VideoOfNoChart { Chart: { } chart } => choice.Length == 0 ? $"{chart} stayed out." : $"{chart} {goes} in too.",
            VideoOfNoChart or NoticeUnread or NotOnRise when choice.Length == 0 => "It was left out.",
            VideoOfNoChart => $"It shows {choice}.",
            OtherChartsOnTheBoards => $"It {goes} in with the {(choice == "boards" ? "boards’" : "notice’s")}.",
            SomethingLikeIt or SameNameByAnother => choice == New ? "It’s another song." : $"It’s {choice}.",
            RiseSinglesLeft => "They stay on RISE alone.",
            SeveralInTheCatalog or OnOtherMixes => $"It {goes} in as a new song.",
            PairLeftOpen open => choice == New ? $"{open.Chart} is a new chart." : $"{open.Chart} is RISE’s S{choice}.",
            NoticeUnread => $"It means {choice}.",
            NotOnRise { Chart: null } => $"RISE calls it {choice}.",
            NotOnRise half => $"{half.Chart} is {choice}.",
            _ => choice.Length == 0 ? "It was left open." : $"You wrote {choice}."
        };
        return $"{InWords(about)} {outcome}{(settled.Reason is { Length: > 0 } reason ? $" Claude’s reason: {reason.TrimEnd('.')}." : "")}";
    }

    public static string InOneLine(this PatchSongRecord song)
    {
        if (song.IsOfRiseMix) return string.Join(" · ", new[] { song.Artist, "RISE MIX, as ghost charts" }.OfType<string>());
        return string.Join(" · ", new[]
        {
            song.Artist ?? "no artist", song.Channel?.GetName() ?? (song.Category == null ? "no channel" : $"no channel for “{song.Category}”"), song.Bpm is { } bpm ? $"{string.Join(" to ", new[] { bpm.Min, bpm.Max }.Distinct().Select(speed => speed.ToString("0.##", CultureInfo.InvariantCulture)))} BPM" : "no BPM", song.Charts.Any(chart => chart.Joins != null) ? "from RISE" : null
        }.OfType<string>());
    }

    public static string Songs(int songs, int charts) => $"{TroubleWords.Times(songs, "song")}, {TroubleWords.Times(charts, "chart")}";

    public static string SoMany(int songsIn, int songs, int chartsIn, int charts)
    {
        return (songsIn, chartsIn) == (songs, charts) ? Songs(songs, charts) : $"{(songsIn == songs ? "" : $"{songsIn} of ")}{TroubleWords.Times(songs, "song")}, {chartsIn} of {TroubleWords.Times(charts, "chart")}";
    }

    private static string InWords(this NothingNewer nothing) => $"Nothing newer than {nothing.Than}{(nothing.WithoutSongs.Count == 0 ? "" : $" with a song in it. {Listed(nothing.WithoutSongs)} only {(nothing.WithoutSongs.Count == 1 ? "changes" : "change")} what’s there")}";

    private static string InWords(this NoticeInNumbers notice) => $"{notice.Version}: {(notice.SongsWithCharts == notice.Songs ? Songs(notice.Songs, notice.Charts) : $"{TroubleWords.Times(notice.Songs, "song")}, {notice.SongsWithCharts} of them with their charts")}{(notice.RiseMix == 0 ? "" : $", and half-doubles of {TroubleWords.Times(notice.RiseMix, "song")} for RISE MIX")}";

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
            Said(found.New, "is new", "are new"), Said(found.Joining, "came from RISE and joins its charts", "came from RISE and join their charts"), Said(found.InAlready, "is in already", "are in already"), Said(found.PartlyIn, "is in and gets the charts it lacks", "are in and get the charts they lack"), Said(found.Doubtful, "may be in the catalog already", "may be in the catalog already")
        }.OfType<string>());

        static string? Said(int count, string one, string many) => count == 0 ? null : $"{count} {(count == 1 ? one : many)}";
    }

    private static string InWords(this SettledInNumbers found) => found switch
    {
        { Settled: 0, Left: 0 } => "Everything agrees", { Left: 0 } => $"{TroubleWords.Times(found.Settled, "thing")} settled", { Settled: 0 } => $"{TroubleWords.Times(found.Left, "thing")} left for you",
        _ => $"{TroubleWords.Times(found.Settled, "thing")} settled, {found.Left} left for you"
    };

    private static string InWords(this AddedInNumbers found)
    {
        var mix = found.HalfDoubles == 0 ? "" : $", and RISE MIX has {TroubleWords.Times(found.HalfDoubles, "more half-double")}";
        var waits = found.Waiting == 0 ? "" : $", {found.Waiting} {(found.Waiting == 1 ? "waits" : "wait")}";
        return found switch
        {
            { Songs: 0, HalfDoubles: 0, Waiting: 0 } => "Nothing was missing", { Songs: 0, HalfDoubles: 0 } => $"Nothing was added{waits}", { Songs: 0 } => $"RISE MIX has {TroubleWords.Times(found.HalfDoubles, "more half-double")}{waits}",
            { Waiting: 0 } => $"{TroubleWords.Times(found.Songs, "song")} and {TroubleWords.Times(found.Charts, "chart")} are in{mix}", _ => $"{TroubleWords.Times(found.Songs, "song")} {(found.Songs == 1 ? "is" : "are")} in{mix}{waits}"
        };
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
        PatchDetail.Bpm => "Neither the notice nor a video says its BPM.", PatchDetail.Length => "No video says how long it is.", PatchDetail.Charts => $"Neither the notice nor a video names a chart of it.{(missing.Charts.Count == 0 ? "" : $" PIUGAME’s boards have {Named(missing.Charts)}.")}",
        _ => $"No video says who made {Named(missing.Charts)}."
    };

    private static string Apart(string othersHave, IReadOnlyList<UpdateChart> theirs, IReadOnlyList<UpdateChart> ours, string othersDoNot)
    {
        return string.Join(" ", new[] { theirs.Count > 0 ? $"{othersHave} {Named(theirs)}, and the update doesn’t." : null, ours.Count > 0 ? $"The update has {Named(ours)}, and {othersDoNot}." : null }.OfType<string>());
    }

    private static string Named(IEnumerable<UpdateChart> charts) => Listed(charts.Select(chart => chart.ToString()));

    private static string Quoted(PatchVideoRecord video) => $"“{video.Title}”";

    public static string Listed(IEnumerable<string> each) => each.ToArray() switch { [] => "", [var one] => one, [.. var first, var last] => $"{string.Join(", ", first)} and {last}" };

    private static string Number(int count) => count < Numbers.Length ? Numbers[count] : count.ToString(CultureInfo.InvariantCulture);

    public static string AsASentence(this string reason) => reason.ReplaceLineEndings("\n").Split('\n')[0];
}
