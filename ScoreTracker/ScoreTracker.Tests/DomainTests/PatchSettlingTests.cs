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

public sealed class PatchSettlingTests
{
    private static readonly PatchVideoRecord One = new("one", "Skyfall S17") { StepArtist = "SUNNY" };

    private static readonly PatchVideoRecord Two = new("two", "Skyfall S17 (again)") { StepArtist = "NIMGO", Channel = "NEVSISTER" };

    private readonly List<CatalogSong> _catalog = [];
    private readonly List<(string, string)> _korean = [];

    private static UpdateChart Chart(string written) => written[0] switch
    {
        'H' => new UpdateChart(ChartType.HalfDouble, int.Parse(written[2..])), 'C' => new UpdateChart(ChartType.CoOp, int.Parse(written[1..])), 'S' => new UpdateChart(ChartType.Single, int.Parse(written[1..])), _ => new UpdateChart(ChartType.Double, int.Parse(written[1..]))
    };

    private static UpdateChart[] Charts(string charts) => charts.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(Chart).ToArray();

    private static PatchSongRecord Song(string charts, params PatchDisagreement[] said)
    {
        var without = said.OfType<NotOneVideo>().Select(about => about.Chart).ToArray();
        return new PatchSongRecord("Skyfall", PatchStanding.New, Charts(charts).Select(chart => without.Contains(chart) ? new PatchChartRecord(chart, null, null, null) : new PatchChartRecord(chart, $"v{chart}", "SUNNY", null)).ToArray(), said)
        {
            KoreanName = "스카이폴", Artist = "Example (예시)", ArtistInTheNotice = "Example", Channel = Channel.Xross, Bpm = Bpm.From(175), Type = SongType.Arcade, Length = TimeSpan.FromSeconds(130), Jacket = new Uri("https://piugame.com/skyfall.png")
        };
    }

    private static PatchSongRecord HalfDoubles(string name, params int[] levels) => new(name, PatchStanding.OfRiseMix, [], []) { HalfDoubles = levels };

    private CatalogSong GivenInTheCatalog(string name, string? artist, params (MixEnum Mix, string Charts)[] on)
    {
        var song = new CatalogSong(Guid.NewGuid(), name, artist, on.SelectMany(place => Charts(place.Charts).Select(chart => new CatalogChart(Guid.NewGuid(), place.Mix, chart, false))).ToArray());
        _catalog.Add(song);
        return song;
    }

    private PatchSongRecord Placed(PatchSongRecord song, params PatchSongRecord[] others) => new PlaceInTheCatalog(new SongCatalog(_catalog, _korean), "1.05.0", [song, .. others]).Of(song);

    private static PatchSongRecord Answered(PatchSongRecord song, string answer, PatchVideoRecord? video = null)
    {
        var question = Assert.Single(PatchQuestions.Of(song));
        var (settled, wrong) = song.Answered(new Dictionary<string, string> { [question.Key] = answer }, video == null ? new Dictionary<string, PatchVideoRecord>() : new Dictionary<string, PatchVideoRecord> { [question.Key] = video });
        Assert.Empty(wrong);
        return settled;
    }

    private static bool IsWrong(PatchSongRecord song, string? answer)
    {
        var question = Assert.Single(PatchQuestions.Of(song));
        var (settled, wrong) = song.Answered(answer == null ? new Dictionary<string, string>() : new Dictionary<string, string> { [question.Key] = answer }, new Dictionary<string, PatchVideoRecord>());
        return wrong.Count == 1 && settled.Disagreements.Count == 1;
    }

    private static string Said(PatchSongRecord song) => string.Join(", ", song.Charts.Select(chart => $"{chart.Chart} {chart.VideoId ?? "-"} {chart.StepArtist ?? "-"}{(chart.VideoChannel == null ? "" : $" {chart.VideoChannel}")}"));

    private static readonly PatchDisagreement[] EveryKind =
    [
        new NotOneVideo(Chart("S17"), [One, Two]), new VideoOfNoChart(One, Chart("S19")), new ChartsFromVideosAlone(), new VideosOfNoSong("Beethoven", [One], [Chart("S17")]), new OtherChartsOnTheBoards([Chart("D21")], [Chart("D20")]), new NotOneBoardSong(["SKY FALL"]), new TwoSpeeds("129", [("119", 8), ("100 ~ 440", 1)]),
        new NothingSays(PatchDetail.Length, []), new KoreanNameTaken("스카이폴", ["Starfall"]), new SomethingLikeIt(["Skyfall 2"]), new SeveralInTheCatalog(["Skyfall", "SKYFALL"]), new OtherChartsOnPhoenix2([Chart("D21")], [Chart("D20")]), new OnOtherMixes([MixEnum.Phoenix]),
        new SameNameByAnother("SKYFALL", "Somebody"), new RiseSinglesLeft([7, 17]), new PairLeftOpen(Chart("S17"), [19]), new NoticeUnread("S2O"), new SongsMissing(11, 10), new NotOnRise(Chart("HD18"), [Chart("HD17")]), new ChangedSince([new PatchChange(PatchFact.Video, Chart("S17"), "one", null)]), new NotWritten("No room for it.")
    ];

    [Fact]
    [Trait("Verifies", "PATCH-008")]
    public void WhatIsKeptOfASongComesBackAsItWas()
    {
        Assert.Equal(typeof(PatchDisagreement).Assembly.GetTypes().Where(type => type.BaseType == typeof(PatchDisagreement)).Select(type => type.Name).Order(), EveryKind.Select(each => each.GetType().Name).Order());
        var song = Song("S17 D20", EveryKind) with { Bpm = Bpm.From(82.86m, 145), SongId = Guid.NewGuid(), HalfDoubles = [18], KeepsPiuGamesJacket = true, Settled = EveryKind.Select(about => new PatchSettlement(new PatchQuestion("key", about, ["a", ""], true), "a", "because") { Video = Two }).ToArray() };

        var read = PatchJson.Read<PatchSongRecord>(PatchJson.Write(song));

        Assert.Equal(EveryKind.Select(each => each.GetType()), read.Disagreements.Select(each => each.GetType()));
        Assert.Equal((Bpm.From(82.86m, 145), "119", song.Jacket, song.SongId), (read.Bpm!.Value, read.Disagreements.OfType<TwoSpeeds>().Single().InVideos[0].Bpm, read.Jacket, read.SongId));
        Assert.Equal(PatchJson.Write(song), PatchJson.Write(read));
        Assert.False(PatchJson.AreTheSame<PatchDisagreement>(new TwoSpeeds("129", [("119", 8)]), new TwoSpeeds("129", [("119", 7)])));
    }

    [Fact]
    [Trait("Verifies", "PATCH-010")]
    public void WhatOneSongCanWaitForHasAFieldOrAChoice()
    {
        Type[] nobodyAnswers = [typeof(ChartsFromVideosAlone), typeof(VideosOfNoSong), typeof(SongsMissing), typeof(OtherChartsOnPhoenix2), typeof(ChangedSince), typeof(NotWritten)];

        Assert.Equal(nobodyAnswers.Select(type => type.Name).Order(), EveryKind.Where(about => PatchQuestions.Of(Song("S17", about)).Count == 0).Select(about => about.GetType().Name).Order());
        Assert.All(Enum.GetValues<PatchDetail>(), what => Assert.Single(PatchQuestions.Of(Song("S17", new NothingSays(what, [Chart("S17")])))));
    }

    [Fact]
    [Trait("Verifies", "PATCH-010")]
    public void AChartWithoutAVideoTakesTheOneThatWasTypedOrGoesInWithoutOne()
    {
        var song = Song("S17 C2", new NotOneVideo(Chart("C2"), []));

        Assert.Equal(("S17 vS17 SUNNY, CO-OP x2 - -", 0), (Said(Answered(song, "")), Answered(song, "").Disagreements.Count));
        Assert.Equal("S17 vS17 SUNNY, CO-OP x2 two NIMGO NEVSISTER", Said(Answered(song, "two", Two)));
        Assert.True(IsWrong(song, "nobodys"));
    }

    [Fact]
    [Trait("Verifies", "PATCH-010")]
    public void OfTwoVideosOneIsPickedOrNone()
    {
        var song = Song("S17", new NotOneVideo(Chart("S17"), [One, Two]));

        Assert.Equal("S17 one SUNNY", Said(Answered(song, "one")));
        Assert.Equal("S17 - -", Said(Answered(song, "")));
        Assert.True(IsWrong(song, "three"));
    }

    [Fact]
    [Trait("Verifies", "PATCH-010")]
    public void AVideoOfNoChartIsLeftOutOrBringsItsChartOrGoesToTheOneItShows()
    {
        Assert.Equal("S17 vS17 SUNNY", Said(Answered(Song("S17", new VideoOfNoChart(One, Chart("S19"))), "")));
        Assert.Equal("S17 vS17 SUNNY, S19 one SUNNY", Said(Answered(Song("S17", new VideoOfNoChart(One, Chart("S19"))), PatchQuestions.ItHasIt)));
        var (settled, wrong) = Song("S17 D20", new NotOneVideo(Chart("D20"), []), new VideoOfNoChart(Two, null)).Answered(new Dictionary<string, string> { ["chart of two"] = "D20" }, new Dictionary<string, PatchVideoRecord>());
        Assert.Equal(("S17 vS17 SUNNY, D20 two NIMGO NEVSISTER", 0, 0), (Said(settled), settled.Disagreements.Count, wrong.Count));
    }

    [Fact]
    [Trait("Verifies", "PATCH-010")]
    public void TheChartsAreTheNoticesOrTheBoards()
    {
        var song = Song("S17 S20 D20 D23", new OtherChartsOnTheBoards(Charts("S21 D24 D26"), Charts("S20 D23")));

        Assert.Equal("S17 vS17 SUNNY, S20 vS20 SUNNY, D20 vD20 SUNNY, D23 vD23 SUNNY", Said(Answered(song, PatchQuestions.AsTheNoticeSays)));
        var boards = Answered(song, PatchQuestions.AsTheBoardsSay);
        Assert.Equal("S17 vS17 SUNNY, S21 vS20 SUNNY, D20 vD20 SUNNY, D24 - -, D26 - -", Said(boards));
        Assert.Equal(["D24", "D26"], boards.Disagreements.Cast<NotOneVideo>().Select(about => about.Chart.ToString()));
        Assert.True(IsWrong(song, null));
    }

    [Theory]
    [Trait("Verifies", "PATCH-010")]
    [InlineData(PatchDetail.KoreanName, "스카이폴 2", "abc", null)]
    [InlineData(PatchDetail.Artist, "Somebody", "Somebody", null)]
    [InlineData(PatchDetail.Jacket, "https://piugame.com/a.png", "https://piugame.com/a.png", "http://piugame.com/a.png")]
    [InlineData(PatchDetail.Bpm, "90 to 180", "90 ~ 180", "fast")]
    [InlineData(PatchDetail.Length, "2:05", "00:02:05", "205")]
    [InlineData(PatchDetail.Charts, "s4, D12,CO-OP x2", "S17 S4 D12 CO-OP x2", "S4, D30")]
    public void WhatNothingSaysIsTyped(PatchDetail what, string typed, string becomes, string? wrong)
    {
        var song = Song("S17", new NothingSays(what, []));

        var settled = Answered(song, typed);

        Assert.Equal(what == PatchDetail.KoreanName ? typed : becomes, what switch
        {
            PatchDetail.KoreanName => settled.KoreanName, PatchDetail.Artist => settled.Artist, PatchDetail.Jacket => settled.Jacket!.ToString(), PatchDetail.Bpm => settled.Bpm.ToString(), PatchDetail.Length => settled.Length.ToString(),
            _ => string.Join(" ", settled.Charts.Select(chart => chart.Chart.ToString()).OrderBy(chart => chart != "S17"))
        });
        Assert.True(IsWrong(song, " "));
        if (wrong != null) Assert.True(IsWrong(song, wrong));
    }

    [Fact]
    [Trait("Verifies", "PATCH-010")]
    public void ChartsThatWereTypedComeBesideTheOnesOnTheBoards()
    {
        var song = Song("S17", new NothingSays(PatchDetail.Charts, Charts("S21 D22"))) with { Charts = [] };

        var settled = Answered(song, "S4, D22");

        Assert.Equal("S4 - -, S21 - -, D22 - -", Said(settled));
        Assert.Equal(["S4", "S21", "D22"], settled.Disagreements.Cast<NotOneVideo>().Select(about => about.Chart.ToString()));
    }

    [Fact]
    [Trait("Verifies", "PATCH-011")]
    public void AVideoThatNamesNobodyIsAskedAboutTogetherWithTheOthers()
    {
        var nobody = One with { StepArtist = null };
        var song = Song("S17 S19 D20", new NothingSays(PatchDetail.StepArtist, [Chart("S17")]), new NotOneVideo(Chart("S19"), [nobody, Two]));

        var settled = song.With(new PatchSettlement(PatchQuestions.ForAModel(song, []).Single(), "one", "It shows S19."))!;

        Assert.Equal(["S17", "S19"], Assert.IsType<NothingSays>(Assert.Single(settled.Disagreements)).Charts.Select(chart => chart.ToString()));
        Assert.Single(PatchQuestions.Of(settled));
    }

    [Fact]
    [Trait("Verifies", "PATCH-009")]
    public void EverythingThatWasSettledIsSettledAgainOnAnotherPress()
    {
        var song = Song("S17", new NotOneBoardSong([])) with { KoreanName = null, Jacket = null };
        var (settled, _) = song.Answered(new Dictionary<string, string> { ["korean name"] = "스카이폴", ["jacket"] = "https://piugame.com/a.png" }, new Dictionary<string, PatchVideoRecord>());

        var again = song.AsSettledBefore(settled.Settled);

        Assert.Equal(("스카이폴", "https://piugame.com/a.png", 0, 2), (again.KoreanName, again.Jacket!.ToString(), again.Disagreements.Count, again.Settled.Count));
    }

    [Fact]
    [Trait("Verifies", "PATCH-010")]
    public void WhatTheNoticeMeantIsTypedOrLeftOut()
    {
        Assert.Equal("S17 vS17 SUNNY", Said(Answered(Song("S17", new NoticeUnread("S2O")), "")));
        Assert.Equal(("S17 vS17 SUNNY, S20 - -", "S20"), (Said(Answered(Song("S17", new NoticeUnread("S2O")), "S20")), Assert.IsType<NotOneVideo>(Assert.Single(Answered(Song("S17", new NoticeUnread("S2O")), "S20").Disagreements)).Chart.ToString()));
    }

    [Fact]
    [Trait("Verifies", "PATCH-011")]
    public void AModelIsAskedOnlyWhereTheSourcesOfferAnAnswer()
    {
        var song = Song("S17 C2", [.. EveryKind, new NotOneVideo(Chart("C2"), [])]);

        Assert.Equal(["NotOneVideo", "NotOneVideo", "SameNameByAnother", "SomethingLikeIt", "TwoSpeeds"], PatchQuestions.ForAModel(song, [Two]).Select(question => question.About.GetType().Name).Order());
        Assert.Equal(["one", "two"], PatchQuestions.ForAModel(song, [Two]).Single(question => question.About is NotOneVideo { Videos.Count: 0 }).Choices);
        Assert.Empty(PatchQuestions.ForAModel(Song("C2", new NotOneVideo(Chart("C2"), [])), []));
        Assert.DoesNotContain(PatchQuestions.ForAModel(song, [Two]).SelectMany(question => question.Choices!), choice => choice.Length == 0);
    }

    [Fact]
    [Trait("Verifies", "PATCH-006")]
    [Trait("Verifies", "PATCH-010")]
    public void ASongUnderAnotherNameIsThatSongOrANewOne()
    {
        var rise = GivenInTheCatalog("Skyfell", "Example", (MixEnum.Rise, "S17"));
        _korean.Add(("Skyfell", "스카이폴"));
        var song = Placed(Song("S17 D20"));
        Assert.Equal(["Skyfell"], Assert.IsType<SomethingLikeIt>(Assert.Single(song.Disagreements)).Names);

        var same = Placed(Answered(song, "Skyfell"));
        Assert.Equal((PatchStanding.Joins, true, rise.Id, rise.Charts[0].Id), (same.Standing, same.IsReady, same.SongId!.Value, same.Charts[0].Joins!.Value));

        var another = Placed(Answered(song, PatchQuestions.IsNew));
        Assert.Equal(["Skyfell"], Assert.IsType<KoreanNameTaken>(Assert.Single(another.Disagreements)).By);
        _korean.Clear();
        Assert.Equal((PatchStanding.New, true), (Placed(another).Standing, Placed(another).IsReady));
    }

    [Theory]
    [Trait("Verifies", "PATCH-010")]
    [InlineData(1)]
    [InlineData(2)]
    public void ASongOfAnOlderMixCanGoInBesideIt(int songs)
    {
        for (var i = 0; i < songs; i++) GivenInTheCatalog("Skyfall", "Somebody", (MixEnum.Phoenix, "S17"));
        var song = Placed(Song("S17 D20"));
        Assert.Equal(PatchStanding.Doubtful, song.Standing);

        var placed = Placed(Answered(song, PatchQuestions.IsNew));

        Assert.Equal((PatchStanding.New, true, null), (placed.Standing, placed.IsReady, placed.SongId));
        GivenInTheCatalog("Skyfall", "Example", (MixEnum.Phoenix2, "S17 D20"));
        Assert.Equal(PatchStanding.IsIn, Placed(placed).Standing);
    }

    [Fact]
    [Trait("Verifies", "PATCH-010")]
    public void ARiseSongByAnotherArtistJoinsAfterAllOrStaysAlone()
    {
        var rise = GivenInTheCatalog("SKYFALL", "Somebody Else", (MixEnum.Rise, "S17"));
        var song = Placed(Song("S17 D20"));

        Assert.Equal((PatchStanding.Joins, rise.Id, true), (Placed(Answered(song, "SKYFALL")).Standing, Placed(Answered(song, "SKYFALL")).SongId!.Value, Placed(Answered(song, "SKYFALL")).IsReady));
        Assert.Equal((PatchStanding.New, null, true), (Placed(Answered(song, PatchQuestions.IsNew)).Standing, Placed(Answered(song, PatchQuestions.IsNew)).SongId, Placed(Answered(song, PatchQuestions.IsNew)).IsReady));
    }

    [Fact]
    [Trait("Verifies", "PATCH-010")]
    public void AnOpenPairIsClosedByHandAndASingleOfRiseMayStayAlone()
    {
        var rise = GivenInTheCatalog("Skyfall", "Example", (MixEnum.Rise, "S7 S19"));
        var open = Placed(Song("S7 S17"));

        Assert.Equal([rise.Charts[0].Id, rise.Charts[1].Id], Placed(Answered(open, "19")).Charts.Select(chart => chart.Joins!.Value));
        var another = Placed(Answered(open, PatchQuestions.IsNew));
        Assert.Equal((true, rise.Charts[0].Id, null), (another.IsReady, another.Charts[0].Joins!.Value, another.Charts[1].Joins));
        var alone = Placed(Song("S7"));
        Assert.Equal([19], Assert.IsType<RiseSinglesLeft>(Assert.Single(alone.Disagreements)).Levels);
        Assert.True(Placed(Answered(alone, PatchQuestions.OnRiseAlone)).IsReady);
    }

    [Theory]
    [Trait("Verifies", "PATCH-006")]
    [Trait("Verifies", "PATCH-009")]
    [InlineData("1.05.0", "S17", PatchStanding.IsPartlyIn, 0)]
    [InlineData("v1.05.0", "S17", PatchStanding.IsPartlyIn, 0)]
    [InlineData("1.04.0", "S17", PatchStanding.IsIn, 1)]
    [InlineData("1.05.0", "S17 D21", PatchStanding.IsIn, 1)]
    [InlineData("1.05.0", "S17 S20 D20", PatchStanding.IsIn, 0)]
    public void OnlyASongOfThisUpdateGetsTheChartsItLacks(string version, string onPhoenix2, PatchStanding standing, int said)
    {
        var there = GivenInTheCatalog("Skyfall", "Example", (MixEnum.Phoenix2, onPhoenix2));
        _catalog[0] = there with { Charts = [.. there.Charts.Select(chart => chart with { AddedIn = version }), new CatalogChart(Guid.NewGuid(), MixEnum.Rise, Chart("S17"), false), new CatalogChart(Guid.NewGuid(), MixEnum.Rise, Chart("S20"), false)] };

        var song = Placed(Song("S17 S20 D20", new TwoSpeeds("175", [("119", 2)]), new NotOneVideo(Chart("S17"), [])));

        Assert.Equal((standing, said), (song.Standing, song.Disagreements.Count));
        if (standing != PatchStanding.IsPartlyIn) return;
        Assert.Equal((true, there.Id, "S17"), (song.IsReady, song.SongId!.Value, string.Join(" ", song.Charts.Where(chart => chart.IsThere).Select(chart => chart.Chart))));
        Assert.Equal(_catalog[0].Charts[^1].Id, song.Charts.Single(chart => chart.Chart.ToString() == "S20").Joins);
    }

    [Fact]
    [Trait("Verifies", "PATCH-012")]
    public void TheHalfDoublesOfRiseMixAreTheOnesRiseHas()
    {
        var rise = GivenInTheCatalog("CONFLICT", "Siromaru", (MixEnum.Rise, "HD18 HD21 HD24 S17"));
        GivenInTheCatalog("Conflict", "Siromaru", (MixEnum.Phoenix, "S17"));

        var every = Placed(HalfDoubles("Conflict"));
        Assert.Equal((PatchStanding.OfRiseMix, true, "CONFLICT", "HD18 HD21 HD24"), (every.Standing, every.IsReady, every.Name, string.Join(" ", every.Charts.Select(chart => chart.Chart))));
        Assert.Equal(rise.Charts.Take(3).Select(chart => chart.Id), every.Charts.Select(chart => chart.Joins!.Value));
        Assert.Equal("HD18 HD21", string.Join(" ", Placed(HalfDoubles("Conflict", 18, 21)).Charts.Select(chart => chart.Chart)));

        _catalog[0] = rise with { Charts = [.. rise.Charts, .. rise.Charts.Take(2).Select(chart => chart with { Mix = MixEnum.Phoenix2, IsGhost = true })] };
        Assert.Equal(PatchStanding.IsIn, Placed(HalfDoubles("Conflict", 18, 21)).Standing);
        Assert.Equal([true, true, false], Placed(HalfDoubles("Conflict")).Charts.Select(chart => chart.IsThere));
    }

    [Fact]
    [Trait("Verifies", "PATCH-012")]
    public void AHalfDoubleRiseDoesNotHaveWaits()
    {
        GivenInTheCatalog("Conflict", "Siromaru", (MixEnum.Rise, "HD18 HD21 S17"));

        var song = Placed(HalfDoubles("Conflict", 18, 20));
        Assert.Equal(("HD20", "HD21", false), (Assert.IsType<NotOnRise>(Assert.Single(song.Disagreements)).Chart!.ToString(), string.Join(" ", ((NotOnRise)song.Disagreements[0]).Others), song.IsReady));
        Assert.Equal(("HD18 HD21", true), (string.Join(" ", Placed(Answered(song, "HD21")).Charts.Select(chart => chart.Chart)), Placed(Answered(song, "HD21")).IsReady));

        Assert.Equal((PatchStanding.OfRiseMix, "HD18", true), (Placed(Answered(song, "")).Standing, string.Join(" ", Placed(Answered(song, "")).Charts.Select(chart => chart.Chart)), Placed(Answered(song, "")).IsReady));
    }

    [Fact]
    [Trait("Verifies", "PATCH-012")]
    public void HalfDoublesOfASongRiseCallsSomethingElseGoInUnderThatNameOrStayOut()
    {
        var rise = GivenInTheCatalog("L (PIU Edit)", "Ice", (MixEnum.Rise, "HD18 S17"));
        var song = Placed(HalfDoubles("L"));
        Assert.Null(Assert.IsType<NotOnRise>(Assert.Single(song.Disagreements)).Chart);

        var known = Placed(Answered(song, "l (piu edit)"));
        Assert.Equal(("L", true, rise.Charts[0].Id), (known.Name, known.IsReady, known.Charts.Single().Joins!.Value));
        Assert.Equal((PatchStanding.IsIn, 0), (Placed(Answered(song, "")).Standing, Placed(Answered(song, "")).Charts.Count));
        Assert.Equal(song.Disagreements.Single(), Placed(Answered(song, "Somebody")).Disagreements.Single(), (one, other) => PatchJson.AreTheSame(one!, other!));
    }

    [Fact]
    [Trait("Verifies", "PATCH-009")]
    public void WhatChangedSinceItWasShownIsSaidAndWhatWasMissingIsNoChange()
    {
        var shown = Song("S17 D20 C2", new NotOneVideo(Chart("C2"), []));

        Assert.Empty(Song("S17 D20 C2 S4").ComparedWith(shown).Disagreements);
        var now = Song("S17 C2") with { Bpm = Bpm.From(119), SongId = Guid.NewGuid(), Standing = PatchStanding.Joins };
        now = now with { Charts = now.Charts.Select(chart => chart with { VideoId = "another" }).ToArray() };
        Assert.Equal(["Bpm  175 119", "Video S17 vS17 another", "Chart D20 D20 ", "Place  New Joins"], Assert.IsType<ChangedSince>(Assert.Single(now.ComparedWith(shown).Disagreements)).Changes.Select(change => $"{change.What} {change.Chart} {change.Was} {change.Is}"));
    }
}
