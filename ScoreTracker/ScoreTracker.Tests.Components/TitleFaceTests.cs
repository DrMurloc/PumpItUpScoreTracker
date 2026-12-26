using ScoreTracker.Web.Components.Recaps.Words;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class TitleFaceTests
{
    [Theory]
    [InlineData("Step", 138.9)]
    [InlineData("Goodbye,", 295.1)]
    [InlineData("AVATAR", 236.0)]
    [InlineData("LYRA", 150.1)]
    [InlineData("Open\u00a0mine", 332.9)]
    [InlineData("踏んで", 258.0)]
    [InlineData("밟으세요", 320.0)]
    [InlineData("Быстрые", 302.0)]
    [InlineData("Break\u00adthrough", 433.4)]
    public void AWordIsAsWideAsItsLettersAndThePairsThatSitCloser(string word, double width)
    {
        Assert.Equal(width, TitleFace.WidthOf(word), .06);
    }

    [Theory]
    [InlineData("Step on", new[] { "Step on" })]
    [InlineData("À vos touches", new[] { "À vos", "touches" })]
    [InlineData("踏んで\u200b進む", new[] { "踏んで", "進む" })]
    public void WordsStandInOneLineOrTwoWhicheverIsBigger(string words, string[] lines)
    {
        Assert.Equal(lines, TitleFace.InOneLineOrTwo(words,
            l => Math.Min(l.Count > 1 ? 47.5 : 56.2, 123 / (l.Max(TitleFace.WidthOf) / 100 * 1.07))));
    }
}
