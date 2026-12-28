using System.Globalization;
using Microsoft.Extensions.Localization;
using ScoreTracker.Components;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.Services;

namespace ScoreTracker.Web.Components.SessionsPage;

public sealed class SkylineWords(IStringLocalizer L, PlayerSkyline skyline)
{
    private readonly MixEnum _mix = skyline.Mix;

    public bool HasHalfDoubles => ChartTypeCategory.Double.TypeOn(_mix) == ChartType.HalfDouble;

    public string TitleOf(SkylineSession session) => session.Number is { } number ? L["Session {0}, {1}", number, DaysOf(session)] : L["Before sessions were kept, {0}", DaysOf(session)];

    public string HeadlineOf(SkylineSession session) => session switch
    {
        { New: > 1, At: 0, Number: 1 } => L["The first {0} passes", Count(session.New)],
        { New: 1 } => L["{0} new pass", 1],
        { New: > 1 } => L["{0} new passes", Count(session.New)],
        { Better: > 0 } => BetterScores(session.Better),
        _ => Plays(session.Plays)
    };

    public string HeadlineOf(ImportRun run) => run switch
    {
        { New: 1 } => L["{0} new pass", 1],
        { New: 0, Better: > 0 } => BetterScores(run.Better),
        { HasBegunSaving: true } => L["{0} new passes", Count(run.New)],
        { Stage: ImportRunStage.Reading, Step.Page: { } page } => L["Reading page {0}", Count(page)],
        { Stage: ImportRunStage.SigningIn } => L["Signing in"],
        _ => L["Importing"]
    };

    public string NoteOn(ImportRun run) => run switch
    {
        { Hardest: { Score: { } score } hardest } => L["Hardest so far: {0}, {1}.", NameOf(hardest.Chart), Count(score)],
        { New: 0, Better: > 0 } => L["Each on a chart passed before."],
        { Stage: ImportRunStage.Reading } => L["Nothing is saved before all of it is read. Then each new score switches on here."],
        _ => L["Each new score switches on here."]
    };

    public IEnumerable<(string Words, string Many, PlayKind To)> FactsOf(SkylineSession session)
    {
        if (session.New + session.Better > 0) yield return (Plays(session.Plays, Counted.Place), Count(session.Plays), PlayKind.All);
        if (session is { New: > 0, Better: > 0 }) yield return (BetterScores(session.Better, Counted.Place), Count(session.Better), PlayKind.Upscores);
    }

    public string BarOf(SkylineSession session)
    {
        var (day, passes) = (FirstDayOf(session), Count(session.New));
        return (session.Number, session.New) switch
        {
            ({ } number, 1) => L["Session {0}, {1}: {2} new pass", number, day, passes],
            ({ } number, _) => L["Session {0}, {1}: {2} new passes", number, day, passes],
            (null, 1) => L["Before sessions were kept, {0}: {1} new pass", day, passes],
            _ => L["Before sessions were kept, {0}: {1} new passes", day, passes]
        };
    }

    public string FirstDayOf(SkylineSession session) => SessionDays.Short(session.Evenings[0].FirstDay);

    public IReadOnlyList<SkylineStreet> Streets => skyline.Streets.Select(street => new SkylineStreet(AllOf(street.Category), street.Towers.Select(Drawn).ToArray())).ToArray();

    public string LabelOf(SkylineNumber number) => number.Kind switch
    {
        NumberKind.Pumbility => L["PUMBILITY"],
        NumberKind.World => L["Sessions: World"],
        NumberKind.SinglesLevel => LevelOf(ChartTypeCategory.Single),
        _ => LevelOf(ChartTypeCategory.Double)
    };

    public string LevelOf(ChartTypeCategory type) => type == ChartTypeCategory.Single ? L["Singles level"] : HasHalfDoubles ? L["Half-Doubles level"] : L["Doubles level"];

    public string NoteOn(SkylineNumber number) => number switch
    {
        { Kind: NumberKind.Pumbility } => WayToTheNext(number),
        { Kind: NumberKind.World } => number.BoardOf is { } day ? BoardOf(number, SessionDays.Short(DateOnly.FromDateTime(day.UtcDateTime))) : BoardOf(number),
        { IsNewWhole: true } => L["Past {0}, new on {1}", number.Whole, _mix.GetName()],
        { Since: { } since } => L["Past {0} since {1}", number.Whole, SessionDays.Short(since.Evenings[^1].FirstDay)],
        _ => L["Competitive level (peers)"]
    };

    public string DaysOf(SkylineSession session)
    {
        var (first, last) = (session.Evenings[0].FirstDay, session.Evenings[^1].LastDay);
        if (IsOneDay(session)) return SessionDays.WithItsWeekday(first);
        return L["Sessions: {0} to {1}", SessionDays.SharesItsMonth(first, last) ? first.Day.ToString(CultureInfo.CurrentCulture) : SessionDays.Short(first), SessionDays.Short(last)];
    }

    public string LastDayOf(SkylineSession session) => IsOneDay(session) ? SessionDays.WithItsWeekday(session.Evenings[0].FirstDay) : SessionDays.Short(session.Evenings[^1].FirstDay);

    private static bool IsOneDay(SkylineSession session) => session.Evenings.Count == 1 || session.Evenings[0].FirstDay == session.Evenings[^1].LastDay;

    public string BetterScores(int many, string? written = null) => many == 1 ? L["{0} better score", written ?? Count(many)] : L["{0} better scores", written ?? Count(many)];

    public string Plays(int many, string? written = null) => many == 1 ? L["{0} play", written ?? Count(many)] : L["Sessions: {0} plays", written ?? Count(many)];

    private string WayToTheNext(SkylineNumber number)
    {
        if (number.Level is not { } level) return "";
        if (level.NextThreshold is not { } threshold) return PumbilityLevelChange.LabelFor(level);

        var left = Count(Math.Max(1, threshold - (int)Math.Round(number.Value, MidpointRounding.AwayFromZero)));
        var next = Domain.Models.Titles.Phoenix2.Phoenix2PumbilityLevel.From(_mix, threshold);
        if (!level.IsRanked) return L["{0} to {1} (next grade)", left, PumbilityLevelChange.LabelFor(next)];
        return L["{0}, {1} to {2}", PumbilityLevelChange.LabelFor(level), left, next.Gem == level.Gem ? $"LV.{next.Level}" : PumbilityLevelChange.LabelFor(next)];
    }

    private string BoardOf(SkylineNumber number) => number.Board switch
    {
        OfficialPumbilityBoardNames.Singles => L["Singles board"],
        OfficialPumbilityBoardNames.Doubles => L["Doubles board"],
        _ => L["PUMBILITY board"]
    };

    private string BoardOf(SkylineNumber number, string day) => number.Board switch
    {
        OfficialPumbilityBoardNames.Singles => L["Singles board, {0}", day],
        OfficialPumbilityBoardNames.Doubles => L["Doubles board, {0}", day],
        _ => L["PUMBILITY board, {0}", day]
    };

    private FolderTower Drawn(Tower tower)
    {
        var lights = tower.Passes.Select(pass => new TowerLight(pass.Session, pass.Turn) { Better = pass.Better }).ToArray();
        var drawn = new FolderTower(NameOf(tower), tower.Category.TypeOn(_mix), lights);
        if (tower.Alone is { } folder) return drawn with { Level = folder.Level };
        if (tower.Category == ChartTypeCategory.CoOp) return drawn with { Sign = AllOf(tower.Category) };
        return tower.AreTheLowOnes ? drawn with { Sign = L["to {0}", tower.Folders[^1].Level] } : drawn;
    }

    public string NameOf(Tower tower) => tower switch
    {
        { Alone: { } folder } => NameOf(folder.Category, folder.Level),
        { AreTheLowOnes: true } => UpTo(tower.Category, tower.Folders[^1].Level),
        _ => AllOf(tower.Category)
    };

    public string NameOf(ChartTypeCategory category, int level) => category switch
    {
        ChartTypeCategory.Single => L["Single {0}", level],
        ChartTypeCategory.CoOp => L["Co-op ×{0}", level],
        _ => HasHalfDoubles ? L["Half-Double {0}", level] : L["Double {0}", level]
    };

    public string ShortNameOf(ChartTypeCategory category, string levels) => category == ChartTypeCategory.CoOp ? L["Co-op ×{0}", levels] : $"{category.TypeOn(_mix).GetShortHand()}{levels}";

    public string ShortNameOf(Chart chart) => ShortNameOf(chart, $"{(int)chart.Level}");

    public string ShortNameOf(Chart like, string levels) => like.IsGhost ? $"{like.Type.GetShortHand()}{levels}" : ShortNameOf(like.Type.Category(), levels);

    public string NameOf(Chart chart) => $"{chart.Song.Name} {ShortNameOf(chart)}";

    public string Nth(int which)
    {
        var written = Count(which);
        return PlaceText.OrdinalSuffix(which) switch
        {
            "st" => L["Sessions: {0}st", written],
            "nd" => L["Sessions: {0}nd", written],
            "rd" => L["Sessions: {0}rd", written],
            _ => L["Sessions: {0}th", written]
        };
    }

    private string AllOf(ChartTypeCategory category) => category switch
    {
        ChartTypeCategory.Single => L["Singles"],
        ChartTypeCategory.CoOp => L["Recap: Co-op"],
        _ => HasHalfDoubles ? L["Sessions: Half-Doubles"] : L["Doubles"]
    };

    private string UpTo(ChartTypeCategory category, int level) => category == ChartTypeCategory.Single ? L["Singles up to {0}", level]
        : HasHalfDoubles ? L["Half-Doubles up to {0}", level] : L["Doubles up to {0}", level];

    private static string Count(int many) => many.ToString("N0");
}
