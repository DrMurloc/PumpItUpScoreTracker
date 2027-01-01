using System;
using System.Collections.Generic;
using System.Linq;
using ScoreTracker.Catalog.Domain.Pql;
using ScoreTracker.Catalog.Domain.Search;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class PlainSearchTests
{
    private static readonly Chart[] Charts =
    [
        AChart("Slam", "Novasonic"),
        AChart("Paradoxx", "SLAM & Nato", "NIMGO"),
        AChart("1950", "SLAM", "FEFEMZ"),
        AChart("Good Night", "Dreamcatcher", "nimgo"),
        AChart("Beethoven Virus", "BanYa"),
        AChart("Allegro Più Mosso", "DM Ashura"),
        AChart("S.O.S", "ace"),
        AChart("Solfeggietto", "Unknown", "Unknown"),
        new ChartBuilder().WithSongName("Adios").WithArtist("Eun Ji Won").WithMix(MixEnum.Exceed2).Build(),
        new ChartBuilder().WithSongName("Never Shown").WithArtist("Nobody").AsGhost().Build()
    ];

    private readonly NameIndex<Guid> _index = NameIndex.OfCharts(Catalogs.Of(Charts),
        new Dictionary<Name, Name> { ["Beethoven Virus"] = "베토벤 바이러스", ["Slam"] = "슬램" });

    [Theory]
    [InlineData("slam", "1950, Paradoxx, Slam")]
    [InlineData("SLAM  ", "1950, Paradoxx, Slam")]
    [InlineData("nimgo slam", "Paradoxx")]
    [InlineData("MAX", "1950, Paradoxx")]
    [InlineData("nato", "Paradoxx")]
    [InlineData("goodnight", "Good Night")]
    [InlineData("night good", "Good Night")]
    [InlineData("good ni ght", "Good Night")]
    [InlineData("oven", "Beethoven Virus")]
    [InlineData("ve", "")]
    [InlineData("piu", "Allegro Più Mosso")]
    [InlineData("s.o.s", "S.O.S")]
    [InlineData("sos", "S.O.S")]
    [InlineData("1950", "1950")]
    [InlineData("슬램", "Slam")]
    [InlineData("바이", "Beethoven Virus")]
    [InlineData("뱌", "")]
    [InlineData("adios", "Adios")]
    [InlineData("unknown", "")]
    [InlineData("never shown", "")]
    [Trait("Verifies", "CHLIST-002")]
    public void WhatsTypedIsLookedForInTheNamesOfTheSongTheArtistsAndTheStepArtists(string typed, string songs)
    {
        Assert.Equal(songs, Find(typed, out var meant));
        Assert.Null(meant);
    }

    [Theory]
    [InlineData("beethovn", "beethoven", "Beethoven Virus")]
    [InlineData("beethovne vrius", "beethoven virus", "Beethoven Virus")]
    [InlineData("betovn", null, "")]
    [InlineData("slma", "slam", "1950, Paradoxx, Slam")]
    [InlineData("slm", null, "")]
    [InlineData("xlam", null, "")]
    [InlineData("good nigth", "good night", "Good Night")]
    [InlineData("allegro piu moso", "allegro piu mosso", "Allegro Più Mosso")]
    [InlineData("베토벨", "베토벤", "Beethoven Virus")]
    [Trait("Verifies", "CHLIST-003")]
    public void WhenNothingIsCalledThatTheNearestNameIsTakenAndSaid(string typed, string? meant, string songs)
    {
        Assert.Equal(songs, Find(typed, out var said));
        Assert.Equal(meant, said);
    }

    [Theory]
    [InlineData("s18", "level = S18", "")]
    [InlineData("S 18", "level = S18", "")]
    [InlineData("slam s18", "level = S18", "slam")]
    [InlineData("s18 slam", "level = S18", "slam")]
    [InlineData("double 20 good night", "level = D20", "good night")]
    [InlineData("d20-22", "level between D20-D22", "")]
    [InlineData("d22 - d20", "level between D20-D22", "")]
    [InlineData("d20-", "level = D20", "")]
    [InlineData("s20+", "level >= S20", "")]
    [InlineData("hd21", "level = HD21", "")]
    [InlineData("coop", "level = CoOp", "")]
    [InlineData("co-op 3", "level = CoOp3", "")]
    [InlineData("coop x4", "level = CoOp4", "")]
    [InlineData("c3", "level = CoOp3", "")]
    [InlineData("crazy 9", "level = Crazy9", "")]
    [InlineData("another hard 9", "level = AnotherHard9", "")]
    [InlineData("1950", null, "1950")]
    [InlineData("20", null, "20")]
    [InlineData("s.o.s", null, "s o s")]
    [InlineData("crazy", null, "crazy")]
    [InlineData("s30", null, "s30")]
    [InlineData("c6", null, "c6")]
    [InlineData("s20-d22", null, "s20 d22")]
    [Trait("Verifies", "CHLIST-002")]
    public void ALevelAmongTheWordsIsReadTheWayPlayersWriteIt(string typed, string? level, string words)
    {
        var read = PlainSearch.Read(typed, PqlWords.OfNoMix);

        Assert.Equal(level, read.Level == null ? null : PqlWriter.Write(read.Level));
        Assert.Equal(words, string.Join(' ', read.Words.Select(word => word.Written)));
    }

    [Fact]
    [Trait("Verifies", "CHLIST-002")]
    public void OnlyTheFirst200LettersAreRead()
    {
        var (fits, goesOn) = ($"{new string(' ', 196)}slam", $"{new string(' ', 196)}slam s18 night");

        Assert.Equal(["slam"], PlainSearch.Read(fits, PqlWords.OfNoMix).Words.Select(word => word.Written));
        Assert.Equal(["slam"], PlainSearch.Read(goesOn, PqlWords.OfNoMix).Words.Select(word => word.Written));
        Assert.Null(PlainSearch.Read(goesOn, PqlWords.OfNoMix).Level);
    }

    private string Find(string typed, out string? meant)
    {
        var found = _index.Find(PlainSearch.Read(typed, PqlWords.OfNoMix).Words);
        meant = found.Meant;
        return string.Join(", ", Charts.Where(chart => found.Those.Contains(chart.Id))
            .Select(chart => chart.Song.Name.ToString()).Order(StringComparer.Ordinal));
    }

    private static Chart AChart(string song, string artist, string stepArtist = "EXC")
    {
        return new ChartBuilder().WithSongName(song).WithArtist(artist).WithStepArtist(stepArtist).Build();
    }
}
