using System.Globalization;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Catalog.Domain.Patches;

internal static class PatchQuestions
{
    public const string None = "";
    public const string IsNew = "new";
    public const string OnRiseAlone = "on rise alone";
    public const string ItHasIt = "it has it";
    public const string AsTheNoticeSays = "notice";
    public const string AsTheBoardsSay = "boards";
    public const string KoreanName = "korean name";
    public const string Jacket = "jacket";
    public const string Artist = "artist";
    public const string Bpm = "bpm";
    public const string Length = "length";
    public const string Charts = "charts";
    public const string StepArtist = "step artist";

    public static string VideoOf(UpdateChart chart) => $"video of {chart}";

    public static IReadOnlyList<PatchQuestion> Of(PatchSongRecord song) => song.Disagreements.SelectMany(about => Of(song, about)).ToArray();

    public static IReadOnlyList<PatchQuestion> ForAModel(PatchSongRecord song, IReadOnlyList<PatchVideoRecord> ofNoSong)
    {
        return Of(song).Select(question => question.About switch
        {
            TwoSpeeds or SomethingLikeIt or SameNameByAnother => question,
            NotOneVideo { Videos.Count: > 0 } several => question with { Choices = several.Videos.Select(video => video.Id).ToArray() },
            NotOneVideo when Spare(song).Concat(ofNoSong).Select(video => video.Id).Distinct().ToArray() is { Length: > 0 } spare => question with { Choices = spare },
            _ => null
        }).OfType<PatchQuestion>().ToArray();
    }

    public static IEnumerable<PatchVideoRecord> Spare(PatchSongRecord song) => song.Disagreements.OfType<VideoOfNoChart>().Select(each => each.Video);

    private static PatchQuestion[] Of(PatchSongRecord song, PatchDisagreement about) => about switch
    {
        NotOneVideo { Videos.Count: 0 } none => [new PatchQuestion(VideoOf(none.Chart), about, null, true)],
        NotOneVideo several => [new PatchQuestion(VideoOf(several.Chart), about, [.. several.Videos.Select(video => video.Id), None])],
        VideoOfNoChart { Chart: { } chart } video => [new PatchQuestion($"{chart} of {video.Video.Id}", about, [ItHasIt, None])],
        VideoOfNoChart video => [new PatchQuestion($"chart of {video.Video.Id}", about, [.. song.Charts.Where(chart => chart.VideoId == null).Select(chart => chart.Chart.ToString()), None])],
        OtherChartsOnTheBoards => [new PatchQuestion(Charts, about, [AsTheNoticeSays, AsTheBoardsSay])],
        NotOneBoardSong => [new PatchQuestion(KoreanName, about, null), new PatchQuestion(Jacket, about, null)],
        TwoSpeeds speeds => [new PatchQuestion(Bpm, about, speeds.InVideos.Select(each => each.Bpm).Prepend(speeds.Notice).OfType<string>().Where(bpm => ChannelVideo.BpmIn(bpm) != null).Distinct().ToArray())],
        NothingSays missing => [new PatchQuestion(KeyOf(missing.What), about, null, missing.What == PatchDetail.StepArtist)],
        KoreanNameTaken => [new PatchQuestion(KoreanName, about, null)],
        SomethingLikeIt like => [new PatchQuestion("song", about, [.. like.Names, IsNew])],
        SameNameByAnother another => [new PatchQuestion("song", about, [another.Name, IsNew])],
        RiseSinglesLeft => [new PatchQuestion("rise alone", about, [OnRiseAlone])],
        SeveralInTheCatalog or OnOtherMixes => [new PatchQuestion("song", about, [IsNew])],
        PairLeftOpen open => [new PatchQuestion($"pair of {open.Chart}", about, [.. open.RiseLevels.Select(level => level.ToString(CultureInfo.InvariantCulture)), IsNew])],
        NoticeUnread unread => [new PatchQuestion($"charts of {unread.Words}", about, null, true)],
        NotOnRise { Chart: { } chart } missing => [new PatchQuestion($"half-double of {chart}", about, [.. missing.Others.Select(other => other.ToString()), None])],
        NotOnRise => [new PatchQuestion("name on rise", about, null, true)],
        _ => []
    };

    private static string KeyOf(PatchDetail detail) => detail switch
    {
        PatchDetail.KoreanName => KoreanName, PatchDetail.Jacket => Jacket, PatchDetail.Artist => Artist, PatchDetail.Bpm => Bpm, PatchDetail.Length => Length, PatchDetail.Charts => Charts, _ => StepArtist
    };
}
