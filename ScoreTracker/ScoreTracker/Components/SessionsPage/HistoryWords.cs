using Microsoft.Extensions.Localization;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Services;

namespace ScoreTracker.Web.Components.SessionsPage;

public sealed class HistoryWords(IStringLocalizer<App> L, PlayerSkyline skyline)
{
    private const int EveningsToldOneByOne = 3;
    private const int SecondsInAnHour = 3600;

    private readonly SkylineWords _words = new(L, skyline);

    private string Mix => skyline.Mix.GetName();

    public string WhenAndWhere(SkylineSession session) => Sentences.Joined(Played(session), CameFrom(session));

    public string WhenOf(SkylineSession session) => session.Evenings is [var evening] ? L["{0}, {1}", SessionDays.WithItsWeekday(evening.FirstDay), SessionDays.TimeOf(evening.Start)] : _words.DaysOf(session);

    public string TitleOf(SkylineSession session) => session.Number is { } number ? L["Session {0}", number] : L["Before sessions"];

    public string NewOf(SkylineSession session) => session.New == 1 ? L["Sessions: {0} new (one)", session.New] : L["Sessions: {0} new", session.New.ToString("N0")];

    public string BetterOf(SkylineSession session) => session.Better == 1 ? L["Sessions: {0} better (one)", session.Better] : L["Sessions: {0} better", session.Better.ToString("N0")];

    public string PlaysOf(SkylineSession session) => _words.Plays(session.Plays);

    public string OriginOf(SkylineSession session) => session.Number == null ? Sentences.Joined(L["{0}.", Mix], L["Recorded before session capture."], LevelsOf(session))
        : Sentences.Joined(session.Told.Group.Source switch
        {
            ScoreJournalEntry.OfficialImportSource => L["{0} import.", Mix],
            ScoreJournalEntry.CsvSource => L["{0}, CSV upload.", Mix],
            ScoreJournalEntry.BackfillSource => L["{0}, backfill.", Mix],
            _ => L["{0}, play session.", Mix]
        }, LevelsOf(session));

    public string TogetherOf(SkylineSession shown) => shown.Number switch
    {
        > 2 => L["All {0} sessions together", shown.Number.Value.ToString("N0")],
        2 => L["Both sessions together"],
        _ => L["The count starts here"]
    };

    public string SinceWhen(SkylineSession shown)
    {
        var since = skyline.PlaysCountSince is { } first && first <= shown.Told.Group.End ? L["Sessions: {0}, since {1}", Mix, SessionDays.Long(SessionDays.DayOf(first))].Value : Mix;
        var loose = skyline.Sessions[0].Number == null ? skyline.Sessions[0].Told.Sums.Plays : 0;
        return loose == 0 || shown.Number == null ? since
            : Sentences.Joined(Sentences.Ended(since, L), loose == 1 ? L["With {0} play from before sessions were kept", loose] : L["With {0} plays from before sessions were kept", loose.ToString("N0")]);
    }

    public string NameOf(SumSoFar sum) => sum.Kind switch
    {
        SumKind.Arrows => L["Arrows Pressed"],
        SumKind.Perfects => L["Perfects"],
        SumKind.Time => L["Time Played"],
        SumKind.Plays => L["Sessions: Plays"],
        SumKind.Days => L["Sessions: Days played"],
        _ => L["Perfect Games"]
    };

    public string Written(SumSoFar sum, long value) => sum.Kind == SumKind.Time ? LengthOf(TimeSpan.FromSeconds(value)) : value.ToString("N0");

    public string? NewsOf(SumSoFar sum) => sum switch
    {
        { RoundNumberPassed: { } round, Kind: SumKind.Time } => L["past {0} h", (round / SecondsInAnHour).ToString("N0")].Value,
        { RoundNumberPassed: { } round } => L["Sessions: past {0} in the sums", round.ToString("N0")].Value,
        { PlaceAmongSessions: 1 } => L["the most of any session"].Value,
        { PlaceAmongSessions: { } place } => L["the {0} most", PlaceText.Ordinal(place, L)].Value,
        _ => null
    };

    private string LengthOf(TimeSpan length)
    {
        var minutes = Math.Max(1, (int)Math.Round(length.TotalMinutes, MidpointRounding.AwayFromZero));
        var (hours, left) = (minutes / 60, minutes % 60);
        if (hours == 0) return L["{0} min", left];
        return left == 0 ? L["Sessions: {0} h", hours.ToString("N0")] : L["Sessions: {0} h {1} min", hours.ToString("N0"), left];
    }

    private string Played(SkylineSession session) => session.Evenings switch
    {
        [var evening] => TimesOf(evening) is var (from, to) && from == to ? L["{0}.", from] : L["{0} to {1}, {2}.", from, to, LengthOf(evening.End - evening.Start)],
        { Count: <= EveningsToldOneByOne } => Sentences.Joined(session.Evenings.Select(OneOfSeveral)),
        _ => L["{0} evenings, {1} to {2}.", session.Evenings.Count.ToString("N0"), SessionDays.WithItsWeekday(session.Evenings[0].FirstDay), SessionDays.WithItsWeekday(session.Evenings[^1].FirstDay)]
    };

    private string OneOfSeveral(Evening evening)
    {
        var (day, plays) = (SessionDays.WithItsWeekday(evening.FirstDay), evening.Plays.ToString("N0"));
        var (from, to) = TimesOf(evening);
        return (from == to, evening.Plays) switch
        {
            (true, 1) => L["{0}, {1}, {2} play.", day, from, plays],
            (true, _) => L["{0}, {1}, {2} plays.", day, from, plays],
            (_, 1) => L["{0}, {1} to {2}, {3} play.", day, from, to, plays],
            _ => L["{0}, {1} to {2}, {3} plays.", day, from, to, plays]
        };
    }

    private static (string From, string To) TimesOf(Evening evening) => (SessionDays.TimeOf(evening.Start), SessionDays.TimeOf(evening.End));

    private string CameFrom(SkylineSession session) => (session.Told.Group.Source, session.Told.GameTag) switch
    {
        (ScoreJournalEntry.OfficialImportSource, { } card) => L["Official import from the card {0}, {1}", card, Mix],
        (ScoreJournalEntry.OfficialImportSource, _) => L["Official import, {0}", Mix],
        (ScoreJournalEntry.CsvSource, _) => L["CSV upload, {0}", Mix],
        (ScoreJournalEntry.BackfillSource, _) => L["Backfill, {0}", Mix],
        _ => L["Play session, {0}", Mix]
    };

    private string LevelsOf(SkylineSession session) => string.Join(", ", skyline.ChartsOf(session).GroupBy(chart => _words.ShortNameOf(chart, "")).OrderBy(type => type.First().Type.Category()).ThenBy(type => type.First().IsGhost).Select(type =>
    {
        var (low, high) = (type.Min(chart => (int)chart.Level), type.Max(chart => (int)chart.Level));
        return _words.ShortNameOf(type.First(), low == high ? $"{low}" : $"{low}–{high}");
    }));
}
