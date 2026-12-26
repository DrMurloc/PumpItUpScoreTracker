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
            var words = string.Concat(s.Pieces.Select(p => p.Kind == null ? p.Text : $"[{p.Place}{p.Kind}:{p.Text}{(p.Counter.Length > 0 ? "+" + p.Counter : null)}]"));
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
    [InlineData("Etude OP 10-4", "Etude OP 10-\u20604")]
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
    public void AGapInsideAKoreanTitleIsNoWiderThanOneBetweenItsWords()
    {
        Assert.Equal(TitleFace.WidthOf("코옵") + 22 + TitleFace.WidthOf("7") + TitleFace.WidthOf("개"), TitleFace.WidthOf("코옵\u00a07개"), 3);
    }

    [Fact]
    [Trait("Verifies", "DECK-017")]
    public void TheLongestSongMayBreakInItsMiddle()
    {
        var song = ChartOf("Pneumonoultramicroscopicsilicovolcanoconiosis ft. Kagamine Len/GUMI", ChartType.Single, 16);

        Assert.Equal(5, RecapWords.NameOf(song).Count(c => c == '\u00ad'));
        Assert.DoesNotContain('\u00ad', new RecapWords(CultureInfo.CurrentUICulture, 2026).Plain("{0}", song));
    }

    [Theory]
    [InlineData("en-US", 6, "[0few:Six] more plays, and [1few:six] again.")]
    [InlineData("en-US", 10, "[0count:10] more plays, and [1count:10] again.")]
    [InlineData("es-ES", 6, "[0count:6] more plays, and [1count:6] again.")]
    public void OnlyEnglishWritesSmallNumbersOutWithACapitalWhereTheyOpenASentence(string language, int count, string said)
    {
        Assert.Equal(said, Marked(WordsIn(language).Say("{0} more plays, and {1} again.", SaidValue.Few(count), SaidValue.Few(count))));
    }

    [Theory]
    [InlineData("en-US", "{0} in the world", "[0place:1st] in the world")]
    [InlineData("es-ES", "N.º\u00a0{0} del mundo", "[0place:N.º\u00a01] del mundo")]
    [InlineData("fr-FR", "N°\u00a0{0} mondial", "[0place:N°\u00a01] mondial")]
    [InlineData("ja-JP", "世界\u200b{0}位", "世界\u200b[0place:1位]")]
    [InlineData("ko-KR", "세계 {0}위", "세계 [0place:1위]")]
    [Trait("Verifies", "Y26-007")]
    public void APlaceTakesItsSignOrItsCounterAlong(string language, string text, string said)
    {
        Assert.Equal(said, Marked(WordsIn(language).Say(text, SaidValue.Place(1))));
    }

    [Theory]
    [InlineData(2, "2nd")]
    [InlineData(3, "3rd")]
    [InlineData(11, "11th")]
    [InlineData(21, "21st")]
    [InlineData(112, "112th")]
    public void AnEnglishPlaceEndsAsItIsSpoken(int place, string written)
    {
        Assert.Equal(written, WordsIn("en-US").Place(place));
    }

    [Theory]
    [InlineData("en-US", "{0} more plays and you'll have one.", "[0drawn:44] more plays and you’ll have one.")]
    [InlineData("ja-JP", "あと\u200b{0}回\u200bプレイすると、当確が出ます。", "あと\u200b[0drawn:44+回]\u200bプレイすると、当確が出ます。")]
    [InlineData("ko-KR", "{0}판 더 하면 결과가 나옵니다.", "[0drawn:44+판] 더 하면 결과가 나옵니다.")]
    [Trait("Verifies", "Y26-006")]
    public void ANumberDrawnBigTakesItsCounterAlong(string language, string text, string said)
    {
        Assert.Equal(said, Marked(WordsIn(language).Say(text, SaidValue.Drawn(44))));
    }

    [Theory]
    [InlineData("en-US", "{0} charts", "", "3,038", "", "charts")]
    [InlineData("ja-JP", "{0}譜面", "", "3,038", "譜面", "")]
    [InlineData("ko-KR", "{0}개 채보", "", "3,038", "개", "채보")]
    [InlineData("ko-KR", "채보 {0}개", "채보", "3,038", "개", "")]
    [Trait("Verifies", "Y26FLAG-007")]
    public void WhatStandsAroundANumberDrawnBigIsWrittenBesideIt(string language, string text, string before, string number,
        string counter, string after)
    {
        var around = AroundANumber.In(WordsIn(language).Say(text, SaidValue.Drawn(3_038)));

        Assert.Equal((before, number, counter, after), (around.Before, around.Number, around.Counter, around.After));
    }

    [Theory]
    [InlineData("en-US", "Aug 1", "Sep 27")]
    [InlineData("es-ES", "1\u00a0ago", "27\u00a0sept")]
    [InlineData("fr-FR", "1er\u00a0août", "27\u00a0sept.")]
    [InlineData("it-IT", "1\u00a0ago", "27\u00a0set")]
    [InlineData("pt-BR", "1\u00a0ago.", "27\u00a0set.")]
    [InlineData("ja-JP", "8/1", "9/27")]
    [InlineData("ko-KR", "8/1", "9/27")]
    [Trait("Verifies", "Y26OTHER-004")]
    public void UnderAPileThereIsRoomForAShortDay(string language, string first, string later)
    {
        var words = WordsIn(language);

        Assert.Equal((first, later), (words.ShortDay(new DateOnly(2026, 8, 1)), words.ShortDay(new DateOnly(2026, 9, 27))));
    }

    [Theory]
    [InlineData("Typed_A_Long_Name", "Typed_A_", "Long_Name")]
    [InlineData("COMPLETIONIST", null, null)]
    [InlineData("DrMurloc", "Dr", "Murloc")]
    [InlineData("LAST BUS", "LAST", "BUS")]
    [InlineData("EXCEL_99", "EXCEL_", "99")]
    [InlineData("구두쇠와 친구들", "구두쇠와", "친구들")]
    [InlineData("ABC", null, null)]
    [Trait("Verifies", "Y26OTHER-003")]
    public void ALongNameComesApartWhereItsPartsMeetAndNowhereElse(string name, string? first, string? second)
    {
        var rows = TitleFace.InTwoRows(name);

        Assert.Equal((first, second), (rows?.First, rows?.Second));
    }

    [Theory]
    [InlineData("en-US", "{0}, {1}", "{0} and {1}", "The Rebirth, Exceed 2 and Infinity.")]
    [InlineData("es-ES", "{0}, {1}", "{0} y {1}", "The Rebirth, Exceed 2 e Infinity.")]
    [InlineData("ja-JP", "{0}、{1}", "{0}、{1}", "The Rebirth、Exceed 2、Infinity.")]
    [Trait("Verifies", "Y26-009")]
    public void SeveralOfThemAreJoinedAsTheLanguageJoinsThem(string language, string comma, string and, string said)
    {
        SaidValue[] mixes = [MixEnum.Rebirth, MixEnum.Exceed2, MixEnum.Infinity];

        Assert.Equal(said, WordsIn(language).Say("{0}.", SaidValue.AllOf(mixes, new ListWords(comma, and))).ToString().Replace('\u00a0', ' '));
        Assert.Equal(3, WordsIn(language).Say("{0}.", SaidValue.AllOf(mixes, new ListWords(comma, and), true)).ToString().Split(comma[3]).Length);
    }

    [Theory]
    [InlineData("en-US", "96%", "0.4%", "1.6")]
    [InlineData("es-ES", "96\u00a0%", "0,4\u00a0%", "1,6")]
    [InlineData("fr-FR", "96\u00a0%", "0,4\u00a0%", "1,6")]
    [InlineData("pt-BR", "96%", "0,4%", "1,6")]
    [InlineData("ko-KR", "96%", "0.4%", "1.6")]
    [Trait("Verifies", "Y26-005")]
    public void AShareIsWrittenAsItsLanguageWritesIt(string language, string share, string small, string times)
    {
        var words = WordsIn(language);

        Assert.Equal((share, small, times), (words.Percent(.957, 0), words.Percent(.0042, 1), words.OneDecimal(1.62)));
    }

    [Theory]
    [InlineData("en-US", "June", "June")]
    [InlineData("es-ES", "Junio", "junio")]
    [InlineData("ko-KR", "6월", "6월")]
    [Trait("Verifies", "Y26-004")]
    public void AMonthHasACapitalWhereItOpensASentence(string language, string first, string later)
    {
        Assert.Equal($"[0month:{first}]: [1month:{later}].", Marked(WordsIn(language).Say("{0}: {1}.",
            SaidValue.MonthOf(new DateOnly(2026, 6, 24)), SaidValue.MonthOf(new DateOnly(2026, 6, 24)))));
    }
}
