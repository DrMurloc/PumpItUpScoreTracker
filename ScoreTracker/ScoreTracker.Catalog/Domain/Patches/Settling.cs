using System.Globalization;
using System.Text.RegularExpressions;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Catalog.Domain.Patches;

internal static partial class Settling
{
    private static readonly IReadOnlyDictionary<string, ChartType> Kinds = new Dictionary<string, ChartType>(StringComparer.OrdinalIgnoreCase) { ["S"] = ChartType.Single, ["D"] = ChartType.Double, ["C"] = ChartType.CoOp };

    public static string? ChoiceIn(this PatchSongRecord song, PatchDisagreement about) => song.Settled.FirstOrDefault(each => PatchJson.AreTheSame(each.Question.About, about))?.Choice;

    public static bool WasTyped(this PatchSettlement settlement) => settlement.Question.Choices == null && settlement.Reason == null;

    public static PatchSongRecord AsSettledBefore(this PatchSongRecord song, IReadOnlyList<PatchSettlement> before)
    {
        return before.Aggregate(song, (settled, each) => PlaceInTheCatalog.IsAboutTheCatalog(each.Question.About) && each.Question.About is not KoreanNameTaken ? settled with { Settled = [.. settled.Settled, each] }
            : settled.Disagreements.Concat(song.Disagreements).Any(about => PatchJson.AreTheSame(about, each.Question.About)) ? settled.With(each) ?? settled : settled);
    }

    public static PatchPlanRecord With(this PatchPlanRecord plan, IReadOnlyDictionary<PatchSongRecord, IReadOnlyList<PatchSettlement>> chosen)
    {
        var songs = plan.Songs.Select(song => chosen.TryGetValue(song, out var its) ? its.Aggregate(song, (settled, each) => settled.With(each) ?? settled) : song).ToArray();
        var used = songs.SelectMany(song => song.Charts).Select(chart => chart.VideoId).ToHashSet();
        return plan with { Songs = songs, Loose = plan.Loose.Select(about => about is VideosOfNoSong videos && videos.Videos.Any(IsUsed) ? videos with { Videos = videos.Videos.Where(video => !IsUsed(video)).ToArray(), Charts = [] } : about).Where(about => about is not VideosOfNoSong { Videos.Count: 0 }).ToArray() };

        bool IsUsed(PatchVideoRecord video) => used.Contains(video.Id);
    }

    public static (PatchSongRecord Song, IReadOnlyList<string> Wrong) Answered(this PatchSongRecord song, IReadOnlyDictionary<string, string> answers, IReadOnlyDictionary<string, PatchVideoRecord> videos)
    {
        var wrong = new List<string>();
        var settled = song;
        foreach (var question in PatchQuestions.Of(song))
        {
            var answer = answers.GetValueOrDefault(question.Key)?.Trim() ?? "";
            var isOffered = question.Choices?.Contains(answer) ?? (answer.Length > 0 || question.MayStayEmpty);
            if (isOffered && settled.With(new PatchSettlement(question, answer, null) { Video = videos.GetValueOrDefault(question.Key) }) is { } further) settled = further;
            else wrong.Add(question.Key);
        }

        return (settled with { Disagreements = settled.Disagreements.Where(about => about is not (ChartsFromVideosAlone or ChangedSince or NotWritten)).ToArray() }, wrong);
    }

    public static PatchSongRecord? With(this PatchSongRecord song, PatchSettlement settlement)
    {
        var (about, key, choice) = (settlement.Question.About, settlement.Question.Key, settlement.Choice);
        return Apply() is not { } changed ? null : changed with
        {
            Disagreements = changed.Disagreements.Where(each => !PatchJson.AreTheSame(each, about)).ToArray(), Settled = [.. song.Settled, settlement]
        };

        PatchSongRecord? Apply() => about switch
        {
            NotOneVideo video => Filmed(song, video.Chart, video.Videos.FirstOrDefault(each => each.Id == choice) ?? settlement.Video, choice) is { } filmed ? settlement.Reason == null ? filmed : AskingWhoMade(filmed, video.Chart) : null,
            VideoOfNoChart { Chart: { } chart } video => choice == PatchQuestions.None ? song : song with { Charts = InOrder([.. song.Charts, new PatchChartRecord(chart, video.Video.Id, video.Video.StepArtist, null)]) },
            VideoOfNoChart video => choice == PatchQuestions.None ? song : Filmed(song, song.Charts.First(each => each.Chart.ToString() == choice).Chart, video.Video, choice),
            OtherChartsOnTheBoards others => choice == PatchQuestions.AsTheBoardsSay ? AsOnTheBoards(song, others) : song,
            NoticeUnread => ChartsIn(choice) is { } charts ? WithMore(song, charts) : null,
            SomethingLikeIt or SameNameByAnother or SeveralInTheCatalog or OnOtherMixes or RiseSinglesLeft or PairLeftOpen or NotOnRise => song,
            NothingSays { What: PatchDetail.Charts } missing => ChartsIn(choice) is { Count: > 0 } charts ? WithMore(song, [.. missing.Charts, .. charts]) : null,
            _ => Written(song, key, choice)
        };
    }

    private static PatchSongRecord? Written(PatchSongRecord song, string key, string written)
    {
        switch (key)
        {
            case PatchQuestions.KoreanName: return song with { KoreanName = written, Type = song.Type ?? PatchPlanner.TypeOf(song.Name) };
            case PatchQuestions.Artist: return song with { Artist = written };
            case PatchQuestions.Jacket: return Uri.TryCreate(written, UriKind.Absolute, out var jacket) && jacket.Scheme == Uri.UriSchemeHttps ? song with { Jacket = jacket } : null;
            case PatchQuestions.Bpm: return ChannelVideo.BpmIn(written) is { } bpm ? song with { Bpm = bpm } : null;
            case PatchQuestions.Length: return Minutes().Match(written) is { Success: true } length ? song with { Length = new TimeSpan(0, Number(length.Groups[1]), Number(length.Groups[2])) } : null;
            default: return song with { Charts = song.Charts.Select(chart => written.Length > 0 && chart is { VideoId: not null, StepArtist: null } ? chart with { StepArtist = written } : chart).ToArray() };
        }
    }

    private static PatchSongRecord? Filmed(PatchSongRecord song, UpdateChart chart, PatchVideoRecord? video, string choice)
    {
        if (choice == PatchQuestions.None) return song;
        return video == null ? null : song with
        {
            Charts = song.Charts.Select(each => each.Chart == chart ? each with { VideoId = video.Id, StepArtist = video.StepArtist, VideoChannel = video.Channel } : each).ToArray(),
            Disagreements = song.Disagreements.Where(about => about switch { VideoOfNoChart stray => stray.Video.Id != video.Id, NotOneVideo one => one.Chart != chart, _ => true }).ToArray()
        };
    }

    private static PatchSongRecord AskingWhoMade(PatchSongRecord song, UpdateChart chart)
    {
        if (!song.Charts.Any(each => each.Chart == chart && each is { VideoId: not null, StepArtist: null })) return song;
        var asked = song.Disagreements.OfType<NothingSays>().Where(about => about.What == PatchDetail.StepArtist).ToArray();
        return song with { Disagreements = [.. song.Disagreements.Except(asked), new NothingSays(PatchDetail.StepArtist, [.. asked.SelectMany(about => about.Charts), chart])] };
    }

    private static PatchSongRecord AsOnTheBoards(PatchSongRecord song, OtherChartsOnTheBoards others)
    {
        var (charts, more) = (song.Charts.ToList(), new List<UpdateChart>());
        foreach (var type in others.OnlyOnTheBoards.Concat(others.OnlyInTheUpdate).Select(chart => chart.Type).Distinct())
        {
            var (there, here) = (others.OnlyOnTheBoards.Where(chart => chart.Type == type).ToArray(), others.OnlyInTheUpdate.Where(chart => chart.Type == type).ToArray());
            foreach (var chart in here)
            {
                var (at, place) = (charts.FindIndex(each => each.Chart == chart), Array.IndexOf(here, chart));
                if (there.Length == here.Length) charts[at] = charts[at] with { Chart = there[place] };
                else charts.RemoveAt(at);
            }

            if (there.Length != here.Length) more.AddRange(there);
        }

        return WithMore(song with { Charts = InOrder(charts) }, more);
    }

    private static PatchSongRecord WithMore(PatchSongRecord song, IReadOnlyCollection<UpdateChart> charts)
    {
        var more = charts.Except(song.Charts.Select(chart => chart.Chart)).OrderBy(chart => chart.Type).ThenBy(chart => chart.Level).ToArray();
        return song with { Charts = InOrder([.. song.Charts, .. more.Select(chart => new PatchChartRecord(chart, null, null, null))]), Disagreements = [.. song.Disagreements, .. more.Select(chart => new NotOneVideo(chart, []))] };
    }

    private static PatchChartRecord[] InOrder(IEnumerable<PatchChartRecord> charts) => charts.OrderBy(chart => chart.Chart.Type).ThenBy(chart => chart.Chart.Level).ToArray();

    public static IReadOnlyList<UpdateChart>? ChartsIn(string written)
    {
        var charts = written.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Select(each => AChart().Match(each)).ToArray();
        return charts.All(chart => chart.Success && DifficultyLevel.IsValid(Number(chart.Groups[2]))) ? charts.Select(chart => new UpdateChart(Kinds[chart.Groups[1].Value[..1]], Number(chart.Groups[2]))).Distinct().ToArray() : null;
    }

    private static int Number(Capture written) => int.Parse(written.Value, CultureInfo.InvariantCulture);

    [GeneratedRegex(@"^(\d{1,2}):([0-5]\d)$")]
    private static partial Regex Minutes();

    [GeneratedRegex(@"^(S|D|CO-?OP)\s*X?\s*(\d{1,2})$", RegexOptions.IgnoreCase)]
    private static partial Regex AChart();
}
