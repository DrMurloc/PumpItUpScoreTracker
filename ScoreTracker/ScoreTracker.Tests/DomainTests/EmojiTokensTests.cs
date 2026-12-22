using ScoreTracker.Domain.Services;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.TestData;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class EmojiTokensTests
{
    [Theory]
    [InlineData(MixEnum.Rise, "#LETTERGRADE|Rise/SS|False#")]
    [InlineData(MixEnum.Phoenix2, "#LETTERGRADE|SS|False#")]
    [InlineData(MixEnum.Phoenix, "#LETTERGRADE|SS|False#")]
    [InlineData(MixEnum.RiseArcade, "#LETTERGRADE|SS|False#")]
    public void AGradeTokenNamesTheMixsOwnArtSetWhenItHasOne(MixEnum mix, string token)
    {
        Assert.Equal(token, EmojiTokens.LetterGrade(mix, PhoenixLetterGrade.SS, false));
    }

    [Fact]
    public void ABrokenGradeSaysSo()
    {
        Assert.Equal("#LETTERGRADE|Rise/A|True#", EmojiTokens.LetterGrade(MixEnum.Rise, PhoenixLetterGrade.A, true));
    }

    [Theory]
    [InlineData(MixEnum.Rise, "#PLATE|Rise/UltimateGame#")]
    [InlineData(MixEnum.Phoenix2, "#PLATE|UltimateGame#")]
    public void AnAwardTokenNamesTheMixsOwnArtSetWhenItHasOne(MixEnum mix, string token)
    {
        Assert.Equal(token, EmojiTokens.Plate(mix, PhoenixPlate.UltimateGame));
        Assert.Equal(token, EmojiTokens.PlateNamed(mix, "UltimateGame"));
    }

    [Fact]
    public void NoAwardWritesTheEmptyToken()
    {
        Assert.Equal("#PLATE|#", EmojiTokens.Plate(MixEnum.Rise, null));
    }

    [Theory]
    [InlineData(MixEnum.Rise, ChartType.HalfDouble, 23, "#DIFFICULTY|HD23#")]
    [InlineData(MixEnum.Phoenix2, ChartType.HalfDouble, 21, "HD21")]
    [InlineData(MixEnum.XX, ChartType.HalfDouble, 12, "HD12")]
    [InlineData(MixEnum.Phoenix2, ChartType.Double, 21, "#DIFFICULTY|D21#")]
    [InlineData(MixEnum.XX, ChartType.DoublePerformance, 16, "#DIFFICULTY|DP16#")]
    [InlineData(MixEnum.Phoenix2, ChartType.CoOp, 3, "#DIFFICULTY|CoOp3#")]
    [Trait("Verifies", "BOT-018")]
    public void OnlyAHalfDoubleBesideTheMixsOwnDoublesIsWrittenOut(MixEnum mix, ChartType type, int level,
        string written)
    {
        var chart = new ChartBuilder().WithMix(mix).WithType(type).WithLevel(level).Build();

        Assert.Equal(written, EmojiTokens.Difficulty(chart));
    }
}
