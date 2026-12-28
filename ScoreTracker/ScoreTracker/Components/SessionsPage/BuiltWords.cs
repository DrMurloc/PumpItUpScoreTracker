using Microsoft.Extensions.Localization;
using ScoreTracker.Components;
using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Services;

namespace ScoreTracker.Web.Components.SessionsPage;

public sealed record CardWords(string Title, string Line)
{
    public string? Tag { get; init; }

    public string? Value { get; init; }

    public string? Unit { get; init; }
}

public sealed class BuiltWords(IStringLocalizer<App> L, PlayerSkyline skyline, bool isYours = false)
{
    private const int EnoughToCompare = 5;
    private const int TopPlaces = 3;
    private const string WeeklyCard = "weekly";
    private const string DailyCard = "daily";

    private readonly SkylineWords _words = new(L, skyline);

    private string Mix => skyline.Mix.GetName();

    public CardWords On(Built card, SkylineSession session) => card switch
    {
        BuiltStart start => new CardWords(L["Up to {0}", Named(start.Folder)], start.Passed == 1 ? L["{0} {1} chart passed in this session", start.Passed, Short(start.Folder)] : L["{0} {1} charts passed in this session", Count(start.Passed), Short(start.Folder)])
        {
            Value = start.FoldersBegun == 1 ? L["Sessions: {0} folder", start.FoldersBegun] : L["{0} folders", Count(start.FoldersBegun)], Unit = L["begun"]
        },
        BuiltTitle title => new CardWords(title.Rung.Title, Sentences.Joined(new[] { HowItCame(title), WhatIsNext(title) }.OfType<string>()))
        {
            Tag = L["Sessions: Completed"],
            Value = title.Before != null ? Days(title.Days) : title.InOneGo.Count > 1 ? Count(title.InOneGo.Count) : null,
            Unit = title.Before != null ? L["after {0}", ShortOf(title.Ladder.Below(title.Rung)!)] : title.InOneGo.Count > 1 ? L["rungs in one session"] : null
        },
        BuiltOtherTitles { RarestFirst: [var only] } => new CardWords(only.Title, only.Holders == 1 ? L["Held by {0} player here", only.Holders] : L["Held by {0} players here", Count(only.Holders)]) { Tag = L["Sessions: Completed"] },
        BuiltOtherTitles { RarestFirst: [var rarest, ..] titles } others => new CardWords(others.StandBesideALadder ? L["{0} more titles", Count(titles.Count)] : L["Sessions: {0} titles", Count(titles.Count)],
            rarest.Holders == 1 ? L["The rarest one is held by {0} player here", rarest.Holders] : L["The rarest one is held by {0} players here", Count(rarest.Holders)]) { Tag = L["Sessions: Completed (several)"] },
        BuiltFirst first => WithDaysBetween(first.Before.Play.OccurredAt, first.Pass.Play.OccurredAt,
            new CardWords(L["The first {0}", Named(first.Pass.Chart)], first.Pass.Play.IsReclear ? L["{0}, passed on another mix before", first.Pass.Chart.Song.Name] : first.Pass.Chart.Song.Name) { Tag = first.Pass.Play.IsReclear ? L["On {0}", Mix] : L["New hardest"] },
            L["after the first {0}", Short(first.Before.Chart)], L["as the first {0}", Short(first.Before.Chart)]),
        BuiltDebut debut => new CardWords(L["The {0} {1}", _words.Nth(debut.Place), Named(debut.Folder)], FirstOf(debut.Folder) is var one && one.Session == session.At
            ? L["The first was {0}, in this session", one.Chart.Song.Name] : L["The first was {0}, on {1}", one.Chart.Song.Name, FirstDayOf(debut.Folder)]) { Value = Of(debut.Passed, debut.Size), Unit = Passed },
        BuiltTier tier => new CardWords(tier.Tier == FolderCompletionTier.Lamp ? L["Every {0} passed", Named(tier.Folder)] : L["{0} is {1}% passed", Short(tier.Folder), tier.Tier], HowItFilled(tier))
        {
            Tag = tier.Tier == FolderCompletionTier.Lamp ? L["Folder Lamp"] : null, Value = Of(tier.Passed, tier.Size), Unit = Passed
        },
        BuiltGrades { Folders: [var one] } => new CardWords(L["{0} held at {1}", Short(one.Folder), one.Grade.GetName()], L["{0} or better across {1}% of the folder", one.Grade.GetName(), one.Tier]) { Value = Of(one.Passed, one.Size), Unit = Passed },
        BuiltGrades { Folders: var folders } => new CardWords(L["{0} folders at a better grade", Count(folders.Count)],
            folders.All(folder => folder.Tier == folders[0].Tier) ? L["The grade each one holds across {0}% of it", folders[0].Tier] : L["The grade each one holds across its passed part"]),
        BuiltAfterAFail beaten => WithDaysBetween(beaten.Tries[0].Play.OccurredAt, beaten.Tries[^1].Play.OccurredAt,
            new CardWords(beaten.Chart.Song.Name, L["{0}, passed on the {1} try", Short(beaten.Chart), _words.Nth(beaten.Tries.Count)]), L["after the first try"], L["as the first try"]),
        BuiltStillOpen open => new CardWords(open.Chart.Song.Name, L["{0}, still open", Short(open.Chart)]) { Value = L["{0} tries", Count(open.Tries.Count)], Unit = L["since {0}", DayOf(open.Tries[0])] },
        BuiltPumbilityLevel level => new CardWords(PumbilityLevelChange.LabelFor(level.To), L["PUMBILITY is {0}, {1} to {2}", Whole(level.Move.To), Left(level.To.NextThreshold!.Value, level.Move.To), ShortOf(NextOf(level.To))])
        {
            Tag = L["Level Up"], Value = level.Before == null ? Gain(level.Move.By) : Days(level.Days), Unit = level.Before == null ? null : L["after {0}", ShortOf(level.From)]
        },
        BuiltTitleInTheMaking making => new CardWords(making.Rung.Title, Sentences.Joined(new[] { RatingOf(making), L["{0} to go", Left(making.Rung.At, making.Move.To)] }.OfType<string>())) { Value = $"{InPercent(making.Was, making.Is).Is}%", Unit = L["from {0}%", InPercent(making.Was, making.Is).Was] },
        BuiltWholeLevel level => new CardWords(_words.LevelOf(level.Type), L["Past {0} for the first time on {1}", level.Level.Whole, Mix]) { Tag = L["Sessions: Past {0}", level.Level.Whole], Value = level.Level.Value.ToString("N2"), Unit = $"+{level.Level.By:N2}" },
        BuiltPastPhoenix { FurthestFirst: var past } phoenix => new CardWords(past.Count == 1 ? L["{0} score past the Phoenix best", past.Count] : L["{0} scores past the Phoenix best", Count(past.Count)],
            phoenix.PassedElsewhere > past.Count ? L["{0} of the new passes were passed on another mix before", Count(phoenix.PassedElsewhere)]
            : past.Count > 1 ? L["Furthest on {0}", _words.NameOf(past[0].Chart)] : L["{0}, by {1}", _words.NameOf(past[0].Chart), Count(past[0].OverPhoenix!.Value)]),
        BuiltBetterScores { BiggestFirst: var better } scores => new CardWords((better[0].IsABetterPlate, better.Count) switch
        {
            (true, 1) => L["{0} better plate", 1],
            (true, var many) => L["{0} better plates", Count(many)],
            (_, var many) => _words.BetterScores(many)
        }, scores.Since is not { } since ? "" : better.Count == 1 ? L["{0}, first passed on {1}", _words.NameOf(better[0].Chart), SessionDays.Short(since)] : L["On charts passed as long ago as {0}", SessionDays.Short(since)]),
        BuiltFolder folder => new CardWords((folder.New == folder.Passed, folder.New) switch
        {
            (true, 1) => L["The first {0}", Named(folder.Folder)],
            (true, var many) => L["The first {0} {1}s", Count(many), Named(folder.Folder)],
            (_, 1) => L["{0} more {1}", 1, Named(folder.Folder)],
            (_, var many) => L["{0} more {1}s", Count(many), Named(folder.Folder)]
        }, folder.New < folder.Passed ? Sentences.Joined(L["On top of {0}.", Count(folder.Passed - folder.New)], L["The first was on {0}", FirstDayOf(folder.Folder)])
            : folder.New == 1 ? FirstOf(folder.Folder).Chart.Song.Name : L["{0} and {1} more", FirstOf(folder.Folder).Chart.Song.Name, Count(folder.New - 1)]) { Value = Of(folder.Passed, folder.Size), Unit = Passed },
        BuiltScore score => new CardWords(score.Chart.Song.Name, HowItGrew(score)) { Value = $"+{Count(score.By)}", Unit = L["now {0}", Count(score.Now)] },
        BuiltWeekly weekly => new CardWords(TitleOf(weekly), SoFar(weekly)) { Value = weekly.InARow > 1 ? L["{0} weeks", Count(weekly.InARow)] : null, Unit = weekly.InARow > 1 ? L["in a row"] : null },
        BuiltDaily { Entered: var entered } daily => new CardWords(L["Daily Step"], daily.SoFar.Count > 1 ? Sentences.Joined(Sentences.Ended(ChartOf(entered), L), L["{0} so far", Count(daily.SoFar.Count)]) : ChartOf(entered))
        {
            Value = Place(entered.Board.Place), Unit = L["Sessions: of {0}", Count(entered.Board.Players)]
        },
        BuiltHardmode { Reached: { } reached } hardmode => new CardWords(reached.Title, Sentences.Joined(new[] { RatingOf(hardmode), NextOn(hardmode.Ladder, hardmode.Move.To) }.OfType<string>())) { Tag = L["Sessions: Hardmode"], Value = L["Sessions: Passed"] },
        BuiltHardmode hardmode => new CardWords(hardmode.Next.Title, Sentences.Joined(RatingOf(hardmode), L["{0} to go", Left(hardmode.Next.At, hardmode.Move.To)])) { Tag = L["Sessions: Hardmode"], Value = $"{InPercent(hardmode).Is}%", Unit = L["from {0}%", InPercent(hardmode).Was] },
        BuiltRest { Others: [BuiltAfterAFail, ..] others } => new CardWords(L["{0} more passed after a fail", Count(others.Count)], L["Each was first tried in an earlier session"]),
        BuiltRest { Others: [BuiltStillOpen, ..] others } => new CardWords(L["{0} more are still open", Count(others.Count)], L["Each was tried again"]),
        BuiltRest { Others: var others } => new CardWords(L["{0} more folders moved up", Count(others.Count)], L["How much of each is passed now"]),
        _ => throw new ArgumentOutOfRangeException(nameof(card), card, "This card has no words")
    };

    public string? SentenceOf(SkylineSession session, WhatItBuiltOn built)
    {
        var heaviestFirst = built.Cards.OrderByDescending(card => card.Weight).ToArray();
        var said = new[] { Compared(session) }.Concat(Leads(heaviestFirst)).OfType<string>().Take(2).ToArray();
        if (said.Length == 0) said = new[] { built.Effort() is { } effort ? Told(effort) : null, session.Told.Sums.Arrows > 0 ? L["{0} more arrows on the count.", Count(session.Told.Sums.Arrows)].Value : null }.OfType<string>().ToArray();
        return said.Length > 0 ? Sentences.Joined(said) : null;
    }

    public string? NewsOf(SkylineSession session, WhatItBuiltOn built)
    {
        var news = built.Cards.OrderByDescending(card => card.Weight).Where(card => card is BuiltHardmode || LeadOf(card) != null).Take(2).ToList();
        var words = news.Select(card => InShort(card, session)).ToList();
        if (skyline.WayOf(PumbilityPool.Total).In(session) is { By: > 0, From: > 0 } move && !news.Any(card => card is BuiltPumbilityLevel or BuiltTitle { Ladder.Pool: PumbilityPool.Total })) words.Insert(Math.Min(1, words.Count), L["PUMBILITY {0}", Gain(move.By)]);
        return words.Count > 0 ? string.Join(", ", words.Take(2)) : built.Effort() is { } effort ? InShort(effort) : null;
    }

    public IEnumerable<(string Words, string? Many, string Card)> WhatItWasEnteredIn(SkylineSession session)
    {
        if (skyline.Boards.WeeklyOf(session) is { Count: > 0 } weekly)
        {
            var firsts = weekly.Count(place => place.IsFirst);
            yield return ((weekly.Count, firsts) switch
            {
                (1, 1) => L["{0} Weekly Chart, 1st", Counted.Place],
                (1, _) => L["{0} Weekly Chart", Counted.Place],
                (_, 0) => L["{0} Weekly Charts", Counted.Place],
                var (all, _) when all == firsts => L["{0} Weekly Charts, 1st on all", Counted.Place],
                _ => L["{0} Weekly Charts, 1st on {1}", Counted.Place, Count(firsts)]
            }, Count(weekly.Count), WeeklyCard);
        }

        if (skyline.Boards.DailyOf(session) is { Board: var daily }) yield return (L["Daily Step, {0} of {1}", Place(daily.Place), Count(daily.Players)], null, DailyCard);
    }

    public static string? CardOf(Built card) => card switch { BuiltWeekly => WeeklyCard, BuiltDaily => DailyCard, _ => null };

    private IEnumerable<string?> Leads(IReadOnlyList<Built> cards)
    {
        var titles = cards.Sum(card => card switch { BuiltTitle title => title.Completed.Count, BuiltOtherTitles others => others.RarestFirst.Count, _ => 0 });
        var areTold = titles > 1 && cards[0] is BuiltTitle { Completed.Count: > 1 };
        if (areTold) yield return L["{0} titles, up to {1}.", Count(titles), ((BuiltTitle)cards[0]).Rung.Title];
        foreach (var card in cards.Where(card => !(areTold && card is BuiltTitle or BuiltOtherTitles)).Where(card => LeadOf(card) != null).DistinctBy(card => (object?)card.Names ?? card)) yield return LeadOf(card);
    }

    private string? LeadOf(Built card) => card switch
    {
        BuiltStart start => L["The highest is {0}.", Named(start.Folder)],
        BuiltTitle { Days: > 0 } title => title.Days == 1 ? L["{0} is complete, {1} day after {2}.", title.Rung.Title, title.Days, ShortOf(title.Ladder.Below(title.Rung)!)] : L["{0} is complete, {1} days after {2}.", title.Rung.Title, Count(title.Days), ShortOf(title.Ladder.Below(title.Rung)!)],
        BuiltTitle title => L["{0} is complete.", title.Rung.Title],
        BuiltOtherTitles { RarestFirst: [var only] } => L["{0} is complete.", only.Title],
        BuiltOtherTitles { RarestFirst: [var rarest, _] } => L["{0} is complete, and {1} more title.", rarest.Title, 1],
        BuiltOtherTitles { RarestFirst: [var rarest, ..] titles } => L["{0} is complete, and {1} more titles.", rarest.Title, Count(titles.Count - 1)],
        BuiltFirst first => L["The first {0} on {1}, {2}.", Named(first.Pass.Chart), Mix, first.Pass.Chart.Song.Name],
        BuiltDebut debut => NthOf(debut.Folder, debut.Place),
        BuiltTier { Tier: FolderCompletionTier.Lamp } tier => L["Every {0} is passed.", Named(tier.Folder)],
        BuiltTier tier => Sentences.Ended(L["{0} is {1}% passed", Short(tier.Folder), tier.Tier], L),
        BuiltGrades { Folders: [var held, ..] } => L["{0} is held at {1}.", Short(held.Folder), held.Grade.GetName()],
        BuiltAfterAFail beaten => AfterTheFirstTry(beaten),
        BuiltPumbilityLevel { Days: > 0 } level => level.Days == 1 ? L["{0}, {1} day after {2}.", PumbilityLevelChange.LabelFor(level.To), level.Days, ShortOf(level.From)] : L["{0}, {1} days after {2}.", PumbilityLevelChange.LabelFor(level.To), Count(level.Days), ShortOf(level.From)],
        BuiltPumbilityLevel level => Sentences.Ended(PumbilityLevelChange.LabelFor(level.To), L),
        BuiltTitleInTheMaking making => L["{0} is {1} away.", making.Rung.Title, Left(making.Rung.At, making.Move.To)],
        BuiltWholeLevel { Type: ChartTypeCategory.Single } level => L["The Singles level is past {0}.", level.Level.Whole],
        BuiltWholeLevel level => _words.HasHalfDoubles ? L["The Half-Doubles level is past {0}.", level.Level.Whole] : L["The Doubles level is past {0}.", level.Level.Whole],
        BuiltPastPhoenix { FurthestFirst: [var furthest, ..] } => L["{0} is {1} past the Phoenix best.", _words.NameOf(furthest.Chart), Count(furthest.OverPhoenix!.Value)],
        BuiltBetterScores { BiggestFirst: [{ By: > 0 } biggest, ..] } => L["{0} is up {1}.", _words.NameOf(biggest.Chart), Count(biggest.By)],
        BuiltBetterScores { BiggestFirst: [{ IsABetterPlate: true } plate, ..] } => L["A better plate on {0}.", _words.NameOf(plate.Chart)],
        BuiltFolder { New: var added, Passed: var passed } folder when added < passed => NthOf(folder.Folder, passed),
        BuiltScore score => L["{0} is up {1}.", _words.NameOf(score.Chart), Count(score.By)],
        BuiltWeekly { BestFirst: [var only] } => L["{0} on the weekly {1}.", Place(only.Place), Short(only.Chart)],
        BuiltWeekly { Firsts: 1 } => Sentences.Ended(L["{0} on a Weekly Chart", Place(1)], L),
        BuiltWeekly { Firsts: > 1 } weekly => Sentences.Ended(weekly.Firsts == weekly.BestFirst.Count ? TitleOf(weekly) : L["1st on {0} Weekly Charts", Count(weekly.Firsts)], L),
        BuiltDaily { Entered: { IsFirstOfSeveral: true } first } => L["{0} of {1} on the Daily Step, {2}.", Place(1), Count(first.Board.Players), first.Chart.Song.Name],
        BuiltHardmode { Reached: { } reached } => L["{0} is complete in Hardmode.", reached.Title],
        _ => null
    };

    private string InShort(Built card, SkylineSession session) => card switch
    {
        BuiltAfterAFail beaten => L["{0}, try {1}", _words.NameOf(beaten.Chart), beaten.Tries.Count],
        BuiltTitleInTheMaking making => $"{making.Rung.Title} {InPercent(making.Was, making.Is).Is}%",
        BuiltScore score => $"{_words.NameOf(score.Chart)} +{Count(score.By)}",
        BuiltHardmode hardmode => L["Hardmode {0}", Gain(hardmode.Move.By)],
        BuiltWeekly { BestFirst.Count: > 1, Firsts: 1 } => L["{0} on a Weekly Chart", Place(1)],
        BuiltWeekly { BestFirst.Count: > 1 } weekly => L["1st on {0} Weekly Charts", Count(weekly.Firsts)],
        _ => On(card, session).Title
    };

    private string InShort(Effort effort) => effort.Kind switch
    {
        EffortKind.NewPass => _words.NameOf(effort.Chart),
        EffortKind.OnceMore => L["{0} again", _words.NameOf(effort.Chart)],
        _ => effort.Tries > 1 ? L["{0}, try {1}", _words.NameOf(effort.Chart), effort.Tries] : L["{0}, first try", _words.NameOf(effort.Chart)]
    };

    private string Told(Effort effort)
    {
        var chart = _words.NameOf(effort.Chart);
        return effort switch
        {
            { Kind: EffortKind.FurtherThanEver } => Sentences.Joined(new[]
            {
                effort.Far >= 100 ? L["{0} got to the end, further than ever.", chart] : L["{0} got {1}% in, further than ever.", chart, effort.Far], effort.FarBefore > 0 ? L["It was {0}%.", effort.FarBefore].Value : null
            }.OfType<string>()),
            { Kind: EffortKind.AnotherTry, Tries: 1, Far: 0 } => L["A first try on {0}.", chart],
            { Kind: EffortKind.AnotherTry, Tries: 1, Far: >= 100 } => L["A first try on {0}, to the end.", chart],
            { Kind: EffortKind.AnotherTry, Tries: 1 } => L["A first try on {0}, {1}% in.", chart, effort.Far],
            { Kind: EffortKind.AnotherTry, Far: 0 } => L["Try {0} on {1}.", effort.Tries, chart],
            { Kind: EffortKind.AnotherTry, Far: >= 100 } => L["Try {0} on {1}, to the end.", effort.Tries, chart],
            { Kind: EffortKind.AnotherTry } => L["Try {0} on {1}, {2}% in.", effort.Tries, chart, effort.Far],
            { Kind: EffortKind.NewPass } => NthOf(skyline.Folders[(effort.Chart.Type.Category(), effort.Chart.Level)], effort.PlaceInFolder),
            { UnderTheBest: 0 } => L["{0} once more.", chart],
            _ => isYours ? L["{0} once more, {1} under your best.", chart, Count(effort.UnderTheBest)] : L["{0} once more, {1} under the best.", chart, Count(effort.UnderTheBest)]
        };
    }

    private string? Compared(SkylineSession session)
    {
        if (session.At == 0) return L["This is where it starts."];
        var kept = skyline.Sessions.Take(session.At + 1).Where(each => each.Number != null).ToArray();
        if (session.New == 0 || kept.Length < EnoughToCompare) return null;
        var (place, isShared) = (kept.Count(each => each.New > session.New) + 1, kept.Count(each => each.New == session.New) > 1);
        return (place, isShared) switch
        {
            (1, true) => L["No session so far has more."],
            (1, _) => L["The most of any session so far."],
            ( <= TopPlaces, false) => L["The {0} most of any session so far.", PlaceText.Ordinal(place, L)],
            _ => null
        };
    }

    private string AfterTheFirstTry(BuiltAfterAFail card)
    {
        var (name, first, last) = (_words.NameOf(card.Chart), card.Tries[0].Play.OccurredAt, card.Tries[^1].Play.OccurredAt);
        return ((last - first).Days, SessionDays.DayOf(first) == SessionDays.DayOf(last)) switch
        {
            (0, true) => L["{0} passed the same day as the first try.", name],
            (0, _) => L["{0} passed the day after the first try.", name],
            (1, _) => L["{0} passed {1} day after the first try.", name, 1],
            (var days, _) => L["{0} passed {1} days after the first try.", name, Count(days)]
        };
    }

    private CardWords WithDaysBetween(DateTimeOffset first, DateTimeOffset last, CardWords words, string after, string sameDay) => ((last - first).Days, SessionDays.DayOf(first) == SessionDays.DayOf(last)) switch
    {
        (0, true) => words with { Value = L["Same day"], Unit = sameDay },
        (0, _) => words with { Value = L["Next day"], Unit = after },
        (var days, _) => words with { Value = Days(days), Unit = after }
    };

    private string? HowItCame(BuiltTitle title)
    {
        if (title.Before is { } before)
        {
            if (title.Ladder.Pool == null) return null;
            var (sessions, since) = (title.Steps.Count(step => step.HasAdded), SessionDays.Short(before.Evenings[^1].FirstDay));
            return sessions == 1 ? L["{0} session added to it since {1}.", sessions, since] : L["{0} sessions added to it since {1}.", Count(sessions), since];
        }

        return title.InOneGo.Count > 1 ? L["From {0} up.", Plain(title.InOneGo[0].Title)] : title.Ladder.Below(title.Rung) == null ? L["The first rung of this ladder."] : null;
    }

    private string TitleOf(BuiltWeekly weekly) => (weekly.BestFirst.Count, weekly.Firsts) switch
    {
        (1, _) => L["{0} on a Weekly Chart", Place(weekly.BestFirst[0].Place)],
        (var all, 0) => L["{0} Weekly Charts", Count(all)],
        var (all, firsts) => firsts == all ? L["1st on all {0} Weekly Charts", Count(all)] : L["1st on {0} of {1} Weekly Charts", Count(firsts), Count(all)]
    };

    private string SoFar(BuiltWeekly weekly) => weekly switch
    {
        { FirstsSoFar: > 0 } when weekly.SoFar > weekly.BestFirst.Count => L["{0} so far, 1st on {1}", Count(weekly.SoFar), Count(weekly.FirstsSoFar)],
        _ when weekly.SoFar > weekly.BestFirst.Count => L["{0} so far", Count(weekly.SoFar)],
        { BestFirst.Count: 1 } => L["The first one entered so far"],
        { Firsts: > 0 } => L["The first ones entered so far"],
        _ => L["Best was {0}", Place(weekly.BestFirst[0].Place)]
    };

    private string ChartOf(DailyPlace entered) => entered.Board.IsLimbo ? L["{0}, where the lowest pass won", _words.NameOf(entered.Chart)] : _words.NameOf(entered.Chart);

    private string RatingOf(BuiltHardmode hardmode) => L["{0} rating, {1}.", Whole(hardmode.Move.To), Gain(hardmode.Move.By)];

    private static (string Was, string Is) InPercent(BuiltHardmode hardmode) => InPercent(hardmode.Ladder.ShareOf(hardmode.Next, hardmode.Move.From ?? 0), hardmode.Ladder.ShareOf(hardmode.Next, hardmode.Move.To));

    private string Place(int place) => PlaceText.Ordinal(place, L);

    private string? WhatIsNext(BuiltTitle title) => title.Ladder.Pool == null && title.Rating <= title.Rung.At ? null : NextOn(title.Ladder, title.Rating) ?? PoolIs(title.Ladder.Pool, title.Rating);

    private string? NextOn(Ladder ladder, double rating)
    {
        if (ladder.Above(rating) is not { } next) return null;
        var (percent, left) = ((int)Math.Round(100 * ladder.ShareOf(next, rating), MidpointRounding.AwayFromZero), Left(next.At, rating));
        return percent > 0 ? L["Next, {0}: {1}%, {2} to go", Plain(next.Title), percent, left] : L["Next, {0}: {1} to go", Plain(next.Title), left];
    }

    private string? PoolIs(PumbilityPool? pool, double rating) => pool switch
    {
        PumbilityPool.Singles => L["Singles PUMBILITY is {0}", Whole(rating)],
        PumbilityPool.Doubles => L["Doubles PUMBILITY is {0}", Whole(rating)],
        PumbilityPool.Total => L["PUMBILITY is {0}", Whole(rating)],
        _ => null
    };

    private string? RatingOf(BuiltTitleInTheMaking making) => making.Ladder.Pool switch
    {
        PumbilityPool.Singles => L["Singles PUMBILITY is {0}, {1}.", Whole(making.Move.To), Gain(making.Move.By)],
        PumbilityPool.Doubles => L["Doubles PUMBILITY is {0}, {1}.", Whole(making.Move.To), Gain(making.Move.By)],
        _ => null
    };

    private string HowItFilled(BuiltTier tier)
    {
        var before = tier.Passed - tier.New;
        if (before > 0) return Sentences.Joined(L["{0} more on top of {1}.", Count(tier.New), Count(before)], L["The first was on {0}", FirstDayOf(tier.Folder)]);
        return tier.New > 1 ? L["All {0} in this session", Count(tier.New)] : L["{0} in this session", tier.New];
    }

    private string HowItGrew(BuiltScore score)
    {
        var (first, times, progress) = (Count(score.FirstPass.Play.Score!.Value), score.Steps.Count - 1, GradeProgress.Of(score.Now, skyline.Mix));
        var grew = times > 1 ? L["{0}, first passed with {1}, better {2} times since", Short(score.Chart), first, times] : L["{0}, first passed with {1}", Short(score.Chart), first];
        return progress.NextGrade is { } next ? Sentences.Joined(Sentences.Ended(grew, L), L["{0} to {1} (next grade)", Count(progress.PointsToNext), next.GetName()]) : grew;
    }

    private string NthOf(PassedFolder folder, int place) => place == 1 ? L["The first {0} on {1}, {2}.", Named(folder), Mix, folder.Passes[0].Chart.Song.Name]
        : L["The {0} {1} on {2}, {3}.", _words.Nth(place), Named(folder), Mix, folder.Passes[place - 1].Chart.Song.Name];

    private string Days(int days) => days switch
    {
        0 => L["Same day"],
        1 => L["Sessions: {0} day", days],
        _ => L["Sessions: {0} days", Count(days)]
    };

    private string Passed => L["Sessions: passed (charts)"];

    public string Of(int passed, int size) => L["Sessions: {0} of {1} charts", Count(passed), Count(size)];

    public static (string Was, string Is) InPercent(double was, double isNow)
    {
        var decimals = Math.Round(100 * was, MidpointRounding.AwayFromZero) == Math.Round(100 * isNow, MidpointRounding.AwayFromZero) ? "N1" : "N0";
        return ((100 * was).ToString(decimals), (100 * isNow).ToString(decimals));
    }

    private Phoenix2PumbilityLevel NextOf(Phoenix2PumbilityLevel level) => Phoenix2PumbilityLevel.From(skyline.Mix, level.NextThreshold!.Value);

    private static string ShortOf(Phoenix2PumbilityLevel level) => level.Level is { } which ? $"LV.{which}" : PumbilityLevelChange.LabelFor(level);

    public static string ShortOf(Rung rung) => Plain(rung.Title) is var name && name.LastIndexOf("LV.", StringComparison.OrdinalIgnoreCase) is >= 0 and var at ? name[at..] : name;

    public static string Plain(string title) => title[(title.IndexOf(']') + 1)..].TrimStart();

    private string Named(PassedFolder folder) => _words.NameOf(folder.Category, folder.Level);

    private string Named(Chart chart) => _words.NameOf(chart.Type.Category(), chart.Level);

    private string Short(PassedFolder folder) => _words.ShortNameOf(folder.Category, $"{folder.Level}");

    private string Short(Chart chart) => _words.ShortNameOf(chart.Type.Category(), $"{(int)chart.Level}");

    private static Pass FirstOf(PassedFolder folder) => folder.Passes[0];

    private static string FirstDayOf(PassedFolder folder) => SessionDays.Short(SessionDays.DayOf(FirstOf(folder).Play.OccurredAt));

    private static string DayOf(KeptPlay kept) => SessionDays.Short(SessionDays.DayOf(kept.Play.OccurredAt));

    public static string Left(int line, double rating) => Count(Math.Max(1, line - (int)Math.Round(rating, MidpointRounding.AwayFromZero)));

    public static string Whole(double rating) => rating.ToString("N0");

    public static string Gain(double by) => $"+{PumbilityFormat.Gain(by)}";

    private static string Count(int many) => many.ToString("N0");
}
