using System.Text;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using Bunit;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components.Recaps.Words;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class RecapTitleLettersTests : RecapTestBase
{
    private const string InTheTitleFace = "h1, h2, h3, h4, .tt, .go";
    private const string GivenByOthers = ".na, .v-person, .v-community, .v-song, .v-chart, .v-artist";
    private const string StepOnUntilTheOldRecapGoes = "스크롤";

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

    [Theory]
    [InlineData("ko-KR", "recap-ko.woff2")]
    [InlineData("ja-JP", "recap-ja.woff2")]
    [Trait("Verifies", "DECK-017")]
    public void TheTitleLettersOfAKoreanAndAJapanesePageHoldEveryTitle(string language, string font)
    {
        In(language);
        var letters = LettersOf(font);
        var titles = new[] { false, true }.SelectMany(isOnKeyboard => Draw(Opened(DeckOf(
                    new CoverSlide(new[] { MixEnum.Phoenix2, MixEnum.Phoenix }, isOnKeyboard), new GoodbyeSlide(415, null))))
                .FindAll(InTheTitleFace).Select(TitleWordsIn))
            .Where(words => Ours.IsMatch(words) && words != StepOnUntilTheOldRecapGoes).ToArray();

        Assert.True(titles.Length >= 3, $"only {titles.Length} titles to look at");
        Assert.True(letters.Count > 100, $"only {letters.Count} letters read from {font}");
        Assert.Empty(titles.SelectMany(words => words.EnumerateRunes().Where(letter =>
            Ours.IsMatch(letter.ToString()) && !letters.Contains(letter)).Select(letter => $"{letter} of {words}")));
    }
}
