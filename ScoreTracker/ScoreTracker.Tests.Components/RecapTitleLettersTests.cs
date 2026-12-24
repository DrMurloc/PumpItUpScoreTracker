using System.Text;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using Bunit;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components.Recaps.Words;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class RecapTitleLettersTests : RecapTestBase
{
    private const string InTheTitleFace = "h1, h2, h3, h4, .tt, .pad .go, .k, .rc-l, .br span, ol b, ol i";
    private const string GivenByOthers = ".na, .v-person, .v-community, .v-song, .v-chart, .v-artist";

    private static readonly IReadOnlySet<string> WordsUntilTheOldRecapGoes = new HashSet<string> { "스크롤", "パーフェクトゲーム" };

    private static readonly Regex Ours = new("[\u1100-\u11ff\u2e80-\u9fff\uac00-\ud7af\uff00-\uffef]");

    private static IReadOnlySet<Rune> LettersOf(string font)
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(folder!.FullName, "ScoreTracker.sln"))) folder = folder.Parent;
        return Woff2Letters.In(File.ReadAllBytes(Path.Combine(folder.FullName, "ScoreTracker", "wwwroot", "fonts", font)));
    }

    private static string TitleWordsIn(IElement title)
    {
        var words = (IElement)title.Clone();
        foreach (var given in words.QuerySelectorAll(GivenByOthers)) given.Remove();
        return RecapWords.WithoutMarks(words.TextContent);
    }

    private static IEnumerable<string> TitlesOf(IRenderedComponent<Web.Components.Recaps.Year2026.Deck> deck)
    {
        return deck.FindAll(InTheTitleFace).Concat(deck.FindAll("template")
                .SelectMany(page => ((IHtmlTemplateElement)page).Content.QuerySelectorAll(InTheTitleFace)))
            .Select(TitleWordsIn);
    }

    private static IEnumerable<RecapDeck> DecksWithEveryTitle()
    {
        var year = AYear(new WhatHappened.TheRebuild(199, 66, Array.Empty<SoFar>()), 103, PlayerTwo.Id);
        var habits = EveryRecord<BadgeProof>().Select(proof => new Habit(proof, .95)).ToArray();
        yield return DeckOf(new CoverSlide(new[] { MixEnum.Phoenix2 }, false), new GoodbyeSlide(415, null));
        yield return DeckOf(new CoverSlide(new[] { MixEnum.Rise }, true)) with { Year = year, Early = new EarlySlide(44) };
        yield return DeckOf() with
        {
            Year = year, Type = AType(PlayerType2026.PumpMashter, known: PlayerTwo.Id) with { Habits = habits },
            Card = new CardSlide(EveryRecord<Proof>().ToArray())
        };
    }

    [Theory]
    [InlineData("ko-KR", "recap-ko.woff2")]
    [InlineData("ja-JP", "recap-ja.woff2")]
    [Trait("Verifies", "DECK-017")]
    public void TheTitleLettersOfAKoreanAndAJapanesePageHoldEveryTitle(string language, string font)
    {
        In(language);
        var letters = LettersOf(font);
        var titles = DecksWithEveryTitle().SelectMany(deck => TitlesOf(Draw(Seen(deck, true, PlayerTwo)))).Distinct()
            .Where(words => Ours.IsMatch(words) && !WordsUntilTheOldRecapGoes.Contains(words)).ToArray();

        Assert.True(titles.Length >= 100, $"only {titles.Length} titles to look at");
        Assert.True(letters.Count > 100, $"only {letters.Count} letters read from {font}");
        Assert.Empty(titles.SelectMany(words => words.EnumerateRunes().Where(letter =>
            Ours.IsMatch(letter.ToString()) && !letters.Contains(letter)).Select(letter => $"{letter} of {words}")));
    }
}
