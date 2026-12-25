using ScoreTracker.Components.Theming;
using ScoreTracker.Domain.Models.Titles;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Storybook;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class GamePicturesTests
{
    private const string Root = "https://piuimages.arroweclip.se/";

    [Theory]
    [InlineData(MixEnum.Phoenix2, ChartType.Single, "S22", "difficulty/Phoenix2/s22.png")]
    [InlineData(MixEnum.Phoenix, ChartType.CoOp, "CoOp3", "difficulty/Phoenix/coop3.png")]
    [InlineData(MixEnum.Rise, ChartType.HalfDouble, "HD8", "difficulty/Phoenix2/hdb8.png")]
    [InlineData(MixEnum.RiseArcade, ChartType.Double, "D23", "difficulty/Phoenix2/d23.png")]
    [InlineData(MixEnum.XX, ChartType.Double, "D21", "difficulty/d21.png")]
    [InlineData(MixEnum.Phoenix2, ChartType.SinglePerformance, "SP3", "difficulty/sp3.png")]
    public void EveryMixHasItsSetOfBubbles(MixEnum mix, ChartType type, string difficulty, string address)
    {
        Assert.Equal(Root + address, GamePictures.Bubble(mix, type, difficulty));
    }

    [Fact]
    public void AChartWithANameOrWithALevelBesideItsPlayersIsALabel()
    {
        var chart = SampleCharts.Odin;

        Assert.Equal($"{Root}difficulty/Phoenix2/d23.png", GamePictures.Bubble(chart));
        Assert.Null(GamePictures.Bubble(chart with { Mix = MixEnum.Nx2, Slot = LegacySlot.Crazy }));
        Assert.Null(GamePictures.Bubble(chart with { Mix = MixEnum.Zero, Type = ChartType.HalfDouble }));
        Assert.Null(GamePictures.Bubble(chart with { Mix = MixEnum.Fiesta2, Type = ChartType.CoOp, Level = 19, PlayerCountOverride = 2 }));
        Assert.Equal($"{Root}difficulty/coop2.png", GamePictures.Bubble(chart with { Mix = MixEnum.Prime2, Type = ChartType.CoOp, Level = 2 }));
    }

    [Theory]
    [InlineData(MixEnum.Phoenix2, "letters/ssplus.png", "letters/ssplus_broken.png", "plates/sg.png")]
    [InlineData(MixEnum.Phoenix, "letters/ssplus.png", "letters/ssplus_broken.png", "plates/sg.png")]
    [InlineData(MixEnum.Rise, "letters/Rise/ssplus.png", "letters/Rise/ssplus_broken.png", "plates/Rise/sg.png")]
    public void LettersAndPlatesAreTheMixsOwn(MixEnum mix, string whole, string broken, string plate)
    {
        Assert.Equal([Root + whole, Root + broken, Root + plate],
            [GamePictures.Letter(PhoenixLetterGrade.SSPlus, false, mix), GamePictures.Letter(PhoenixLetterGrade.SSPlus, true, mix), GamePictures.Plate(PhoenixPlate.SuperbGame, mix)]);
    }

    [Fact]
    public void APassCommandALevelAndAMixHaveTheirsToo()
    {
        Assert.Equal($"{Root}commands/Pass_Grade_SSS+.png", GamePictures.PassCommand(PhoenixLetterGrade.SSSPlus));
        Assert.Equal($"{Root}commands/Pass_Plate_MG.png", GamePictures.PassCommand(PhoenixPlate.MarvelousGame));
        Assert.Equal($"{Root}pumbility/p2/pumbility_04.png", GamePictures.PumbilityLevel(4));
        Assert.Equal(["/img/mixes/phoenix2.png", "/img/mixes/rise.png", "/img/mixes/rise.png"], new[] { MixEnum.Phoenix2, MixEnum.Rise, MixEnum.RiseArcade }.Select(GamePictures.Logo));
    }

    [Fact]
    [Trait("Verifies", "TITLE-001")]
    public void AMixHasTitlesWhereTheSiteHasAListOfThem()
    {
        Assert.Equal(Enum.GetValues<MixEnum>().Where(mix => TitleLists.For(mix) != null || mix == MixEnum.XX), Enum.GetValues<MixEnum>().Where(mix => mix.HasTitles()));
    }
}
