using ScoreTracker.Recaps.Contracts;

namespace ScoreTracker.Web.Components.Recaps.Parts;

public sealed record BadgePicture(string Song, double Across, double Down, double Zoom)
{
    private const double HalfTheWindowsWidth = 53;
    private const double HalfTheWindowsHeight = 29;

    public Uri Address => new($"https://piuimages.arroweclip.se/songs/{Song}.png");

    public (double Left, double Top, double Width, double Height) InItsFrame()
    {
        var (width, height) = (112 * Zoom, 63 * Zoom);
        return (60 - width * Within(Across, HalfTheWindowsWidth / width), 35 - height * Within(Down, HalfTheWindowsHeight / height), width, height);
    }

    private static double Within(double percent, double margin)
    {
        return Math.Max(margin, Math.Min(1 - margin, percent / 100));
    }
}

public static class BadgePictures
{
    private static readonly IReadOnlyDictionary<Badge2026, BadgePicture> Songs = new Dictionary<Badge2026, BadgePicture>
    {
        [Badge2026.PumpMashter] = new("Slam", 52, 54, 1.15),
        [Badge2026.LeftItOnRead] = new("VANISH", 50, 50, 1),
        [Badge2026.ItsCalledGreatForAReason] = new("Timing", 50, 46, 1),
        [Badge2026.SightreadOrSecretPractice] = new("UltimateEyes", 26, 40, 1.35),
        [Badge2026.RoughGameGoodTime] = new("MissionPossible", 80, 58, 1.35),
        [Badge2026.GoesDownSwinging] = new("KeepOn", 50, 52, 1.1),
        [Badge2026.EyesBiggerThanYourFeet] = new("LoveisaDangerZone", 52, 60, 1.2),
        [Badge2026.IfAtFirstYouDontSss] = new("ReEndofaDream", 62, 42, 1.2),
        [Badge2026.ExitStageBreak] = new("Escape", 66, 34, 1.35),
        [Badge2026.DoYouWorkHere] = new("LogIn", 52, 44, 1.05),
        [Badge2026.CantItsThursday] = new("Cycling", 66, 50, 1.2),
        [Badge2026.AWildNameAppeared] = new("SuddenAppearanceImage", 58, 40, 1.2),
        [Badge2026.JustOneCredit] = new("TakeOut", 50, 60, 1.1),
        [Badge2026.SirWereClosing] = new("Tilltheendoftime", 62, 42, 1.2),
        [Badge2026.StretchFirst] = new("Jogging", 50, 42, 1.25),
        [Badge2026.TheNationalAnthem] = new("PhoenixOpeningShortcut", 50, 40, 1.1),
        [Badge2026.BestTwoOutOfThree] = new("RepeatormentRemix", 50, 40, 1.1),
        [Badge2026.ThatOneDidntCount] = new("WhatHappened", 52, 44, 1.1),
        [Badge2026.TheUsualPlease] = new("Youagainmylove", 42, 34, 1.25),
        [Badge2026.NoSecondDates] = new("CuriosityOverdrive", 36, 42, 1.25),
        [Badge2026.ThisIsntOver] = new("Wewillmeetagain", 40, 40, 1.2),
        [Badge2026.NewSongSmell] = new("FirstLove", 32, 58, 1.25),
        [Badge2026.BanYaRaisedYouRight] = new("Nostalgia", 52, 62, 1.1),
        [Badge2026.WillDanceForTitles] = new("Hercules", 42, 44, 1.3),
        [Badge2026.MainDancer] = new("DotheDance", 50, 72, 1.35),
        [Badge2026.PlacesToBe] = new("RushHour", 50, 52, 1.15),
        [Badge2026.AreWeThereYet] = new("Extravaganza", 28, 38, 1.35),
        [Badge2026.WhatsTheOtherPadFor] = new("Solitary", 34, 52, 1.25),
        [Badge2026.IPaidForTheWholeStage] = new("Doppelgangerc", 50, 34, 1.25),
        [Badge2026.WhosGotPlayer2] = new("Dancewithme", 62, 40, 1.3),
        [Badge2026.OneFolderAtATime] = new("Cleaner", 84, 60, 1.3),
        [Badge2026.TheWholeBuffet] = new("HiggledyPiggledy", 36, 62, 1.25),
        [Badge2026.ButDoesItCount] = new("Money", 24, 52, 1.35),
        [Badge2026.PumbilityNeverHeardOfHer] = new("MyWay", 34, 46, 1.3),
        [Badge2026.BeforeItWasCool] = new("404NewEra", 50, 66, 1.25),
        [Badge2026.EasyModeIsRightThere] = new("StartOnRed", 32, 57, 1.5),
        [Badge2026.IsItMondayYet] = new("MomentDay", 50, 46, 1.15),
        [Badge2026.FanClubPresident] = new("FollowMe", 46, 34, 1.25),
        [Badge2026.EverybodysPlayerTwo] = new("WeGot2Know", 20, 42, 1.35),
        [Badge2026.JoinedAtTheBar] = new("YOUANDI", 56, 44, 1.2),
        [Badge2026.FeetFirst] = new("STEP", 30, 50, 1.25),
        [Badge2026.LookNoFeet] = new("MonkeyFingers", 70, 46, 1.25),
        [Badge2026.NoneOfTheAbove] = new("Unique", 26, 42, 1.25)
    };

    public static BadgePicture Of(Badge2026 badge)
    {
        return Songs[badge];
    }
}
