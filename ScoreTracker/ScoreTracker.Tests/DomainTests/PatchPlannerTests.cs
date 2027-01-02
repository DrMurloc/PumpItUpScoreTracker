using System;
using System.Collections.Generic;
using System.Linq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Domain.Patches;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class PatchPlannerTests
{
    private readonly List<NoticeSong> _songs = [];
    private readonly List<ChannelVideo> _videos = [];
    private readonly List<OfficialBoard> _boards = [];
    private readonly Dictionary<string, string> _korean = [];
    private readonly List<CatalogSong> _catalog = [];
    private readonly List<(string, string)> _koreanInTheCatalog = [];
    private int _promised;
    private string[] _unread = [];

    private static UpdateChart[] Charts(string charts) => charts.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(written => written.StartsWith('C') ? new UpdateChart(ChartType.CoOp, int.Parse(written[1..])) : new UpdateChart(written[0] == 'S' ? ChartType.Single : ChartType.Double, int.Parse(written[1..]))).ToArray();

    private void GivenASong(string name, string charts = "S17 D20", string? bpm = "175", string? videos = null, string? boards = null, string korean = "스카이폴", bool isInTheNoticeWithCharts = true, string category = "XROSS", string videoBpm = "175")
    {
        _songs.Add(new NoticeSong(name) { Artist = "Example", Bpm = bpm, Category = category, Charts = isInTheNoticeWithCharts ? Charts(charts) : [] });
        foreach (var video in (videos ?? charts.Replace(' ', '|')).Split('|', StringSplitOptions.RemoveEmptyEntries)) GivenAVideo($"{name} ({korean}) {string.Join(", ", (object[])Charts(video))}", videoBpm);
        GivenBoards(name, korean, Charts(boards ?? charts).Where(chart => chart.Level >= 20 || chart.Type == ChartType.CoOp).DefaultIfEmpty(new UpdateChart(ChartType.CoOp, 2)).ToArray());
    }

    private void GivenBoards(string name, string korean, IEnumerable<UpdateChart> charts)
    {
        foreach (var chart in charts)
        {
            var board = new OfficialBoard($"{_boards.Count}", name, new Uri($"https://piugame.com/data/song_img2/{SongKey.Of(name)}.png"), chart);
            _boards.Add(board);
            _korean[board.Id] = korean;
        }
    }

    private ChannelVideo GivenAVideo(string title, string bpm = "175", string artist = "Example (예시)", string? stepArtist = "SUNNY", int seconds = 130)
    {
        var video = new ChannelVideo($"video{_videos.Count}", $"[PUMP IT UP - PHOENIX 2] {title}", $"Title : {title}\nArtist : {artist}\nBPM : {bpm}{(stepArtist == null ? "" : $"\nStep Artist : {stepArtist}")}", TimeSpan.FromSeconds(seconds));
        _videos.Add(video);
        return video;
    }

    private CatalogSong GivenInTheCatalog(string name, string artist = "Someone", params (MixEnum Mix, string Charts)[] on)
    {
        var song = new CatalogSong(Guid.NewGuid(), name, artist, on.SelectMany(place => Charts(place.Charts).Select(chart => new CatalogChart(Guid.NewGuid(), place.Mix, chart, false))).ToArray());
        _catalog.Add(song);
        return song;
    }

    private PatchPlanRecord Plan()
    {
        var catalog = new SongCatalog(_catalog, _koreanInTheCatalog);
        var notice = new UpdateNotice(new DateOnly(2026, 12, 23), _songs, _promised, _unread);
        return new PatchPlanner(notice, new UpdateVideos(_videos, _songs, catalog.NamesOn(MixEnum.Phoenix2)), new UpdateBoards(_boards, _songs, _korean), catalog).Plan("1.05.0");
    }

    private PatchSongRecord TheSong() => Plan().Songs.First();

    private T TheOneThing<T>() where T : PatchDisagreement => Assert.IsType<T>(Assert.Single(TheSong().Disagreements));

    [Fact]
    [Trait("Verifies", "PATCH-003")]
    [Trait("Verifies", "PATCH-007")]
    public void ASongWhoseSourcesAgreeIsReadyWithEverythingFromItsSource()
    {
        GivenASong("Skyfall", "S4 S7 D20 C2", videos: "S4 S7|D20|C2");
        GivenAVideo("BGA : Skyfall (스카이폴) - Example", seconds: 128, stepArtist: null);

        var (plan, song) = (Plan(), TheSong());

        Assert.Equal(("1.05.0", new DateOnly(2026, 12, 23), 0), (plan.Version, plan.Day, plan.Disagreements));
        Assert.True(song.IsReady);
        Assert.Equal((PatchStanding.New, "Skyfall", "스카이폴", "Example (예시)", Channel.Xross, SongType.Arcade), (song.Standing, song.Name, song.KoreanName, song.Artist, song.Channel!.Value, song.Type!.Value));
        Assert.Equal((Bpm.From(175), TimeSpan.FromSeconds(128), "https://piugame.com/data/song_img2/skyfall.png"), (song.Bpm!.Value, song.Length!.Value, song.Jacket!.ToString()));
        Assert.Equal([("S4", "video0"), ("S7", "video0"), ("D20", "video1"), ("CO-OP x2", "video2")], song.Charts.Select(chart => (chart.Chart.ToString(), chart.VideoId!)));
        Assert.All(song.Charts, chart => Assert.Equal("SUNNY", chart.StepArtist));
    }

    [Fact]
    [Trait("Verifies", "PATCH-003")]
    [Trait("Verifies", "PATCH-007")]
    public void ASongNamedWithoutItsChartsHasEveryChartItsVideosShowAndTheirSpeedAndWaits()
    {
        GivenASong("The Last Stand", "S5 S12 D20", bpm: null, videos: "D20|S5 S12", isInTheNoticeWithCharts: false, category: "R!SE Vol.1", videoBpm: "172");

        var song = TheSong();

        Assert.False(song.IsReady);
        Assert.IsType<ChartsFromVideosAlone>(Assert.Single(song.Disagreements));
        Assert.Equal("S5 S12 D20", string.Join(" ", song.Charts.Select(chart => chart.Chart)));
        Assert.Equal((Bpm.From(172), Channel.RiseVol1, TimeSpan.FromSeconds(130)), (song.Bpm!.Value, song.Channel!.Value, song.Length!.Value));
    }

    [Theory]
    [Trait("Verifies", "PATCH-003")]
    [InlineData("Skyfall - SHORT CUT -", SongType.ShortCut)]
    [InlineData("Skyfall - FULL SONG -", SongType.FullSong)]
    [InlineData("Skyfall REMIX", SongType.Remix)]
    [InlineData("Pastry mix", SongType.Arcade)]
    public void TheTypeOfASongIsInItsNameOnTheBoards(string name, SongType type)
    {
        GivenASong(name);

        Assert.Equal(type, TheSong().Type);
    }

    [Theory]
    [Trait("Verifies", "PATCH-003")]
    [InlineData("K-POP", Channel.KPop)]
    [InlineData("WORLD MUSIC", Channel.WorldMusic)]
    [InlineData("J-MUSIC", Channel.JMusic)]
    [InlineData("ORIGINAL", Channel.Original)]
    [InlineData("EDM", null)]
    public void ACategoryThatNamesNoChannelIsLeftOpen(string category, Channel? channel)
    {
        GivenASong("Skyfall", category: category);

        Assert.Equal((channel, category, true), (TheSong().Channel, TheSong().Category, TheSong().IsReady));
    }

    [Fact]
    [Trait("Verifies", "PATCH-003")]
    public void TheNameIsSpelledAsOnTheBoards()
    {
        GivenASong("Reincarnate in “A”", korean: "리인카네이트 인 “A”");
        _songs[0] = _songs[0] with { Name = "REINCARNATE IN \"A\"" };

        Assert.Equal(("Reincarnate in “A”", "리인카네이트 인 “A”", true), (TheSong().Name, TheSong().KoreanName, TheSong().IsReady));
    }

    [Fact]
    [Trait("Verifies", "PATCH-004")]
    [Trait("Verifies", "PATCH-007")]
    public void AChartWithoutAVideoOrWithTwoIsSaidAndTakesNeither()
    {
        GivenASong("Skyfall", "S17 D20 C2", videos: "S17|D20|D20");

        var song = TheSong();

        Assert.Equal([("D20", 2), ("CO-OP x2", 0)], song.Disagreements.Cast<NotOneVideo>().Select(each => (each.Chart.ToString(), each.Videos.Count)));
        Assert.Equal(["video0", null, null], song.Charts.Select(chart => chart.VideoId));
        Assert.False(song.IsReady);
    }

    [Fact]
    [Trait("Verifies", "PATCH-004")]
    public void AVideoGoesToTheSongItNamesInFullNotToOneWhoseNameIsInIt()
    {
        GivenInTheCatalog("Skyfall - FULL SONG -", on: (MixEnum.Phoenix2, "D21"));
        GivenASong("Skyfall", "S17 D20");
        GivenASong("Skyfall - SHORT CUT -", "S18 D20", korean: "스카이폴 - SHORT CUT -");
        GivenAVideo("Skyfall - FULL SONG - (스카이폴) D21");

        var plan = Plan();

        Assert.Equal(0, plan.Disagreements);
        Assert.Equal(["video0 video1", "video2 video3"], plan.Songs.Select(song => string.Join(" ", song.Charts.Select(chart => chart.VideoId))));
    }

    [Fact]
    [Trait("Verifies", "PATCH-004")]
    [Trait("Verifies", "PATCH-007")]
    public void AVideoThatFitsNothingIsSaid()
    {
        GivenInTheCatalog("The Stranger", on: (MixEnum.Phoenix2, "S17"));
        GivenASong("Skyfall", "S17 D20", videos: "S17|D20|S19");
        GivenAVideo("The Stranger (더 스트레인저) S17");
        GivenAVideo("Beethoven Virus (베토벤 바이러스) D20");
        GivenAVideo("Beethoven Virus (베토벤 바이러스) S16, S18");

        var plan = Plan();

        Assert.Equal("S19", Assert.IsType<VideoOfNoChart>(Assert.Single(plan.Songs[0].Disagreements)).Chart!.ToString());
        var ofNoSong = Assert.IsType<VideosOfNoSong>(Assert.Single(plan.Loose));
        Assert.Equal(("Beethoven Virus (베토벤 바이러스)", 2, "S16 S18 D20"), (ofNoSong.Song, ofNoSong.Videos.Count, string.Join(" ", ofNoSong.Charts)));
        Assert.Equal(2, plan.Disagreements);
    }

    [Fact]
    [Trait("Verifies", "PATCH-007")]
    public void TwoSpeedsAreSaidWithWhoSaysWhich()
    {
        GivenASong("BUBBLE GUM", "S1 S3 D22", bpm: "129", videos: "S1 S3|D22", videoBpm: "119");

        var speeds = TheOneThing<TwoSpeeds>();

        Assert.Equal("129", speeds.Notice);
        Assert.Equal([("119", 2)], speeds.InVideos);
    }

    [Fact]
    [Trait("Verifies", "PATCH-007")]
    public void VideosThatDisagreeAmongThemselvesOnTheSpeedAreSaidToo()
    {
        GivenASong("Skyfall", "S17 D20", bpm: null, videos: "S17");
        GivenAVideo("Skyfall (스카이폴) D20", "157");

        var speeds = TheOneThing<TwoSpeeds>();

        Assert.Null(speeds.Notice);
        Assert.Equal([("175", 1), ("157", 1)], speeds.InVideos);
    }

    [Fact]
    [Trait("Verifies", "PATCH-007")]
    public void ChartsOfLevel20AndOverAreTheOnesOnTheBoards()
    {
        GivenASong("Skyfall", "S17 D20 C2", boards: "D21 S20 C2");

        var charts = TheOneThing<OtherChartsOnTheBoards>();

        Assert.Equal(("S20 D21", "D20"), (string.Join(" ", charts.OnlyOnTheBoards), string.Join(" ", charts.OnlyInTheUpdate)));
    }

    [Fact]
    [Trait("Verifies", "PATCH-003")]
    [Trait("Verifies", "PATCH-007")]
    public void ASongThatIsNotOnTheBoardsKeepsTheNoticesNameAndNothingIsGuessed()
    {
        GivenASong("Skyfall", "S17 C2");
        _boards.Clear();

        var song = TheSong();

        Assert.Empty(TheOneThing<NotOneBoardSong>().OnTheBoards);
        Assert.Equal(("Skyfall", null, null, null), (song.Name, song.KoreanName, song.Jacket, song.Type));
    }

    [Fact]
    [Trait("Verifies", "PATCH-007")]
    public void TwoSongsOfOneNameOnTheBoardsAreNeverChosenFrom()
    {
        GivenASong("Skyfall", "S17 D20");
        GivenBoards("SKY FALL", "다른 노래", Charts("D20"));

        Assert.Equal(["Skyfall", "SKY FALL"], TheOneThing<NotOneBoardSong>().OnTheBoards);
        Assert.Null(TheSong().KoreanName);
    }

    [Fact]
    [Trait("Verifies", "PATCH-007")]
    public void WhatNoSourceSaysIsSaidAsMissing()
    {
        _songs.Add(new NoticeSong("Skyfall") { Category = "XROSS", Charts = Charts("S17 D20") });
        GivenBoards("Skyfall", "", Charts("D20"));
        GivenAVideo("Skyfall (스카이폴) S17, D20", "", "", null);

        Assert.Equal([PatchDetail.KoreanName, PatchDetail.Artist, PatchDetail.Bpm, PatchDetail.StepArtist], TheSong().Disagreements.Cast<NothingSays>().Select(each => each.What));
        Assert.Equal("S17 D20", string.Join(" ", TheSong().Disagreements.Cast<NothingSays>().Last().Charts));
    }

    [Theory]
    [Trait("Verifies", "PATCH-007")]
    [InlineData("S17 D20", "", "")]
    [InlineData("S17 D20", "S2O", "NoticeUnread")]
    [InlineData("", "S2O", "NoticeUnread")]
    [InlineData("", "", "ChartsFromVideosAlone")]
    public void OnlyASongTheNoticeListsNothingForWaitsBecauseOfThat(string listed, string unread, string waitsFor)
    {
        GivenASong("Skyfall");
        _songs[0] = _songs[0] with { Charts = Charts(listed), Unread = unread.Split(' ', StringSplitOptions.RemoveEmptyEntries) };

        Assert.Equal(waitsFor, string.Join(" ", TheSong().Disagreements.Select(about => about.GetType().Name)));
        Assert.Equal("S17 D20", string.Join(" ", TheSong().Charts.Select(chart => chart.Chart)));
    }

    [Fact]
    [Trait("Verifies", "PATCH-007")]
    public void ASongWithoutAListAndWithoutAVideoHasNothingButItsName()
    {
        _songs.Add(new NoticeSong("Skyfall") { Category = "R!SE Vol.1" });
        GivenBoards("Skyfall", "스카이폴", Charts("C2"));

        Assert.Equal([PatchDetail.Artist, PatchDetail.Bpm, PatchDetail.Length, PatchDetail.Charts], TheSong().Disagreements.Cast<NothingSays>().Select(each => each.What));
    }

    [Fact]
    [Trait("Verifies", "PATCH-007")]
    [Trait("Verifies", "PATCH-010")]
    public void WithoutAListAndAVideoTheBoardsSayWhichChartsItHasAndNothingIsAskedTwice()
    {
        _songs.Add(new NoticeSong("Skyfall") { Category = "R!SE Vol.1" });
        GivenBoards("Skyfall", "스카이폴", Charts("S21 D22 C2"));

        Assert.Equal("S21 D22", string.Join(" ", TheSong().Disagreements.Cast<NothingSays>().Single(each => each.What == PatchDetail.Charts).Charts));
        Assert.Equal(["artist", "bpm", "length", "charts"], PatchQuestions.Of(TheSong()).Select(question => question.Key));
    }

    [Fact]
    [Trait("Verifies", "PATCH-007")]
    public void ABoardThatWasReadTwiceIsNoDisagreement()
    {
        GivenASong("Skyfall", "S17 D20", boards: "D20 D20");

        Assert.Empty(TheSong().Disagreements);
    }

    [Theory]
    [Trait("Verifies", "PATCH-007")]
    [InlineData("스카이폴")]
    [InlineData("스카이-폴!")]
    public void AKoreanNameAnotherSongHasIsSaid(string inTheCatalog)
    {
        _koreanInTheCatalog.Add(("Sky Is Falling", inTheCatalog));
        GivenASong("Skyfall");

        var taken = TheOneThing<KoreanNameTaken>();

        Assert.Equal("스카이폴", taken.KoreanName);
        Assert.Equal(["Sky Is Falling"], taken.By);
        Assert.Equal(PatchStanding.Doubtful, TheSong().Standing);
    }

    [Fact]
    [Trait("Verifies", "PATCH-007")]
    public void TwoSongsOfTheUpdateWithOneKoreanNameAreBothSaid()
    {
        GivenASong("Skyfall");
        GivenASong("Starfall");

        Assert.Equal(["Starfall", "Skyfall"], Plan().Songs.Select(song => Assert.IsType<KoreanNameTaken>(Assert.Single(song.Disagreements)).By.Single()));
    }

    [Theory]
    [Trait("Verifies", "PATCH-006")]
    [InlineData("Skyfall - SHORT CUT -")]
    [InlineData("Sky")]
    [InlineData("Skyfell")]
    public void ANameLikeItByTheSameArtistIsSaid(string inTheCatalog)
    {
        GivenInTheCatalog(inTheCatalog, "example (예시)", (MixEnum.Phoenix, "S17"));
        GivenASong("Skyfall");

        Assert.Equal([inTheCatalog], TheOneThing<SomethingLikeIt>().Names);
    }

    [Fact]
    [Trait("Verifies", "PATCH-006")]
    public void ANameLikeItBySomebodyElseIsAnotherSong()
    {
        GivenInTheCatalog("Skyfell", "Somebody Else", (MixEnum.Phoenix2, "S17"));
        GivenInTheCatalog("Something Different", "Example (예시)", (MixEnum.Phoenix2, "S17"));
        GivenASong("Skyfall");

        Assert.True(TheSong().IsReady);
    }

    [Fact]
    [Trait("Verifies", "PATCH-006")]
    public void ASongFromRiseJoinsItsSinglesAndItsOtherChartsAreNew()
    {
        var rise = GivenInTheCatalog("BAMBOO", "Example", (MixEnum.Rise, "S7 S13 S17"));
        GivenASong("Bamboo", "S7 S13 S17 D18", korean: "뱀부");

        var song = TheSong();

        Assert.True(song.IsReady);
        Assert.Equal((PatchStanding.Joins, rise.Id), (song.Standing, song.SongId!.Value));
        Assert.Equal([rise.Charts[0].Id, rise.Charts[1].Id, rise.Charts[2].Id, null], song.Charts.Select(chart => chart.Joins));
    }

    [Theory]
    [Trait("Verifies", "PATCH-006")]
    [InlineData("example", true)]
    [InlineData("EXAMPLE (다른 이름)", true)]
    [InlineData(null, true)]
    [InlineData("Somebody Else", false)]
    public void ASongOfRiseJoinsOnlyWhenItIsNotByAnotherArtist(string? onRise, bool joins)
    {
        var rise = GivenInTheCatalog("ALONE", "Example", (MixEnum.Rise, "S17"));
        _catalog[0] = rise with { Artist = onRise };
        GivenASong("Alone", "S17 D20", korean: "얼론");

        var song = TheSong();

        Assert.Equal((joins, joins ? PatchStanding.Joins : PatchStanding.Doubtful), (song.IsReady, song.Standing));
        if (!joins) Assert.Equal(new SameNameByAnother("ALONE", "Somebody Else"), TheOneThing<SameNameByAnother>());
    }

    [Theory]
    [Trait("Verifies", "PATCH-006")]
    [Trait("Verifies", "PATCH-007")]
    [InlineData("S7 S13 S17", false, "")]
    [InlineData("S7 S17", false, "13")]
    [InlineData("S13", false, "7 17")]
    [InlineData("S7 S17", true, "13")]
    public void ASingleOfRiseWithoutAnArcadeChartIsSaid(string charts, bool isInTheNoticeWithCharts, string left)
    {
        GivenInTheCatalog("Bamboo", "Example", (MixEnum.Rise, "S7 S13 S17"));
        GivenASong("Bamboo", charts, korean: "뱀부", isInTheNoticeWithCharts: isInTheNoticeWithCharts);

        Assert.Equal(left, string.Join(" ", TheSong().Disagreements.OfType<RiseSinglesLeft>().SelectMany(each => each.Levels)));
    }

    [Fact]
    [Trait("Verifies", "PATCH-006")]
    [Trait("Verifies", "PATCH-007")]
    public void APairThatIsLeftOpenIsSaid()
    {
        GivenInTheCatalog("Bamboo", "Example", (MixEnum.Rise, "S7 S19"));
        GivenASong("Bamboo", "S7 S17", korean: "뱀부");

        var open = TheOneThing<PairLeftOpen>();

        Assert.Equal("S17", open.Chart.ToString());
        Assert.Equal([19], open.RiseLevels);
    }

    [Fact]
    [Trait("Verifies", "PATCH-006")]
    public void AGhostChartDoesNotMakeASongOneOfPhoenix2()
    {
        var song = GivenInTheCatalog("Bamboo", "Example", (MixEnum.Rise, "S17"));
        _catalog[0] = song with { Charts = [.. song.Charts, new CatalogChart(Guid.NewGuid(), MixEnum.Phoenix2, new UpdateChart(ChartType.HalfDouble, 18), true)] };
        GivenASong("Bamboo", "S17 D20", korean: "뱀부");

        Assert.Equal(PatchStanding.Joins, TheSong().Standing);
    }

    [Fact]
    [Trait("Verifies", "PATCH-006")]
    public void ASongWithAllOfItsChartsOnPhoenix2IsInAlreadyAndLeftOut()
    {
        GivenInTheCatalog("Skyfall", on: [(MixEnum.Phoenix2, "S17 D20 D24"), (MixEnum.Phoenix, "S17")]);
        GivenASong("Skyfall", bpm: "1");

        Assert.Equal(PatchStanding.IsIn, TheSong().Standing);
        Assert.Empty(Plan().ToBringIn);
        Assert.Equal(0, Plan().Disagreements);
    }

    [Fact]
    [Trait("Verifies", "PATCH-006")]
    public void ASongOnPhoenix2WithOtherChartsIsSaid()
    {
        GivenInTheCatalog("Skyfall", on: (MixEnum.Phoenix2, "S17 D21"));
        GivenASong("Skyfall", "S17 D20");

        var others = TheOneThing<OtherChartsOnPhoenix2>();

        Assert.Equal(("D21", "D20"), (string.Join(" ", others.OnlyInTheCatalog), string.Join(" ", others.OnlyInTheUpdate)));
    }

    [Theory]
    [Trait("Verifies", "PATCH-006")]
    [InlineData(false)]
    [InlineData(true)]
    public void ASongThatIsOnAnOlderMixIsSaidAlsoWhenRiseHasIt(bool isOnRise)
    {
        GivenInTheCatalog("Skyfall", on: isOnRise ? [(MixEnum.Phoenix, "S17"), (MixEnum.Rise, "S17")] : [(MixEnum.Phoenix, "S17")]);
        GivenASong("Skyfall");

        Assert.Equal([MixEnum.Phoenix], TheOneThing<OnOtherMixes>().Mixes);
    }

    [Fact]
    [Trait("Verifies", "PATCH-006")]
    public void TwoSongsOfThatNameInTheCatalogAreNeverChosenFrom()
    {
        GivenInTheCatalog("Skyfall", on: (MixEnum.Rise, "S17"));
        GivenInTheCatalog("SKYFALL", on: (MixEnum.Phoenix, "S17"));
        GivenASong("Skyfall");

        Assert.Equal(["Skyfall", "SKYFALL"], TheOneThing<SeveralInTheCatalog>().Names);
    }

    [Fact]
    [Trait("Verifies", "PATCH-007")]
    public void WhatTheNoticeSaysAndNobodyCouldReadIsSaid()
    {
        GivenASong("Skyfall");
        _songs[0] = _songs[0] with { Unread = ["S2O"] };
        (_promised, _unread) = (2, ["1) Title : Second Example"]);

        var plan = Plan();

        Assert.Equal("S2O", Assert.IsType<NoticeUnread>(Assert.Single(plan.Songs[0].Disagreements)).Words);
        Assert.Equal([new SongsMissing(2, 1), new NoticeUnread("1) Title : Second Example")], plan.Loose);
    }
}
