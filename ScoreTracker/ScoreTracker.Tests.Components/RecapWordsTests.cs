using System.Globalization;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components.Recaps.Words;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class RecapWordsTests : RecapTestBase
{
    private static RecapWords WordsIn(string language)
    {
        In(language);
        return new RecapWords(CultureInfo.CurrentUICulture, 2026);
    }

    private static string Marked(Said said)
    {
        return string.Concat(said.Stretches.Select(s =>
        {
            var words = string.Concat(s.Pieces.Select(p => p.Kind == null ? p.Text : $"[{p.Place}{p.Kind}:{p.Text}]"));
            return s.IsGold ? $"<{words}>" : words;
        }));
    }

    [Theory]
    [InlineData("en-US", "August 1", "December 10, 2025")]
    [InlineData("es-ES", "1\u00a0de\u00a0agosto", "10\u00a0de\u00a0diciembre de 2025")]
    [InlineData("es-MX", "1\u00a0de\u00a0agosto", "10\u00a0de\u00a0diciembre de 2025")]
    [InlineData("fr-FR", "1er\u00a0août", "10\u00a0décembre 2025")]
    [InlineData("it-IT", "1\u00a0agosto", "10\u00a0dicembre 2025")]
    [InlineData("pt-BR", "1º\u00a0de\u00a0agosto", "10\u00a0de\u00a0dezembro de 2025")]
    [InlineData("ja-JP", "8月1日", "2025年12月10日")]
    [InlineData("ko-KR", "8월\u00a01일", "2025년\u00a012월\u00a010일")]
    [InlineData("en-ZW", "1\u00a0August", "10\u00a0December 2025")]
    [Trait("Verifies", "Y26-003")]
    public void ADayIsWrittenAsItsLanguageWritesItWithTheYearOnlyWhenItIsBeforeThisOne(string language, string thisYear,
        string before)
    {
        var words = WordsIn(language);

        Assert.Equal(thisYear, words.Day(new DateOnly(2026, 8, 1)));
        Assert.Equal(before, words.Day(new DateOnly(2025, 12, 10)));
        Assert.DoesNotContain("2027", words.Day(new DateOnly(2027, 1, 14)));
    }

    [Theory]
    [InlineData("en-US", "2,852")]
    [InlineData("es-MX", "2,852")]
    [InlineData("it-IT", "2.852")]
    [InlineData("ko-KR", "2,852")]
    public void ANumberIsGroupedAsItsLanguageGroupsIt(string language, string written)
    {
        Assert.Equal(written, WordsIn(language).Count(2_852));
    }

    [Fact]
    public void EveryValueSaysWhichPlaceOfTheTextItFills()
    {
        var said = WordsIn("en-US").Say("{1} plays, and {0} came last.", LogIn, 40);

        Assert.Equal("[1count:40] plays, and [0chart:Log In S20] came last.", Marked(said));
    }

    [Fact]
    public void StarsPaintTheWordsBetweenThemGold()
    {
        Assert.Equal("You do this more than <[0count:93]> of players.",
            Marked(WordsIn("en-US").Say("You do this more than *{0}* of players.", 93)));
    }

    [Theory]
    [InlineData("What's left", "What’s left")]
    [InlineData("Phoenix 2 started you at zero.", "Phoenix\u00a02 started you at zero.")]
    [InlineData("Phoenix 2026", "Phoenix 2026")]
    [InlineData("Co-op ×4", "Co-\u2060op\u00a0×4")]
    [InlineData("On y va ?", "On y va\u00a0?")]
    [InlineData("« Oui »", "«\u00a0Oui\u00a0»")]
    [InlineData("The Break\u00adthrough", "The Breakthrough")]
    [Trait("Verifies", "DECK-017")]
    public void WhatBelongsTogetherNeverBreaksAcrossTwoLines(string text, string said)
    {
        Assert.Equal(said, WordsIn("en-US").Say(text).ToString());
    }

    [Fact]
    public void AFullStopAfterANameThatEndsInOneIsDropped()
    {
        var words = WordsIn("en-US");

        Assert.Equal("Danced with Mr.", words.Say("Danced with {0}.", new Recaps.Contracts.RecapPerson(PlayerOne, "Mr.", null))
            .ToString());
        Assert.Equal("Phoenix.", words.Say("{0}.", MixEnum.Phoenix).ToString());
        Assert.Equal("Mr.", WordsIn("ja-JP").Say("{0}。", new Recaps.Contracts.RecapPerson(PlayerOne, "Mr.", null)).ToString());
    }

    [Fact]
    [Trait("Verifies", "DECK-017")]
    public void InJapaneseNothingLeavesTheValueItBelongsToAndALineEndsOnlyWhereItIsMarked()
    {
        var words = WordsIn("ja-JP");

        Assert.Equal("クリアした[0count:415]\u2060譜面は、置いてきました。",
            Marked(words.Say("クリアした{0}譜面は、置いてきました。", 415)));
        Assert.True(words.Say("踏んで\u200b進む").EndsLinesWhereMarked);
        Assert.False(words.Say("閉じる").EndsLinesWhereMarked);
        Assert.Equal("踏んで進む", words.Plain("踏んで\u200b進む"));
    }

    [Theory]
    [InlineData("8 6 - FULL SONG -", ChartType.Double, 23, "8 6 Full Song D23")]
    [InlineData("Bemera - SHORT CUT -", ChartType.Single, 21, "Bemera Short Cut S21")]
    [InlineData("Super Fantasy", ChartType.CoOp, 2, "Super Fantasy Co-\u2060op\u00a0×2")]
    [InlineData("Athena's Shield", ChartType.Single, 22, "Athena’s Shield S22")]
    [Trait("Verifies", "Y26-003")]
    public void AChartIsCalledByItsSongAndItsLevel(string song, ChartType type, int level, string called)
    {
        Assert.Equal(called, RecapWords.NameOf(ChartOf(song, type, level)));
    }

    [Fact]
    [Trait("Verifies", "DECK-017")]
    public void TheLongestSongMayBreakInItsMiddle()
    {
        var song = ChartOf("Pneumonoultramicroscopicsilicovolcanoconiosis ft. Kagamine Len/GUMI", ChartType.Single, 16);

        Assert.Equal(5, RecapWords.NameOf(song).Count(c => c == '\u00ad'));
        Assert.DoesNotContain('\u00ad', new RecapWords(CultureInfo.CurrentUICulture, 2026).Plain("{0}", song));
    }
}
