using Microsoft.Extensions.Localization;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components.Recaps.Parts;
using ScoreTracker.Web.Components.Recaps.Words;
using ScoreTracker.Web.Components.Recaps.Year2026.Words;
using static ScoreTracker.Web.Components.Recaps.Words.SaidValue;
using Chart = ScoreTracker.SharedKernel.Models.Chart;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Doors;

public sealed record DoorOnTheWall(MoreDoor Behind, string Sheet, string Name, IReadOnlyList<Sentence> Line)
{
    private const int FewestDoors = 2;

    public Sign Sign => DoorSigns.All[Behind.GetType()];

    public static IReadOnlyList<DoorOnTheWall> On(OpenedRecap recap, IStringLocalizer<App> L)
    {
        var doors = (recap.Deck.More?.Doors ?? []).Select(door => Of(door, L, recap)).OfType<DoorOnTheWall>().ToArray();
        return doors.Length < FewestDoors ? [] : doors;
    }

    private static DoorOnTheWall? Of(MoreDoor door, IStringLocalizer<App> L, OpenedRecap recap)
    {
        return door switch
        {
            MoreDoor.HardestPass p => About(p.ChartId, HardestPassSheet.Sheet, L["Hardest pass"],
                chart => new Sentence(L["{0}, {1}."], InANarrowPlace(chart), p.Score)),
            MoreDoor.StuckInYourFeet p => About(p.ChartOfTheSongId, StuckInYourFeetSheet.Sheet, L["Stuck in Your Feet"],
                song => new Sentence(L["{0}, in {1} sessions."], InANarrowPlace(song, false), Few(p.Sessions))),
            MoreDoor.BlameAndThankThesePeople p => Named(BlameAndThankSheet.Sheet, L["Blame These People, Thank These People"],
                new Sentence(L["{0} made the steps. {1} made the songs."], Artist(p.StepArtist), Artist(p.SongArtist))),
            MoreDoor.YourLoveLife p => p.Songs.Count(song => recap.ChartOn(MixEnum.Phoenix2, song.ChartOfTheSongId) != null) > 1
                ? Named(LoveLifeSheet.Sheet, L["Your love life"],
                    p.Songs.Select(song => (song.Part, Chart: recap.ChartOn(MixEnum.Phoenix2, song.ChartOfTheSongId)))
                        .Where(song => song.Chart != null).Select(song => PartOf(L, song.Part, song.Chart!)).First())
                : null,
            MoreDoor.YouVersusTheOldYou p => Named(OldYouSheet.Sheet, L["You vs. the old you"],
                new Sentence(L["On {0} old charts: old you {1}, new you {2}."], p.Charts, p.WonByTheOldYou, p.WonByTheNewYou)),
            MoreDoor.DancePartner p => Named(DancePartnerSheet.Sheet, L["Dance Partner"], new Sentence(p.Nights == 1
                ? L["{0} songs together, {1} night."]
                : L["{0} songs together, {1} nights."], Few(p.Songs), Few(p.Nights))),
            MoreDoor.WorldFamous p => recap.Deck.InTheWorld == null
                ? null
                : About(p.ChartId, WorldFamousSheet.Sheet, L["World Famous"],
                    chart => new Sentence(L["{0} in the world on {1}."], Place(p.Place), InANarrowPlace(chart))),
            MoreDoor.WhereTheTimeWent p => Named(WhereTheTimeWentSheet.Sheet, L["Where the time went"],
                new Sentence(L["{0} hours at the arcade, {1} with a song on."], Few(p.HoursAtTheArcade), Few(p.HoursOfSongs))),
            MoreDoor.WhatYouPulledOff p => L.LineOf(p.Proof, recap) is { } line
                ? new DoorOnTheWall(p, WhatYouPulledOffSheet.Sheet, L["What you pulled off"],
                    line.Prepend(new Sentence(L["Name: {0}."], Called(L.NameOf(p.Proof.Achievement())))).ToArray())
                : null,
            MoreDoor.MoreThanMost p => Named(MoreThanMostSheet.Sheet,
                p.IsFanClubPresident ? L["Fan Club President"] : L["More than most"], new Sentence(
                    L["You play {0} {1} times as often as everybody else."], Artist(p.Artist), p.TimesTheUsual)),
            MoreDoor.OwesYouOne p => About(p.ChartId, OwesYouOneSheet.Sheet, L["Owes You One"],
                chart => new Sentence(L["{0}. {1} notes, one Miss."], InANarrowPlace(chart), p.Notes)),
            MoreDoor.ThirdCabinetsTheCharm p => p.Best.Any(best => recap.ChartOn(MixEnum.Phoenix2, best.ChartId) != null)
                ? Named(ThirdCabinetSheet.Sheet, L["Third Cabinet's the Charm"],
                    new Sentence(L["{0} charts passed on XX, Phoenix and Phoenix 2."], Few(p.Charts)))
                : null,
            MoreDoor.WhosGotPlayer2 p => Named(PlayerTwoSheet.Sheet, L["Who's Got Player 2?"],
                new Sentence(L["You passed {0} co-ops on Phoenix. Phoenix 2 has {1} waiting."], p.CoOpsOnPhoenix,
                    recap.Shared.CoOps())),
            MoreDoor.AnyDayNow p => About(p.ChartId, AnyDayNowSheet.Sheet, L["Any Day Now"],
                chart => new Sentence(L["{0}. {1} plays, no Perfect Game yet."], InANarrowPlace(chart), Few(p.Plays))),
            _ => throw new ArgumentOutOfRangeException(nameof(door), door, null)
        };

        DoorOnTheWall Named(string sheet, string name, Sentence line)
        {
            return new DoorOnTheWall(door, sheet, name, [line]);
        }

        DoorOnTheWall? About(Guid chartId, string sheet, string name, Func<Chart, Sentence> line)
        {
            return recap.ChartOn(MixEnum.Phoenix2, chartId) is { } chart ? Named(sheet, name, line(chart)) : null;
        }
    }

    private static Sentence PartOf(IStringLocalizer<App> L, PartInYourLife part, Chart song)
    {
        return new Sentence(part switch
        {
            PartInYourLife.ItsComplicated => L["It's complicated with {0}."],
            PartInYourLife.TheEx => L["The ex: {0}."],
            PartInYourLife.NewCrush => L["New crush: {0}."],
            _ => L["The fling: {0}."]
        }, InANarrowPlace(song, false));
    }
}
