using System;
using System.Linq;
using ScoreTracker.Domain.Records;
using ScoreTracker.OfficialMirror.Domain;
using ScoreTracker.SharedKernel.Enums;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class NoticeReaderTests
{
    private static UpdateNotice Read(string notice) => NoticeReader.Read(notice.ReplaceLineEndings("\n").Split('\n'));

    private static string Charts(NoticeSong song) => string.Join(" ", song.Charts);

    [Theory]
    [Trait("Verifies", "PATCH-001")]
    [InlineData("PIU PHOENIX 2 v1.04.0 update Notice", "1.04.0")]
    [InlineData("PIU PHOENIX 2 v1.02.0 / v1.02.1 update Notice", "1.02.0")]
    [InlineData("PIU PHOENIX v2.12.0 update Notice", null)]
    [InlineData("PIU PHOENIX 2 server maintenance", null)]
    public void OnlyAnUpdateOfPhoenix2HasAVersion(string title, string? version)
    {
        Assert.Equal(version, NoticeReader.VersionIn(title));
    }

    [Fact]
    [Trait("Verifies", "PATCH-003")]
    public void NewSongsComeWithTheirArtistSpeedCategoryAndCharts()
    {
        var notice = Read("""
                          Date Created : 2026-11-24
                          1. New Songs (3 songs)
                          1) Title : First Example
                          Artist : Example & Friends
                          BPM : 123.45
                          Category : K-POP
                          Step charts : S2, S4, D22,CO-OPx2
                          2) Title : ::SECOND_EXAMPLE:: (*Premium Mode Exclusive)
                          BPM : 100~440
                          Step charts : S15, HD7, CO-OP (X3)
                          3) Title : Third Example - (Premium Mode Exclusive)
                          Category : XROSS
                          2. Fixes / Modifications
                          - Example D20 : Part of the chart will be modified.
                          """);

        Assert.Equal((new DateOnly(2026, 11, 24), 3, 0), (notice.Day, notice.SongsPromised, notice.Unread.Count));
        Assert.Equal(["First Example", "::SECOND_EXAMPLE::", "Third Example"], notice.Songs.Select(song => song.Name));
        Assert.Equal(("Example & Friends", "123.45", "K-POP", "S2 S4 D22 CO-OP x2"), (notice.Songs[0].Artist, notice.Songs[0].Bpm, notice.Songs[0].Category, Charts(notice.Songs[0])));
        Assert.Equal((null, "100~440", "S15 HD7 CO-OP x3"), (notice.Songs[1].Artist, notice.Songs[1].Bpm, Charts(notice.Songs[1])));
        Assert.Empty(notice.Songs[2].Charts);
    }

    [Fact]
    [Trait("Verifies", "PATCH-003")]
    public void AChartThatIsListedTwiceIsOneChart()
    {
        Assert.Equal("S7 D20", Charts(Read("1. New Songs (1 songs)\n1) Title : First Example\nStep charts : S7, S7, D20").Songs.Single()));
    }

    [Fact]
    [Trait("Verifies", "PATCH-003")]
    public void SongsUnderSteamLinkAreNamedWithTheChannelTheyGoTo()
    {
        var notice = Read("""
                          1. New Songs (1 songs)
                          1) Title : First Example
                          2. STEAM LINK - 'R!SE Vol.1' Arcade Charts Added (2 Songs) - (Exclusive to STEAM LINK Accounts)
                          New charts will be added to the R!SE Vol.1 channel in ARCADE MIX.
                          - Second Example
                          - Reincarnate in “A”
                          3. STEAM LINK - Rise Charts Added (2 Songs) - (Exclusive to STEAM LINK Accounts)
                          A) R!SE Vol.1 Channel
                          - Fourth Example
                          - First Example
                          """);

        Assert.Equal([("First Example", null), ("Second Example", "R!SE Vol.1"), ("Reincarnate in “A”", "R!SE Vol.1")], notice.Songs.Select(song => (song.Name, song.Category)));
        Assert.Equal(3, notice.SongsPromised);
    }

    [Fact]
    [Trait("Verifies", "PATCH-012")]
    public void TheHalfDoublesOfRiseMixAreKeptApartFromTheSongs()
    {
        var notice = Read("""
                          1. STEAM LINK - Rise Charts Added (4 Songs) - (Exclusive to STEAM LINK Accounts)
                          New charts will be added to the RISE MIX.
                          A) R!SE Vol.1 Channel
                          - First Example
                          B) World Music Channel
                          - Second Example (*Premium Mode Exclusive)
                          1) Title : Third Example
                          Step charts : S7, HD18, HD21
                          2) Title : Fourth Example
                          Step charts : S7, S11
                          2. Fixes / Modifications
                          - Something was fixed.
                          """);

        Assert.Equal([("First Example", ""), ("Second Example", ""), ("Third Example", "HD18 HD21")], notice.RiseMix.Select(song => (song.Name, Charts(song))));
        Assert.Equal((0, 0, 0), (notice.Songs.Count, notice.SongsPromised, notice.Unread.Count));
        Assert.Equal(["2. STEAM LINK - Rise Charts Added (3 Songs)"], Read("2. STEAM LINK - Rise Charts Added (3 Songs)\n- First Example").Unread);
    }

    [Fact]
    [Trait("Verifies", "PATCH-007")]
    public void WhatItCannotReadIsKeptAsItStands()
    {
        var notice = Read("""
                          1. New Songs (1 songs)
                          1) Title : First Example
                          Step charts : S2, S2O, D22
                          2. Something else
                          1) Title : Second Example
                          """);

        Assert.Equal(("S2 D22", "S2O"), (Charts(notice.Songs.Single()), notice.Songs.Single().Unread.Single()));
        Assert.Equal(["1) Title : Second Example"], notice.Unread);
        Assert.Equal(ChartType.Double, notice.Songs[0].Charts[1].Type);
    }
}
