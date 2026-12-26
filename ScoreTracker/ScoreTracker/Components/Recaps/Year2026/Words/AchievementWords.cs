using Microsoft.Extensions.Localization;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Web.Components.Recaps.Words;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Words;

public static class AchievementWords
{
    private static readonly IReadOnlyDictionary<Type, Achievement2026> ByProof = Enum.GetValues<Achievement2026>()
        .Select(achievement => (achievement, Proof: typeof(AchievementProof).GetNestedType(achievement.ToString())))
        .Where(told => told.Proof != null).ToDictionary(told => told.Proof!, told => told.achievement);

    public static Achievement2026 Achievement(this AchievementProof proof)
    {
        return ByProof[proof.GetType()];
    }

    public static string NameOf(this IStringLocalizer<App> L, Achievement2026 achievement)
    {
        return achievement switch
        {
            Achievement2026.AndStayDown => L["And Stay Down"],
            Achievement2026.RoundEleven => L["Round Eleven"],
            Achievement2026.IllBeBack => L["I'll Be Back"],
            Achievement2026.OkayNowICanGoHome => L["Okay, Now I Can Go Home"],
            Achievement2026.TheLongWayToAMillion => L["The Long Way to a Million"],
            Achievement2026.ACoolMillion => L["A Cool Million"],
            Achievement2026.OneSingleGreat => L["One. Single. Great."],
            Achievement2026.AnyDayNow => L["Any Day Now"],
            Achievement2026.TacoCat => L["Taco Cat"],
            Achievement2026.HowLowCanYouGo => L["How Low Can You Go?"],
            Achievement2026.NoArrowLeftBehind => L["No Arrow Left Behind"],
            Achievement2026.DinnerForEight => L["Dinner for Eight"],
            Achievement2026.TheFullReportCard => L["The Full Report Card"],
            Achievement2026.TenNotesFromHome => L["Ten Notes From Home"],
            Achievement2026.HowIsThatAPass => L["How Is That a Pass?"],
            Achievement2026.WhatsEveryoneComplainingAbout => L["What's Everyone Complaining About?"],
            Achievement2026.FirstThroughTheWall => L["First Through the Wall"],
            Achievement2026.FullDiscography => L["Full Discography"],
            Achievement2026.TheWholeSongAndDance => L["The Whole Song and Dance"],
            Achievement2026.Completionist => L["Completionist"],
            Achievement2026.YouKnowPumpItUpDoesntDoLampsRight => L["You Know Pump It Up Doesn't Do Lamps, Right?"],
            Achievement2026.ClearlyHasFriends => L["Clearly Has Friends"],
            Achievement2026.FriendshipIsMagic => L["Friendship is Magic"],
            Achievement2026.TitleHunter => L["Title Hunter"],
            Achievement2026.SeriouslyLeaveSomeTitlesForTheRestOfUs => L["Seriously, Leave Some Titles for the Rest of Us"],
            Achievement2026.SpecialSnowflake => L["Special Snowflake"],
            Achievement2026.WhatAreYouDoingUpHere => L["What Are You Doing Up Here?"],
            Achievement2026.NowYouCanPlayTheGame => L["Now You Can Play the Game"],
            Achievement2026.GrandMashter => L["Grand Mashter"],
            Achievement2026.BigFeetOrInjuredBack => L["Big Feet or Injured Back?"],
            Achievement2026.HandHolders => L["Hand Holders"],
            Achievement2026.IPlayed1948D29AndAllIGotWasThisLousyBadge => L["I Played 1948 D29 and All I Got Was This Lousy Badge"],
            Achievement2026.NewShoes => L["New Shoes?"],
            Achievement2026.StairwayToHeaven => L["Stairway to Heaven"],
            Achievement2026.Twinsies => L["Twinsies"],
            Achievement2026.PerfectCouple => L["Perfect Couple"],
            Achievement2026.TechnicallyNumberOneInTheWorld => L["Technically, Number One in the World"],
            Achievement2026.TheLastStand => L["The Last Stand"],
            Achievement2026.OneSmallStep => L["One Small Step"],
            Achievement2026.FullHouse => L["Full House"],
            Achievement2026.NotOnMyWatch => L["Not on My Watch"],
            Achievement2026.JustHoldOnToAllFighters => L["Just Hold On (To All Fighters)"],
            Achievement2026.OneOfOne => L["One of One"],
            _ => throw new ArgumentOutOfRangeException(nameof(achievement), achievement, null)
        };
    }

    public static string MeaningOf(this IStringLocalizer<App> L, Achievement2026 achievement)
    {
        return achievement switch
        {
            Achievement2026.AndStayDown => L["It beat you. You came back and passed it."],
            Achievement2026.RoundEleven => L["It beat you ten times. You came back and passed it."],
            Achievement2026.IllBeBack => L["It beat you. A month later, you passed it."],
            Achievement2026.OkayNowICanGoHome => L["You finally passed it, and that was the night's last song."],
            Achievement2026.TheLongWayToAMillion => L["A Perfect Game on the fifth try or later."],
            Achievement2026.ACoolMillion => L["You got a Perfect Game."],
            Achievement2026.OneSingleGreat => L["All Perfects, except one Great."],
            Achievement2026.AnyDayNow => L["SSS+ on a chart, five plays or more, and still no Perfect Game."],
            Achievement2026.TacoCat => L["Your score reads the same backward."],
            Achievement2026.HowLowCanYouGo => L["You passed with an F."],
            Achievement2026.NoArrowLeftBehind => L["Ten Bads or more, and not one Miss."],
            Achievement2026.DinnerForEight => L["You own all eight plates."],
            Achievement2026.TheFullReportCard => L["You passed with every grade, F to SSS+."],
            Achievement2026.TenNotesFromHome => L["The bar ran out with ten notes or fewer to go."],
            Achievement2026.HowIsThatAPass => L["You passed with judgments that fail nine times in ten."],
            Achievement2026.WhatsEveryoneComplainingAbout => L["You passed first try. Hardly anyone else did."],
            Achievement2026.FirstThroughTheWall => L["Others here had failed it. You passed it first."],
            Achievement2026.FullDiscography => L["You played every song by one artist."],
            Achievement2026.TheWholeSongAndDance => L["You passed every chart of one song."],
            Achievement2026.Completionist => L["One folder, nearly done."],
            Achievement2026.YouKnowPumpItUpDoesntDoLampsRight => L["A whole folder, passed."],
            Achievement2026.ClearlyHasFriends => L["Co-op, with people, on purpose."],
            Achievement2026.FriendshipIsMagic => L["Over half the co-op charts, passed."],
            Achievement2026.TitleHunter => L["A quarter of every title in the game."],
            Achievement2026.SeriouslyLeaveSomeTitlesForTheRestOfUs => L["Over half of every title in the game."],
            Achievement2026.SpecialSnowflake => L["You hold a title almost nobody has."],
            Achievement2026.WhatAreYouDoingUpHere => L["One pass, far above all your others."],
            Achievement2026.NowYouCanPlayTheGame => L["You passed a D27."],
            Achievement2026.GrandMashter => L["S24 and up, by any means necessary."],
            Achievement2026.BigFeetOrInjuredBack => L["An SSS+ on a wall of brackets."],
            Achievement2026.HandHolders => L["You passed the Canon D co-op. Hands not verified."],
            Achievement2026.IPlayed1948D29AndAllIGotWasThisLousyBadge => L["Nobody here has passed it. You pressed start."],
            Achievement2026.NewShoes => L["Every old chart you replayed that night, you beat."],
            Achievement2026.StairwayToHeaven => L["Six songs in a row, each one level higher."],
            Achievement2026.Twinsies => L["You and your partner got the exact same score."],
            Achievement2026.PerfectCouple => L["Two Perfect Games. Same song, same second."],
            Achievement2026.TechnicallyNumberOneInTheWorld => L["First place on an official world board."],
            Achievement2026.TheLastStand => L["Your community tried it. Only you passed."],
            Achievement2026.OneSmallStep => L["The first Phoenix 2 song under your flag was yours."],
            Achievement2026.FullHouse => L["Your whole community, or everyone under your flag, played on the same day."],
            Achievement2026.NotOnMyWatch => L["Your flag's run came down to you, and you showed up."],
            Achievement2026.JustHoldOnToAllFighters => L["Your community kept a 30-day run alive, and one day it was all you."],
            Achievement2026.OneOfOne => L["Two badges that nobody else holds together."],
            _ => throw new ArgumentOutOfRangeException(nameof(achievement), achievement, null)
        };
    }

    public static Sentence StoryOf(this IStringLocalizer<App> L, Story story)
    {
        var (number, of, score) = (story.What.Number ?? 0, story.What.Of ?? 0, story.What.Score ?? 0);
        return story.Achievement switch
        {
            Achievement2026.AnyDayNow => new Sentence(L["{0} plays, best {1}."], number, score),
            Achievement2026.TenNotesFromHome => new Sentence(number == 1
                ? L["{0} note left when the bar ran out."]
                : L["{0} notes left when the bar ran out."], number),
            Achievement2026.TheLongWayToAMillion => new Sentence(L["A Perfect Game on try {0}."], number),
            Achievement2026.FirstThroughTheWall => new Sentence(L["Passed after {0} others had failed it."], number),
            Achievement2026.TechnicallyNumberOneInTheWorld => number switch
            {
                <= 1 => new Sentence(L["First in the world, alone."]),
                2 => new Sentence(L["First in the world, tied with {0} other."], 1),
                _ => new Sentence(L["First in the world, tied with {0} others."], number - 1)
            },
            Achievement2026.WhatsEveryoneComplainingAbout =>
                new Sentence(L["Passed first try. {0} of {1} others did."], number, of),
            Achievement2026.NoArrowLeftBehind => new Sentence(L["{0} Bads, not one Miss."], number),
            Achievement2026.IllBeBack => new Sentence(L["Passed {0} days later."], number),
            Achievement2026.OkayNowICanGoHome => new Sentence(number == 1
                ? L["Passed after {0} fail, then home."]
                : L["Passed after {0} fails, then home."], number),
            Achievement2026.AndStayDown or Achievement2026.RoundEleven => new Sentence(number == 1
                ? L["Passed after {0} fail."]
                : L["Passed after {0} fails."], number),
            Achievement2026.TacoCat => new Sentence(L["{0}, the same backward."], score),
            Achievement2026.ACoolMillion => new Sentence(L["A Perfect Game."]),
            Achievement2026.OneSingleGreat => new Sentence(L["One Great, the rest Perfect."]),
            Achievement2026.TheWholeSongAndDance => new Sentence(L["All {0} charts passed."], number),
            _ => throw new ArgumentOutOfRangeException(nameof(story), story.Achievement, null)
        };
    }
}
