using AngleSharp.Dom;
using Bunit;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class RecapOlderMixesTests : RecapTestBase
{
    private static readonly Chart Ignition = ChartOf("Ignition Starts", ChartType.Single, 12);
    private static readonly Chart NewSong = ChartOf("New Song", ChartType.Double, 20);

    private static OlderMixesSlide SongsFrom(Func<MixEnum, int> songs)
    {
        return new OlderMixesSlide(OlderMixes.CameOutIn.Keys.Where(mix => mix is not (MixEnum.Phoenix or MixEnum.Phoenix2))
            .Select(mix => new SongsOfAMix(mix, songs(mix))).ToArray());
    }

    private static TwoSongsOfADay TwoSongs(MixEnum oldest, int minutes = 12)
    {
        return new TwoSongsOfADay(new DateOnly(2026, 8, 1), new SongOfAMix(Ignition.Id, oldest),
            new SongOfAMix(NewSong.Id, MixEnum.Phoenix2), minutes);
    }

    private IElement DrawMixes(OlderMixesSlide slide)
    {
        return Draw(Seen(SeenBy(DeckOf() with { OlderMixes = slide }, false), Ignition, NewSong)).Find(".every");
    }

    [Fact]
    [Trait("Verifies", "Y26-009")]
    public void ThreeMissingWouldFinishTheSet()
    {
        var slide = DrawMixes(SongsFrom(mix => mix is MixEnum.Rebirth or MixEnum.Exceed2 or MixEnum.Zero ? 0 : 4));

        Assert.Equal("Every Pump Since 1999", Words(slide.QuerySelector("h2")!));
        Assert.Equal(new[]
        {
            "This year you played songs from 19 of the 22 older mixes still in the game.",
            "The Rebirth, Exceed 2 and Zero would finish the set."
        }, slide.QuerySelectorAll(".words p").Select(Words));
        Assert.Equal((22, 3), (slide.QuerySelectorAll(".sl").Length, slide.QuerySelectorAll(".gap").Length));
    }

    [Fact]
    [Trait("Verifies", "Y26-009")]
    public void WithAllOfThemNothingIsMissingAndTheTwoSongsOfADayAreTold()
    {
        var slide = DrawMixes(SongsFrom(_ => 2) with { TwoSongs = TwoSongs(MixEnum.Prime, 1) });

        Assert.Equal(new[]
        {
            "This year you played songs from all 22 older mixes still in the game.",
            "One day in August you played Ignition Starts, from 2014, and New Song, from 2026. One minute apart."
        }, slide.QuerySelectorAll("p").Select(Words));
    }

    [Fact]
    [Trait("Verifies", "Y26-009")]
    public void TwoSongsFarEnoughApartAreATimeMachine()
    {
        var slide = DrawMixes(SongsFrom(mix => mix == MixEnum.FirstDanceFloor ? 0 : 3) with { TwoSongs = TwoSongs(MixEnum.Fiesta, 91) });

        Assert.Equal("Time Machine", Words(slide.QuerySelector("h2")!));
        Assert.Equal("One day in August you played Ignition Starts, from 2010, and New Song, from 2026.",
            Words(Assert.Single(slide.QuerySelectorAll("p"))));
        Assert.Equal(new[] { "2010", "2026" }, LabelsIn(slide));
        Assert.Equal(new[] { "Fiesta", "Phoenix 2" }, new[] { ".first .nm", ".last .nm" }.Select(end => Words(slide.QuerySelector(end)!)));
    }

    [Theory]
    [InlineData(false, "22 are still in the game.")]
    [InlineData(true, "Rise has songs from 22.")]
    [Trait("Verifies", "Y26-009")]
    public void SongsFromFourteenOlderPumpsWithNoPairOfSongs(bool isOnRise, string line)
    {
        var slide = DrawMixes(SongsFrom(mix => OlderMixes.CameOutIn[mix] < 2006 ? 0 : 5) with { IsOnRise = isOnRise });

        Assert.Equal("Songs from 11 older Pumps", Words(slide.QuerySelector("h2")!));
        Assert.Equal(new[] { line }, slide.QuerySelectorAll("p").Select(Words));
    }

    [Fact]
    [Trait("Verifies", "Y26-009")]
    public void ATimeMachineWhoseSongIsGoneCountsTheMixesInstead()
    {
        var slide = DrawMixes(SongsFrom(mix => mix == MixEnum.FirstDanceFloor ? 0 : 3) with
        {
            TwoSongs = TwoSongs(MixEnum.Fiesta) with { Oldest = new SongOfAMix(Guid.NewGuid(), MixEnum.Fiesta) }
        });

        Assert.Equal("Songs from 21 older Pumps", Words(slide.QuerySelector("h2")!));
        Assert.Empty(slide.QuerySelectorAll(".day, .far"));
    }
}
