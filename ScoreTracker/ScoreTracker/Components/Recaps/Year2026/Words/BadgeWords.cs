using Microsoft.Extensions.Localization;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Web.Components.Recaps.Words;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Words;

public static class BadgeWords
{
    public static Sentence NameOf(this IStringLocalizer<App> L, Badge2026 badge, OpenedRecap recap)
    {
        return badge switch
        {
            Badge2026.PumpMashter => new Sentence(L["Pump Mashter"]),
            Badge2026.LeftItOnRead => new Sentence(L["Left It on Read"]),
            Badge2026.ItsCalledGreatForAReason => new Sentence(L["It's Called Great for a Reason"]),
            Badge2026.SightreadOrSecretPractice => new Sentence(L["Sightread or Secret Practice?"]),
            Badge2026.RoughGameGoodTime => new Sentence(L["Rough Game, Good Time"]),
            Badge2026.GoesDownSwinging => new Sentence(L["Goes Down Swinging"]),
            Badge2026.EyesBiggerThanYourFeet => new Sentence(L["Eyes Bigger Than Your Feet"]),
            Badge2026.IfAtFirstYouDontSss => new Sentence(L["If at First You Don't SSS"]),
            Badge2026.ExitStageBreak => new Sentence(L["Exit, Stage Break"]),
            Badge2026.DoYouWorkHere => new Sentence(L["Do You Work Here?"]),
            Badge2026.CantItsThursday => new Sentence(L["Can't, It's Thursday"]),
            Badge2026.AWildNameAppeared => new Sentence(L["A Wild {0} Appeared"], recap.Player),
            Badge2026.JustOneCredit => new Sentence(L["Just One Credit"]),
            Badge2026.SirWereClosing => new Sentence(L["Sir, We're Closing"]),
            Badge2026.StretchFirst => new Sentence(L["Stretch First"]),
            Badge2026.TheNationalAnthem => new Sentence(L["The National Anthem"]),
            Badge2026.BestTwoOutOfThree => new Sentence(L["Best Two Out of Three"]),
            Badge2026.ThatOneDidntCount => new Sentence(L["That One Didn't Count"]),
            Badge2026.TheUsualPlease => new Sentence(L["The Usual, Please"]),
            Badge2026.NoSecondDates => new Sentence(L["No Second Dates"]),
            Badge2026.ThisIsntOver => new Sentence(L["This Isn't Over"]),
            Badge2026.NewSongSmell => new Sentence(L["New Song Smell"]),
            Badge2026.BanYaRaisedYouRight => new Sentence(L["BanYa Raised You Right"]),
            Badge2026.WillDanceForTitles => new Sentence(L["Will Dance for Titles"]),
            Badge2026.MainDancer => new Sentence(L["Main Dancer"]),
            Badge2026.PlacesToBe => new Sentence(L["Places to Be"]),
            Badge2026.AreWeThereYet => new Sentence(L["Are We There Yet?"]),
            Badge2026.WhatsTheOtherPadFor => new Sentence(L["What's the Other Pad For?"]),
            Badge2026.IPaidForTheWholeStage => new Sentence(L["I Paid for the Whole Stage"]),
            Badge2026.WhosGotPlayer2 => new Sentence(L["Who's Got Player 2?"]),
            Badge2026.OneFolderAtATime => new Sentence(L["One Folder at a Time"]),
            Badge2026.TheWholeBuffet => new Sentence(L["The Whole Buffet"]),
            Badge2026.ButDoesItCount => new Sentence(L["But Does It Count?"]),
            Badge2026.PumbilityNeverHeardOfHer => new Sentence(L["PUMBILITY? Never Heard of Her"]),
            Badge2026.BeforeItWasCool => new Sentence(L["Before It Was Cool"]),
            Badge2026.EasyModeIsRightThere => new Sentence(L["Easy Mode Is Right There"]),
            Badge2026.IsItMondayYet => new Sentence(L["Is It Monday Yet?"]),
            Badge2026.FanClubPresident => new Sentence(L["Fan Club President"]),
            Badge2026.EverybodysPlayerTwo => new Sentence(L["Everybody's Player Two"]),
            Badge2026.JoinedAtTheBar => new Sentence(L["Joined at the Bar"]),
            Badge2026.FeetFirst => new Sentence(L["Feet First"]),
            Badge2026.LookNoFeet => new Sentence(L["Look, No Feet!"]),
            Badge2026.NoneOfTheAbove => new Sentence(L["None of the Above"]),
            _ => throw new ArgumentOutOfRangeException(nameof(badge), badge, null)
        };
    }

    public static string MeaningOf(this IStringLocalizer<App> L, Badge2026 badge)
    {
        return badge switch
        {
            Badge2026.PumpMashter => L["Far more Bads than other people for every Miss, on hard first passes."],
            Badge2026.LeftItOnRead => L["When a note goes wrong, it's a Miss. It scrolled by."],
            Badge2026.ItsCalledGreatForAReason => L["When a note isn't a Perfect, it's a Great."],
            Badge2026.SightreadOrSecretPractice => L["First passes on hard charts land far above other people's."],
            Badge2026.RoughGameGoodTime => L["First passes on hard charts, with the grade left for later."],
            Badge2026.GoesDownSwinging => L["Lost runs end in Goods and Bads, not Misses."],
            Badge2026.EyesBiggerThanYourFeet => L["Half of all plays end in a break."],
            Badge2026.IfAtFirstYouDontSss => L["Stops the run once the goal is gone, five times or more."],
            Badge2026.ExitStageBreak => L["A quarter of lost runs end with a walk-off."],
            Badge2026.DoYouWorkHere => L["Plays on at least half of all days."],
            Badge2026.CantItsThursday => L["Two weekdays hold two thirds of all days played."],
            Badge2026.AWildNameAppeared => L["Once a week at most, and never on schedule."],
            Badge2026.JustOneCredit => L["Half of all sessions run an hour or less."],
            Badge2026.SirWereClosing => L["Half of all sessions run three hours or longer."],
            Badge2026.StretchFirst => L["The first song sits four levels below the rest."],
            Badge2026.TheNationalAnthem => L["One song opens a fifth of all sessions."],
            Badge2026.BestTwoOutOfThree => L["After a fail, the same chart again a third of the time."],
            Badge2026.ThatOneDidntCount => L["After a pass, the same chart again one time in ten."],
            Badge2026.TheUsualPlease => L["Four plays in ten are old favorites."],
            Badge2026.NoSecondDates => L["Nine plays in ten are a first try."],
            Badge2026.ThisIsntOver => L["Goes back another day for half of the charts that won."],
            Badge2026.NewSongSmell => L["Half of all plays are songs new in Phoenix 2."],
            Badge2026.BanYaRaisedYouRight => L["One play in eight is a song from before Fiesta."],
            Badge2026.WillDanceForTitles => L["One play in ten is a chart that carries a title."],
            Badge2026.MainDancer => L["One play in five is K-Pop."],
            Badge2026.PlacesToBe => L["One play in fourteen is a Short Cut."],
            Badge2026.AreWeThereYet => L["One play in twenty is a Full Song or a Remix."],
            Badge2026.WhatsTheOtherPadFor => L["95% singles or more."],
            Badge2026.IPaidForTheWholeStage => L["80% doubles or more."],
            Badge2026.WhosGotPlayer2 => L["One play in twelve is a co-op."],
            Badge2026.OneFolderAtATime => L["A session's charts keep coming from the same folder."],
            Badge2026.TheWholeBuffet => L["Easy charts and brutal ones in the same session."],
            Badge2026.ButDoesItCount => L["95% of plays could have raised PUMBILITY."],
            Badge2026.PumbilityNeverHeardOfHer => L["Half of all plays couldn't have raised PUMBILITY."],
            Badge2026.BeforeItWasCool => L["Three charts in eight are ones the world skips."],
            Badge2026.EasyModeIsRightThere => L["One chart in ten is Hardmode."],
            Badge2026.IsItMondayYet => L["On the Weekly Charts in half of all weeks."],
            Badge2026.FanClubPresident => L["Plays one artist four times as often as everybody else."],
            Badge2026.EverybodysPlayerTwo => L["Danced with five people or more."],
            Badge2026.JoinedAtTheBar => L["One play in five is together with the same person."],
            Badge2026.FeetFirst => L["Five charts with feet and with hands, and the feet win."],
            Badge2026.LookNoFeet => L["Five charts with feet and with hands, and the hands win."],
            Badge2026.NoneOfTheAbove => L["50 plays or more, and no other badge."],
            _ => throw new ArgumentOutOfRangeException(nameof(badge), badge, null)
        };
    }

    public static string BehindTheType(this IStringLocalizer<App> L, Badge2026 badge)
    {
        return badge switch
        {
            Badge2026.PumpMashter => L["When a chart gets too fast, you stomp through it."],
            Badge2026.LeftItOnRead => L["If an arrow's gone, you let it go."],
            Badge2026.ItsCalledGreatForAReason => L["When it isn't a Perfect, it's a Great."],
            Badge2026.SightreadOrSecretPractice => L["First pass, and it's already clean."],
            Badge2026.RoughGameGoodTime => L["You take the pass today. The grade can wait."],
            Badge2026.GoesDownSwinging => L["You fight every lost run to the end."],
            Badge2026.EyesBiggerThanYourFeet => L["You aim higher than the life bar likes."],
            Badge2026.IfAtFirstYouDontSss => L["You'd rather start over than settle."],
            Badge2026.ExitStageBreak => L["You know when a run is lost, and you step off."],
            Badge2026.DoYouWorkHere => L["You're on a pad half of all days."],
            Badge2026.CantItsThursday => L["Anyone could set a clock by you."],
            Badge2026.AWildNameAppeared => L["Nobody ever knows when you'll show up."],
            Badge2026.JustOneCredit => L["In, a few songs, out."],
            Badge2026.SirWereClosing => L["You close the place."],
            Badge2026.TheNationalAnthem => L["Every session starts with the same song."],
            Badge2026.BestTwoOutOfThree => L["You lose, then pick the same chart again."],
            Badge2026.ThatOneDidntCount => L["You pass it, then play it again."],
            Badge2026.TheUsualPlease => L["You keep coming back to the same favorites."],
            Badge2026.NoSecondDates => L["You're always on to a chart you've never touched."],
            Badge2026.ThisIsntOver => L["A chart that beats you will see you again."],
            Badge2026.NewSongSmell => L["New songs first. The rest can wait."],
            Badge2026.BanYaRaisedYouRight => L["You play more of the old songs than almost anybody."],
            Badge2026.WillDanceForTitles => L["You play more title charts than almost anybody."],
            Badge2026.MainDancer => L["You play more K-Pop than almost anybody."],
            Badge2026.PlacesToBe => L["You play more Short Cuts than almost anybody."],
            Badge2026.AreWeThereYet => L["You play more Full Songs and Remixes than almost anybody."],
            Badge2026.WhatsTheOtherPadFor => L["Five panels is plenty."],
            Badge2026.IPaidForTheWholeStage => L["You paid for the whole stage, and you use it."],
            Badge2026.WhosGotPlayer2 => L["You play more co-ops than almost anybody."],
            Badge2026.OneFolderAtATime => L["You work through a folder until it's done."],
            Badge2026.TheWholeBuffet => L["Easy charts and brutal ones, all in one session."],
            Badge2026.ButDoesItCount => L["If it can't raise your PUMBILITY, you're not playing it."],
            Badge2026.PumbilityNeverHeardOfHer => L["You play what you like. PUMBILITY can wait."],
            Badge2026.BeforeItWasCool => L["You play what the rest of the world skips."],
            Badge2026.EasyModeIsRightThere => L["You play more Hardmode than almost anybody."],
            Badge2026.IsItMondayYet => L["You never let a Weekly Chart go by."],
            Badge2026.FanClubPresident => L["One artist, again and again."],
            Badge2026.EverybodysPlayerTwo => L["You rarely play alone."],
            Badge2026.JoinedAtTheBar => L["Where you play, somebody else plays too."],
            _ => throw new ArgumentOutOfRangeException(nameof(badge), badge, null)
        };
    }

    public static string BehindTheTypeOnTheCard(this IStringLocalizer<App> L, Badge2026 badge)
    {
        return badge switch
        {
            Badge2026.PumpMashter => L["Stomps through what's too fast."],
            Badge2026.LeftItOnRead => L["Lets a lost arrow go."],
            Badge2026.ItsCalledGreatForAReason => L["When it isn't a Perfect, it's a Great."],
            Badge2026.SightreadOrSecretPractice => L["First pass, and it's already clean."],
            Badge2026.RoughGameGoodTime => L["Takes the pass today. The grade can wait."],
            Badge2026.GoesDownSwinging => L["Fights every lost run to the end."],
            Badge2026.EyesBiggerThanYourFeet => L["Aims higher than the life bar likes."],
            Badge2026.IfAtFirstYouDontSss => L["Would rather start over than settle."],
            Badge2026.ExitStageBreak => L["Knows when a run is lost, and steps off."],
            Badge2026.DoYouWorkHere => L["On a pad half of all days."],
            Badge2026.CantItsThursday => L["Same days, every week."],
            Badge2026.JustOneCredit => L["In, a few songs, out."],
            Badge2026.SirWereClosing => L["Closes the place."],
            Badge2026.TheNationalAnthem => L["Every session starts with the same song."],
            Badge2026.BestTwoOutOfThree => L["Loses, then picks the same chart again."],
            Badge2026.ThatOneDidntCount => L["Passes it, then plays it again."],
            Badge2026.TheUsualPlease => L["Keeps coming back to the same favorites."],
            Badge2026.NoSecondDates => L["Always on to a new chart."],
            Badge2026.ThisIsntOver => L["A chart that wins will see them again."],
            Badge2026.NewSongSmell => L["New songs first. The rest can wait."],
            Badge2026.BanYaRaisedYouRight => L["More of the old songs than almost anybody."],
            Badge2026.WillDanceForTitles => L["More title charts than almost anybody."],
            Badge2026.MainDancer => L["More K-Pop than almost anybody."],
            Badge2026.PlacesToBe => L["More Short Cuts than almost anybody."],
            Badge2026.AreWeThereYet => L["More Full Songs and Remixes than almost anybody."],
            Badge2026.WhatsTheOtherPadFor => L["Five panels is plenty."],
            Badge2026.IPaidForTheWholeStage => L["Uses the whole stage."],
            Badge2026.WhosGotPlayer2 => L["More co-ops than almost anybody."],
            Badge2026.OneFolderAtATime => L["Works through a folder until it's done."],
            Badge2026.TheWholeBuffet => L["Easy charts and brutal ones, all in one session."],
            Badge2026.ButDoesItCount => L["Only plays what counts."],
            Badge2026.PumbilityNeverHeardOfHer => L["Plays for fun. PUMBILITY can wait."],
            Badge2026.BeforeItWasCool => L["Plays what the rest of the world skips."],
            Badge2026.EasyModeIsRightThere => L["More Hardmode than almost anybody."],
            Badge2026.IsItMondayYet => L["Never lets a Weekly Chart go by."],
            Badge2026.FanClubPresident => L["One artist, again and again."],
            Badge2026.EverybodysPlayerTwo => L["Rarely plays alone."],
            Badge2026.JoinedAtTheBar => L["Always plays with the same person."],
            _ => throw new ArgumentOutOfRangeException(nameof(badge), badge, null)
        };
    }
}
