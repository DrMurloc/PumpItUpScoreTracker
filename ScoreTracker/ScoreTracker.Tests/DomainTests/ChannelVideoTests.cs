using System;
using System.Linq;
using ScoreTracker.Catalog.Domain.Patches;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class ChannelVideoTests
{
    private const string Phoenix2 = "[PUMP IT UP - PHOENIX 2] ";

    private static ChannelVideo Video(string title, string description = "") => new("id", title, description, TimeSpan.FromSeconds(120));

    [Theory]
    [Trait("Verifies", "PATCH-004")]
    [InlineData("Passacaglia II (파사칼리아 2) S13, S16", "Passacaglia II", "S13 S16")]
    [InlineData("더 라스트 스탠드 (The Last Stand) S18", "The Last Stand", "S18")]
    [InlineData("::POINT_NEMO:: (포인트_니모) D26", "::POINT_NEMO::", "D26")]
    [InlineData("INFiNiTE ENERZY (인피니트 에너지) -Overdoze- S23", "INFiNiTE ENERZY -Overdoze-", "S23")]
    [InlineData("Burning SuperNova (버닝 슈퍼노바) feat. neur6sia D22", "Burning SuperNova feat. neur6sia", "D22")]
    [InlineData("Reincarnate in “A” (리인카네이트 인 “A”) D27", "Reincarnate in \"A\"", "D27")]
    [InlineData("DROP FRONT!ER (드롭 프론티어) SINGLE 22", "DROP FRONT!ER", "S22")]
    [InlineData("Skyfall (스카이폴) CO-OPx2", "Skyfall", "CO-OP x2")]
    [InlineData("Skyfall (스카이폴) CO-OP x2", "Skyfall", "CO-OP x2")]
    [InlineData("Skyfall (스카이폴) COOP (X3)", "Skyfall", "CO-OP x3")]
    [InlineData("Canon D (캐논 디) D 20", "Canon D", "D20")]
    [InlineData("1948 DOUBLE 29", "1948", "D29")]
    [InlineData("B3 HD12", "B3", "HD12")]
    public void ATitleNamesItsSongAndItsCharts(string title, string song, string charts)
    {
        var video = Video(Phoenix2 + title);

        Assert.True(video.IsOfAChart);
        Assert.Equal(charts, string.Join(" ", video.Charts));
        Assert.Contains(SongKey.WithoutKorean(song), SongKey.NamedBy(video.Song));
    }

    [Theory]
    [Trait("Verifies", "PATCH-004")]
    [InlineData("[PUMP IT UP - RISE] Bamboo (뱀부) S17")]
    [InlineData("[PUMP IT UP - RISE] BGA - ELEVATE - Jorts")]
    [InlineData("[PUMP IT UP - PHOENIX 2] The 4th Content Update Teaser (V1.04.0)")]
    [InlineData("[The 5th AM Music Contest] 06. Essbee - WELCOME TO MY WORLD")]
    [InlineData("[PUMP IT UP - PHOENIX 2] BGA : Mephitz (메피츠) - litmus* as Ester")]
    public void NothingElseCountsAsAChartsVideo(string title)
    {
        Assert.False(Video(title).IsOfAChart);
    }

    [Fact]
    [Trait("Verifies", "PATCH-003")]
    public void ABackgroundVideoNamesItsSongInItsOwnWords()
    {
        var video = Video(Phoenix2 + "BGA : I DONT CARE (아이 돈 케어) - Baby DONT Cry", "Title : I DONT CARE (아이 돈 케어)\nArtist : Baby DONT Cry (베이비돈크라이)\nBPM : 165\nVisualizer : Example");

        Assert.True(video.IsBackground);
        Assert.Equal(("I DONT CARE (아이 돈 케어)", "Baby DONT Cry (베이비돈크라이)", "165"), (video.Song, video.Artist, video.BpmAsWritten));
        Assert.False(Video("[PUMP IT UP - RISE] BGA - ELEVATE - Jorts", "* Title : ELEVATE\n* Visualizer : Example").IsBackground);
    }

    [Fact]
    [Trait("Verifies", "PATCH-004")]
    public void TheTitleWinsOverTheVideosOwnWords()
    {
        Assert.Equal([new UpdateChart(ChartType.Single, 2), new UpdateChart(ChartType.Single, 4)], Video(Phoenix2 + "T.B.H (고민중독) S2, S4", "Step Chart : S2, S24").Charts);
    }

    [Theory]
    [Trait("Verifies", "PATCH-003")]
    [InlineData("SUNNY", "SUNNY", "SUNNY")]
    [InlineData("SUNNY / CONRAD", "SUNNY", "CONRAD")]
    [InlineData("SUNNY / CONRAD / refos", null, null)]
    [InlineData(null, null, null)]
    public void TwoStepArtistsAreSharedOutOnlyWhenTheyAreAsManyAsTheCharts(string? written, string? first, string? second)
    {
        var video = Video(Phoenix2 + "Skyfall (스카이폴) S4, S7", written == null ? "" : $"Step Artist : {written}\n\nDiscord : https://example.com");

        Assert.Equal((first, second), (video.StepArtistOf(video.Charts[0]), video.StepArtistOf(video.Charts[1])));
        Assert.Equal(written, Video(Phoenix2 + "Skyfall (스카이폴) S4", $"Step Artist : {written}").StepArtistOf(new UpdateChart(ChartType.Single, 4)));
    }

    [Theory]
    [Trait("Verifies", "PATCH-003")]
    [InlineData("123.45", 123.45, 123.45)]
    [InlineData("82.8571 ~ 145", 82.8571, 145)]
    [InlineData("100~440", 100, 440)]
    public void ASpeedIsReadHoweverItIsWritten(string written, double min, double max)
    {
        var bpm = ChannelVideo.BpmIn(written)!.Value;

        Assert.Equal(((decimal)min, (decimal)max), (bpm.Min, bpm.Max));
    }

    [Fact]
    [Trait("Verifies", "PATCH-003")]
    public void WhatIsNoSpeedIsLeftOpen()
    {
        Assert.All(new[] { null, "", "???", "0" }, written => Assert.Null(ChannelVideo.BpmIn(written)));
    }

    [Theory]
    [Trait("Verifies", "PATCH-004")]
    [InlineData("I DON'T CARE", "I DONT CARE", true)]
    [InlineData("Skyfall - SHORT CUT -", "Skyfall", true)]
    [InlineData("Can I friend you on Bassbook? lol", "L", false)]
    [InlineData("Beethoven Virus", "Bee", false)]
    [InlineData("Anything", "", false)]
    public void ATitleHoldsANameOnlyInWholeWords(string title, string name, bool holds)
    {
        Assert.Equal(holds, SongKey.Holds(title, SongKey.WithoutKorean(name)));
    }
}
