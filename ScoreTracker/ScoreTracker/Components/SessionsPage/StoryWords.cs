using Microsoft.Extensions.Localization;
using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.Services;

namespace ScoreTracker.Web.Components.SessionsPage;

public sealed class StoryWords(IStringLocalizer<App> L, SessionsAnswers answers)
{
    private readonly SkylineWords _words = new(L, answers.Skyline);
    private readonly BuiltWords _built = new(L, answers.Skyline, answers.IsYours);
    private readonly PlayWords _plays = new(L, answers);

    private string Mix => answers.Skyline.Mix.GetName();

    public bool KnowsAllBuilders => answers.Skyline.Mix.UsesPhoenix2Pumbility();

    public string Builders => KnowsAllBuilders ? L["The sessions that built it"] : L["Sessions that added to it"];

    public string TitleOf(Story story) => story switch
    {
        TowerStory { Tower: var tower } => _words.NameOf(tower),
        NumberStory { Number.Kind: NumberKind.World } => L["Place in the world"],
        NumberStory { Number: var number } => _words.LabelOf(number),
        CardStory { Card: BuiltAfterAFail beaten } => _words.NameOf(beaten.Chart),
        CardStory { Card: BuiltStillOpen open } => _words.NameOf(open.Chart),
        CardStory { Card: var card } => On(card).Title,
        _ => throw new ArgumentOutOfRangeException(nameof(story), story, "This story has no title")
    };

    public string LeadOf(Built card) => card switch
    {
        BuiltFirst first => Sentences.Joined(new[] { LineOf(card), AfterTheFirstOneBelow(first) }.OfType<string>()),
        BuiltAfterAFail beaten => Sentences.Joined(LineOf(card), AfterTheFirstTry(beaten.Tries[0].Play.OccurredAt, beaten.Tries[^1].Play.OccurredAt)),
        BuiltStillOpen open => Sentences.Joined(LineOf(card), L["{0} tries since {1}.", Count(open.Tries.Count), DayOf(open.Tries[0].Play.OccurredAt)]),
        BuiltPastPhoenix => L["The first scores on {0} to beat what was played on Phoenix.", Mix],
        BuiltGrades => L["The grade a folder holds is the one across its passed part: 20%, 40%, 60% or 80% of all its charts. It can drop when a folder reaches the next part."],
        _ => LineOf(card)
    };

    public string LeadOf(FolderStory folder)
    {
        if (folder.Passes.Count == 0) return L["Nothing passed here yet."];
        var first = folder.Passes[0];
        return Sentences.Joined(new[]
        {
            L["{0} passed.", Counted.Place],
            Sentences.Ended(L["The first was {0}, on {1}", folder.Tower.Alone != null ? first.Chart.Song.Name : _words.NameOf(first.Chart), DayOf(first.Play.OccurredAt)], L),
            folder.TierAhead is { } tier && folder.Tower.Alone != null ? L["{0} more for {1}%.", Count(folder.ChartsFor(tier) - folder.Passes.Count), tier].Value : null
        }.OfType<string>());
    }

    public string HowMany(FolderStory folder) => _built.Of(folder.Passes.Count, folder.Size);

    public string LeadOfPumbility(SkylineNumber number, SkylineSession session)
    {
        var way = answers.Skyline.WayOf(PumbilityPool.Total);
        return Sentences.Joined(new[]
        {
            number is { By: > 0 } ? L["{0}, from {1}.", Counted.Place, BuiltWords.Whole(way.In(session)!.From!.Value)] : L["{0}.", Counted.Place],
            number.Level is { } level ? TheLevel(level, number.Value, way.Passing(level.Threshold, session) is { } reached && reached != session ? reached : null) : null,
            way.To(session).LastOrDefault(step => step.HasAdded)?.Session is { } moved && moved != session ? L["It last moved on {0}.", DayOf(moved)].Value : null
        }.OfType<string>());
    }

    public string LeadOfALevel(SkylineNumber level) => Sentences.Joined(new[]
    {
        level.IsNewWhole ? L["Past {0} for the first time.", level.Whole].Value : level.Since is { } since ? Sentences.Ended(L["Past {0} since {1}", level.Whole, DayOf(since)], L) : null,
        level.Kind == NumberKind.SinglesLevel ? L["It’s the average of the fifty best Singles passes, each counted by its level and score."]
            : _words.HasHalfDoubles ? L["It’s the average of the fifty best Half-Doubles passes, each counted by its level and score."] : L["It’s the average of the fifty best Doubles passes, each counted by its level and score."].Value
    }.OfType<string>());

    public string LeadOfAPlace(SkylineNumber place)
    {
        string board = place.Board switch
        {
            OfficialPumbilityBoardNames.Singles => L["Singles PUMBILITY"],
            OfficialPumbilityBoardNames.Doubles => L["Doubles PUMBILITY"],
            _ => L["PUMBILITY"]
        };
        return Sentences.Joined(place.BoardOf is { } day ? L["{0} on the game’s own {1} board, worked out against the board of {2}.", Counted.Place, board, BoardDayOf(day)] : L["{0} on the game’s own {1} board, worked out against the board as it stood then.", Counted.Place, board],
            L["Everybody on it moves, so a place can fall between two sessions."]);
    }

    public string NameOf(SkylineSession session) => session.Number is { } number ? L["Session {0}", number] : L["Before sessions were kept"];

    public string DayOf(RecentSessionsPage.ScoreEventRecord play, int by = 0)
    {
        var day = SessionDays.WithItsWeekday(SessionDays.DayOf(play.OccurredAt));
        return by > 0 ? L["{0}, up {1}", day, Count(by)] : day;
    }

    public string DaysOf(SkylineSession session) => _words.DaysOf(session);

    public string DaysAndBoardOf(SkylineSession session, string board) => answers.Skyline.BoardOf(session, board) is { } day ? L["{0}, board of {1}", DaysOf(session), BoardDayOf(day)] : DaysOf(session);

    public string NameOf(PassedFolder folder) => _words.NameOf(folder.Category, folder.Level);

    public string PastOf(SessionPlay play) => Sentences.Joined(new[] { _plays.PlaceInFolderOf(play), _plays.PastOf(play) }.OfType<string>());

    public string BestsOf(SessionPlay play)
    {
        if (play.By <= 0) return _plays.PastOf(play);
        var (was, now) = (Count(play.Play.PreviousBest!.Value), Count(play.Play.Score!.Value));
        return play.FirstPassedOn is { } day ? L["{0} → {1}, first passed on {2}", was, now, SessionDays.Short(day)] : L["{0} → {1}", was, now];
    }

    public string GainOf(SessionPlay play) => play.By > 0 ? $"+{Count(play.By)}" : L["Plate"];

    public string InTheFifty(SessionPlay play) => play.Detail?.PumbilityRank is { } place ? L["{0}, #{1} of the fifty", Count(play.Play.Score!.Value), place] : Count(play.Play.Score!.Value);

    public string InTheHardmodeFifty(SessionPlay play) => play.Detail?.HardmodeRank is { } place ? L["{0}, #{1} of the fifty", Count(play.Play.Score!.Value), place] : Count(play.Play.Score!.Value);

    public string PlaceOf(int place, int players) => L["Sessions: {0} of {1}", PlaceText.Ordinal(place, L), Count(players)];

    public string StandingOf(WeeklyPlace entered)
    {
        var (score, place, players) = (Count(entered.Best.Play.Score ?? entered.Board.Score), PlaceText.Ordinal(entered.Board.Place, L), Count(entered.Board.Players));
        return entered.Board.IsRunning ? L["{0}. Now {1} of {2}", score, place, players] : L["{0}. Ended {1} of {2}", score, place, players];
    }

    public string EnteredIn(WeekEntered week) => (week.Charts, week.Firsts) switch
    {
        (1, 0) => L["{0} chart", 1],
        (1, var firsts) => L["{0} chart, 1st on {1}", 1, firsts],
        (var charts, 0) => L["{0} charts", Count(charts)],
        var (charts, firsts) => L["{0} charts, 1st on {1}", Count(charts), Count(firsts)]
    };

    public string HowFar(HardmodeTitleBar bar)
    {
        var (was, isNow) = BuiltWords.InPercent(bar.OldPercent, bar.NewPercent);
        return L["{0} of {1} rating, {2}% → {3}", BuiltWords.Whole(bar.Current), BuiltWords.Whole(bar.Required), was, $"{isNow}%"];
    }

    public string OnPhoenix(SessionPlay play) => L["{0} on Phoenix", Count(play.Play.Score!.Value - play.OverPhoenix!.Value)];

    public string HeldBy(int holders) => holders == 1 ? L["{0} player here", holders] : L["{0} players here", Count(holders)];

    public string HeldBy(HeldTitle title) => title.Holders == 1 ? L["Held by {0} player here", title.Holders] : L["Held by {0} players here", Count(title.Holders)];

    public string HeadOf(HeldGrade held) => L["{0}, {1}% of it at {2}", NameOf(held.Folder), held.Tier, held.Grade.GetName()];

    public string PassedOf(BuiltTier tier) => L["{0} of {1} passed", Count(tier.Passed), Count(tier.Size)];

    public string HowLong(RungTaken rung) => rung switch
    {
        { IsStillWorkedOn: true, Days: 1 } => L["{0} day so far", 1],
        { IsStillWorkedOn: true } => L["{0} days so far", Count(rung.Days)],
        { Days: 0 } => DayOf(rung.Session),
        { Days: 1 } => L["Sessions: {0} day", 1],
        _ => L["Sessions: {0} days", Count(rung.Days)]
    };

    public string? RungsBelow(RungTaken rung) => rung.Below switch
    {
        0 => null,
        1 => L["and {0} rung below", 1].Value,
        _ => L["and {0} rungs below", Count(rung.Below)]
    };

    public string ShareOf(Ladder ladder, Rung rung, Move move)
    {
        var (was, isNow) = BuiltWords.InPercent(ladder.ShareOf(rung, move.From ?? 0), ladder.ShareOf(rung, move.To));
        return L["{0}% → {1}%, {2} of {3} rating", was, isNow, BuiltWords.Whole(move.To), Count(rung.At)];
    }

    private string LineOf(Built card) => On(card).Line is { Length: > 0 } line ? Sentences.Ended(line, L) : "";

    private CardWords On(Built card) => _built.On(card, answers.Shown!);

    private string TheLevel(Phoenix2PumbilityLevel level, double rating, SkylineSession? since)
    {
        var name = PumbilityLevelChange.LabelFor(level);
        if (level.NextThreshold is not { } threshold) return Sentences.Ended(name, L);
        var (left, next) = (BuiltWords.Left(threshold, rating), PumbilityLevelChange.LabelFor(Phoenix2PumbilityLevel.From(answers.Skyline.Mix, threshold)));
        if (!level.IsRanked) return Sentences.Ended(L["{0} to {1} (next grade)", left, next], L);
        return since != null ? L["{0} since {1}, {2} to {3}.", name, DayOf(since), left, next] : Sentences.Ended(L["{0}, {1} to {2}", name, left, next], L);
    }

    private string AfterTheFirstTry(DateTimeOffset first, DateTimeOffset last) => ((last - first).Days, IsOneDay(first, last)) switch
    {
        (0, true) => L["Same day as the first try."],
        (0, _) => L["Next day after the first try."],
        (1, _) => L["{0} day after the first try.", 1],
        (var days, _) => L["{0} days after the first try.", Count(days)]
    };

    private string? AfterTheFirstOneBelow(BuiltFirst card)
    {
        var (first, last, below) = (card.Before.Play.OccurredAt, card.Pass.Play.OccurredAt, _words.ShortNameOf(card.Before.Chart.Type.Category(), $"{(int)card.Before.Chart.Level}"));
        if (last < first) return null;
        return ((last - first).Days, IsOneDay(first, last)) switch
        {
            (0, true) => L["Same day as the first {0}.", below],
            (0, _) => L["Next day after the first {0}.", below],
            (1, _) => L["{0} day after the first {1}.", 1, below],
            (var days, _) => L["{0} days after the first {1}.", Count(days), below]
        };
    }

    private static bool IsOneDay(DateTimeOffset first, DateTimeOffset last) => SessionDays.DayOf(first) == SessionDays.DayOf(last);

    private static string DayOf(DateTimeOffset moment) => SessionDays.Short(SessionDays.DayOf(moment));

    private static string DayOf(SkylineSession session) => SessionDays.Short(session.Evenings[^1].FirstDay);

    private static string BoardDayOf(DateTimeOffset day) => SessionDays.Short(DateOnly.FromDateTime(day.UtcDateTime));

    private static string Count(int many) => many.ToString("N0");
}
