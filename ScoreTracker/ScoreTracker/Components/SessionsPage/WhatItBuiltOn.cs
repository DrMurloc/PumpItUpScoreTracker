using ScoreTracker.Components;
using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.Services;

namespace ScoreTracker.Web.Components.SessionsPage;

public sealed class WhatItBuiltOn
{
    private const int TheFirstOnes = 3;
    private const int TriesToStandOpen = 3;
    private const int MostScoresThatWeigh = 12;
    private const int MostFoldersThatWeigh = 9;
    private const int MostThatTriesWeigh = 180;
    private const int LeastUnderAFirstPass = 2_000;
    private const int OnThePodium = 3;
    private const double AHair = .005;
    private const double EnoughToLead = 410;
    private const double EnoughToLeadWhenEntered = 890;

    private static readonly ChartTypeCategory[] Types = [ChartTypeCategory.Single, ChartTypeCategory.Double];
    private static readonly string[] BigTitles = ["BREAKER", "MASTER", "EXPERT"];

    private readonly PlayerSkyline _skyline;
    private readonly SkylineSession _session;
    private readonly IReadOnlyList<SessionPlay> _plays;
    private readonly IReadOnlyList<PassedFolder> _folders;
    private readonly IReadOnlyList<Pass> _newPasses;

    public WhatItBuiltOn(PlayerSkyline skyline, SkylineSession session, SessionPlays plays)
    {
        (_skyline, _session) = (skyline, session);
        _plays = plays.Of(PlayKind.All).OrderBy(play => play.Play.OccurredAt).ToArray();
        _folders = skyline.Folders.OrderBy(folder => folder.Key).Select(folder => folder.Value).ToArray();
        _newPasses = _folders.SelectMany(folder => folder.Passes).Where(pass => pass.Session == session.At)
            .OrderBy(pass => pass.Chart.Type == ChartType.CoOp).ThenByDescending(pass => (int)pass.Chart.Level).ThenByDescending(pass => pass.Chart.Type.Category()).ToArray();
        Cards = InTheirOrder();
    }

    public IReadOnlyList<Built> Cards { get; }

    public IEnumerable<BuiltTier> TiersReached => Cards.SelectMany(card => card is BuiltRest rest ? rest.Others : [card]).OfType<BuiltTier>();

    public Effort? Effort()
    {
        var open = StillUnpassed().Select(chart =>
        {
            var fails = PlaysUpTo(chart).Where(play => play.Play.IsBroken || play.Play.IsStageBroken).ToArray();
            var (now, before) = (fails.Where(play => play.At == _session.At).Max(FarIn), fails.Where(play => play.At != _session.At).Select(FarIn).DefaultIfEmpty().Max());
            return new Effort(fails.Any(play => play.At != _session.At) && now > before ? EffortKind.FurtherThanEver : EffortKind.AnotherTry, chart) { Tries = fails.Length, Far = now, FarBefore = before };
        }).OrderBy(effort => effort.Kind).ThenByDescending(effort => (int)effort.Chart.Level).ThenByDescending(effort => effort.Far).FirstOrDefault();
        if (open != null) return open;

        if (_newPasses.FirstOrDefault() is { } pass) return new Effort(EffortKind.NewPass, pass.Chart) { PlaceInFolder = FolderOf(pass.Chart).Passes.ToList().IndexOf(pass) + 1 };
        return _plays.Where(play => play is { IsBroken: false, Play.Score: not null } && !play.Is(PlayKind.NewPasses)).OrderByDescending(play => (int)play.Chart.Level).ThenByDescending(play => play.Play.Score)
            .Select(play => new Effort(EffortKind.OnceMore, play.Chart) { UnderTheBest = (PlaysUpTo(play.Chart).Where(kept => !kept.Play.IsBroken).Max(kept => kept.Play.Score) ?? 0) - play.Play.Score!.Value }).FirstOrDefault();
    }

    private bool IsTheFirst => _session.At == 0;

    private IReadOnlyList<Built> InTheirOrder()
    {
        var firsts = Firsts().ToArray();
        Built[] moved =
        [
            .. Start(), .. Titles(), .. OtherTitles(), .. firsts, .. Debuts(firsts), .. Tiers(), .. Grades(), .. AfterAFail(), .. PumbilityLevels(), .. TitlesInTheMaking(), .. WholeLevels(), .. StillOpen(), .. PastPhoenix(), .. BetterScores(),
            .. WeeklyCharts(), .. Hardmode(), .. DailyStep()
        ];
        var cards = AFewOfEachKind(WithAPast(moved)).OrderByDescending(card => card.Weight).ToArray();
        var first = cards.FirstOrDefault(card => card.HasPast && card.Weight > (PlaceAmongEntered(card) == null ? EnoughToLead : EnoughToLeadWhenEntered)) ?? cards.FirstOrDefault(card => card.HasPast) ?? cards.FirstOrDefault();
        return cards.OrderByDescending(card => ReferenceEquals(card, first)).ThenBy(card => PlaceAmongEntered(card) ?? int.MaxValue).ToArray();
    }

    private static int? PlaceAmongEntered(Built card) => card switch { BuiltWeekly => 0, BuiltHardmode => 1, BuiltDaily => 2, _ => null };

    private static IEnumerable<Built> AFewOfEachKind(IEnumerable<Built> cards) => cards.OrderByDescending(card => card.Weight).GroupBy(card => card.GetType()).SelectMany(kind => kind.First() switch
    {
        BuiltTier => AndTheRest(kind, 3, 759),
        BuiltAfterAFail => AndTheRest(kind, 3, 498),
        BuiltStillOpen => AndTheRest(kind, 2, 401),
        BuiltDebut => kind.Take(2),
        _ => kind
    });

    private static IEnumerable<Built> AndTheRest(IEnumerable<Built> kind, int most, double weight)
    {
        var all = kind.ToArray();
        return all.Length <= most + 1 ? all : all.Take(most).Append(new BuiltRest(weight, all[most..]));
    }

    private IEnumerable<Built> WithAPast(IReadOnlyList<Built> moved)
    {
        if (IsTheFirst) return moved;
        IReadOnlyList<Built> all = [.. moved, .. HasNoPast(moved) ? QuietFolder() : []];
        return HasNoPast(all) && QuietScore() is { } score ? all.Where(card => card is not BuiltBetterScores { BiggestFirst.Count: 1 }).Append(score) : all;
    }

    private static bool HasNoPast(IEnumerable<Built> cards) => !cards.Any(card => card.HasPast && card is not (BuiltStillOpen or BuiltWeekly or BuiltHardmode));

    private IEnumerable<Built> Start()
    {
        if (!IsTheFirst || _newPasses.Count == 0) yield break;
        var folder = FolderOf(_newPasses[0].Chart);
        yield return new BuiltStart(995, folder, folder.Passes.Count(IsNew), _newPasses.Select(pass => FolderOf(pass.Chart)).Distinct().Count(),
            folder.Passes.Where(IsNew).Concat(_newPasses.Where(pass => FolderOf(pass.Chart) != folder)).Take(TheFirstOnes).ToArray());
    }

    private IEnumerable<Built> Titles() => from ladder in _skyline.Ladders.Where(HasRungs) let completed = ladder.CompletedIn(_session) where completed.Count > 0 select TitleOf(ladder, completed);

    private static bool HasRungs(Ladder ladder) => ladder.Rungs.Count > 1;

    private BuiltTitle TitleOf(Ladder ladder, IReadOnlyList<Rung> completed)
    {
        var (top, move) = (completed[^1], ladder.Way.In(_session));
        var inOneGo = ladder.Rungs.Where(rung => rung.At <= top.At && (completed.Contains(rung) || rung.At > (move?.From ?? 0))).ToArray();
        var before = Earlier(ladder.Reaching(ladder.Below(top), _session));
        var start = before ?? Earlier(ladder.Reaching(ladder.Below(inOneGo[0]), _session));
        var rating = Math.Max(top.At, move?.To ?? 0);
        var steps = ladder.Way.To(_session, start);
        return new BuiltTitle(ladder.Pool == PumbilityPool.Total ? 960 : 900, ladder, top, rating, inOneGo, completed, before, before == null ? 0 : _session.DaysAfter(before), steps.Count > 0 ? steps : [new WayStep(_session, 0, rating)]);
    }

    private IEnumerable<Built> OtherTitles()
    {
        var onLadders = _skyline.Ladders.Where(HasRungs).SelectMany(ladder => ladder.CompletedIn(_session)).Select(rung => rung.Title).ToArray();
        var titles = _skyline.TitlesOf(_session).Except(onLadders).ToArray();
        if (titles.Length == 0) yield break;
        yield return new BuiltOtherTitles(titles.Any(title => BigTitles.Any(title.Contains)) ? 780 : 600, titles.Select(title => new HeldTitle(title, Math.Max(1, _skyline.TitleHolders.GetValueOrDefault(title)))).OrderBy(title => title.Holders).ToArray(),
            onLadders.Length > 0);
    }

    private IEnumerable<BuiltFirst> Firsts()
    {
        foreach (var type in Types)
            if (HardestPassed(type, _session.At - 1) is { } was && HardestPassed(type, _session.At) is { } now && now.Level > was.Level)
                yield return new BuiltFirst(now.Passes[0].Play.IsReclear ? 890 : 950, now.Passes[0], was.Passes[0]);
    }

    private IEnumerable<Built> Debuts(IReadOnlyCollection<BuiltFirst> firsts) => IsTheFirst ? [] :
        from folder in _folders
        where firsts.All(first => FolderOf(first.Pass.Chart) != folder)
        let place = folder.Passes.Take(TheFirstOnes).ToList().FindLastIndex(pass => IsNew(pass) && pass.Debut != null) + 1
        where place > 1
        select new BuiltDebut(HardestPassed(folder.Category, _session.At)?.Level == folder.Level && folder.Category != ChartTypeCategory.CoOp ? 870 : 690 + folder.Level, folder, place, PassedIn(folder), _skyline.SizeOf(folder));

    private IEnumerable<Built> Tiers() => FoldersMoved(_session).Where(moved => moved.Detail.TierMoved && moved.Folder.Passes.Any(IsNew)).Select(moved =>
        new BuiltTier(moved.Detail.IsLamp ? 990 : 760 + moved.Detail.Tier, moved.Folder, moved.Detail.Tier, moved.Folder.Passes.Count(IsNew), PassedIn(moved.Folder), _skyline.SizeOf(moved.Folder), WayOf(moved.Folder)));

    private IEnumerable<Built> Grades()
    {
        var folders = FoldersMoved(_session).Where(moved => moved.Detail is { TierMoved: false, GradeMoved: true })
            .Select(moved => new HeldGrade(moved.Folder, moved.Detail.Tier, PassedIn(moved.Folder), _skyline.SizeOf(moved.Folder), GradesOf(moved.Folder)))
            .OrderByDescending(held => held.Tier).ThenByDescending(held => held.Folder.Level).ToArray();
        if (folders.Length > 0) yield return new BuiltGrades(430 + 8 * Math.Min(MostFoldersThatWeigh, folders.Length), folders);
    }

    private IReadOnlyList<(SkylineSession Session, PhoenixLetterGrade Grade)> GradesOf(PassedFolder folder)
    {
        var path = new List<(SkylineSession Session, PhoenixLetterGrade Grade)>();
        foreach (var session in _skyline.Sessions.Take(_session.At + 1))
        foreach (var (_, detail) in FoldersMoved(session).Where(moved => moved.Folder == folder))
        {
            if (detail.TierMoved) path.Clear();
            if (detail.Grade is { } grade) path.Add((session, grade));
        }

        return path;
    }

    private IEnumerable<(PassedFolder Folder, FolderProgressDetail Detail)> FoldersMoved(SkylineSession session) =>
        from milestone in SessionMilestones.Collapse(_skyline.MilestonesOf(session).Where(each => each.Kind == MilestoneKind.FolderProgress))
        let detail = FolderProgressDetail.TryParse(milestone.Detail)
        where detail != null
        let folder = _folders.FirstOrDefault(folder => $"{folder.Category.TypeOn(_skyline.Mix).GetShortHand()}{folder.Level}" == detail.Folder && PassedIn(folder) > 0)
        where folder != null
        orderby folder.Category, folder.Level
        select (folder, detail);

    private IEnumerable<Built> AfterAFail() =>
        from pass in _newPasses.OrderBy(pass => pass.Turn)
        let tries = _skyline.TriesToPass(pass.Chart)
        where tries.Any(play => play.At != _session.At && IsAFail(play.Play))
        select new BuiltAfterAFail(500 + Math.Min(MostThatTriesWeigh, 12 * tries.Count + (tries[^1].Play.OccurredAt - tries[0].Play.OccurredAt).Days + pass.Chart.Level), pass.Chart, tries);

    private IEnumerable<Built> StillOpen() =>
        from chart in StillUnpassed()
        let tries = PlaysUpTo(chart)
        where tries.Count >= TriesToStandOpen && tries[0].At != _session.At
        select new BuiltStillOpen(402 + tries.Count / 10d, chart, tries);

    private IEnumerable<Built> PumbilityLevels()
    {
        var way = _skyline.WayOf(PumbilityPool.Total);
        if (PumbilityLevelChange.TryFrom(_skyline.Mix, SessionMilestones.Collapse(_skyline.MilestonesOf(_session))) is not { From.IsRanked: true, To: { IsCapstone: false, Gem: { } gem } to } change) yield break;
        var before = Earlier(way.Passing(change.From.Threshold, _session));
        var start = way.Passing(Phoenix2PumbilityLevel.LevelsOf(_skyline.Mix, gem)[0].Threshold, _session);
        yield return new BuiltPumbilityLevel(860, change.From, to, way.In(_session)!, before, before == null ? 0 : _session.DaysAfter(before), way.To(_session, start));
    }

    private IEnumerable<Built> TitlesInTheMaking()
    {
        foreach (var ladder in _skyline.Ladders.Where(ladder => ladder.Pool != PumbilityPool.Total && ladder.CompletedIn(_session).Count == 0 && HasAStreet(ladder)))
        {
            if (ladder.Way.In(_session) is not { By: >= 1 } move || ladder.Above(move.To) is not { } rung) continue;
            var (was, now, before) = (ladder.ShareOf(rung, move.From ?? 0), ladder.ShareOf(rung, move.To), ladder.Reaching(ladder.Below(rung), _session));
            yield return new BuiltTitleInTheMaking(420 + 60 * (now - was) + 40 * now, ladder, rung, move, was, now, before, ladder.Way.To(_session, before));
        }
    }

    private IEnumerable<Built> WholeLevels() =>
        from level in _skyline.NumbersAfter(_session)
        where level.IsNewWhole
        let type = level.Kind == NumberKind.SinglesLevel ? ChartTypeCategory.Single : ChartTypeCategory.Double
        select new BuiltWholeLevel(560 + 100 * level.By, type, level, _skyline.WayOf(type).To(_session));

    private IEnumerable<Built> PastPhoenix()
    {
        var past = _plays.Where(play => play.OverPhoenix != null).OrderByDescending(play => play.OverPhoenix).DistinctBy(play => play.Chart.Id).ToArray();
        if (past.Length > 0) yield return new BuiltPastPhoenix(450 + 6 * Math.Min(MostScoresThatWeigh, past.Length), past, _newPasses.Count(pass => pass.Play.IsReclear));
    }

    private IReadOnlyList<SessionPlay> Better => _plays.Where(play => play.Is(PlayKind.Upscores)).OrderByDescending(play => play.By).ToArray();

    private IEnumerable<Built> BetterScores()
    {
        if (Better is not { Count: > 0 } better) yield break;
        var firstPasses = better.SelectMany(play => _skyline.PlaysOn(play.Chart).Where(kept => !kept.Play.IsBroken && kept.Play.OccurredAt < play.Play.OccurredAt).Select(kept => kept.Play.OccurredAt)).ToArray();
        yield return new BuiltBetterScores(410 + 9 * Math.Min(MostScoresThatWeigh, better.Count), better, firstPasses.Length == 0 ? null : SessionDays.DayOf(firstPasses.Min()));
    }

    private IEnumerable<Built> WeeklyCharts()
    {
        if (_skyline.Boards.WeeklyOf(_session) is not { Count: > 0 } places) yield break;
        yield return new BuiltWeekly(places[0].Place switch { 1 => 895, <= OnThePodium => 770, _ => 640 }, places, _skyline.Boards.WeeksUpTo(_session));
    }

    private IEnumerable<Built> DailyStep()
    {
        if (_skyline.Boards.DailyOf(_session) is { } entered) yield return new BuiltDaily(entered.IsFirstOfSeveral ? 860 : 560, entered, _skyline.Boards.DailyUpTo(_session), _skyline.Boards.DailyStepsUpTo(_session));
    }

    private IEnumerable<Built> Hardmode()
    {
        if (_skyline.Hardmode.In(_session) is not { By: > AHair } move || _skyline.Ladders.FirstOrDefault(ladder => ladder.Pool == PumbilityPool.Total) is not { } ladder) yield break;
        var reached = ladder.Rungs.LastOrDefault(rung => rung.At > (move.From ?? 0) && rung.At <= move.To);
        yield return new BuiltHardmode(reached != null ? 893 : 620, ladder, reached, move, _skyline.Hardmode.To(_session));
    }

    private IEnumerable<Built> QuietFolder()
    {
        if (_newPasses.Count == 0) yield break;
        var folder = FolderOf(_newPasses[0].Chart);
        yield return new BuiltFolder(495, folder, folder.Passes.Count(IsNew), PassedIn(folder), _skyline.SizeOf(folder), WayOf(folder));
    }

    private BuiltScore? QuietScore()
    {
        var card = _plays.Where(play => play.Is(PlayKind.Upscores)).Select(play => play.Chart).Distinct().Select(ScoreOn).OfType<BuiltScore>().OrderByDescending(score => score.By).FirstOrDefault();
        return card is { By: > 0 } ? card : null;
    }

    private BuiltScore? ScoreOn(Chart chart)
    {
        var bests = new List<(KeptPlay Kept, int Score)>();
        foreach (var kept in PlaysUpTo(chart))
            if (kept.Play is { IsBroken: false, IsStageBroken: false, Score: { } score } && (bests.Count == 0 || score > bests[^1].Score)) bests.Add((kept, score));
        if (bests.Count == 0) return null;

        var (first, now, was) = (bests[0].Score, bests[^1].Score, bests.LastOrDefault(best => best.Kept.At != _session.At, bests[0]).Score);
        var low = first - Math.Max(LeastUnderAFirstPass, (now - first) * .8);
        return new BuiltScore(494, chart, bests.Select(best => best.Kept).ToArray(), now, now - was, bests.Select((best, at) => new WayStep(_skyline.Sessions[best.Kept.At], at == 0 ? low : bests[at - 1].Score, best.Score)).ToArray());
    }

    private IEnumerable<Chart> StillUnpassed() => _plays.Where(play => IsAFail(play.Play)).Select(play => play.Chart).Distinct().Where(chart => PlaysUpTo(chart).All(kept => kept.Play.IsBroken || kept.Play.IsStageBroken));

    private int FarIn(KeptPlay kept) => !kept.Play.IsStageBroken ? 100 : StageEnds.Of(kept.Play, _skyline.Charts[kept.Play.ChartId]).PercentIn ?? 0;

    private static bool IsAFail(RecentSessionsPage.ScoreEventRecord play) => (play.IsBroken || play.IsStageBroken) && !play.IsNonLifebarBreak;

    private IReadOnlyList<KeptPlay> PlaysUpTo(Chart chart)
    {
        var last = _plays.Last(play => play.Chart == chart).Play.OccurredAt;
        return _skyline.PlaysOn(chart).Where(kept => kept.Play.OccurredAt <= last).OrderBy(kept => kept.Play.OccurredAt).ToArray();
    }

    private bool IsNew(Pass pass) => pass.Session == _session.At;

    private int PassedIn(PassedFolder folder) => folder.Passes.Count(pass => pass.Session <= _session.At);

    private PassedFolder FolderOf(Chart chart) => _skyline.Folders[(chart.Type.Category(), chart.Level)];

    private PassedFolder? HardestPassed(ChartTypeCategory type, int by) => _folders.LastOrDefault(folder => folder.Category == type && folder.Passes.Any(pass => pass.Session <= by));

    private IReadOnlyList<WayStep> WayOf(PassedFolder folder) => WayUp.Of(folder.Passes, _skyline.Sessions, _session);

    private bool HasAStreet(Ladder ladder) => ladder.Type is not { } type || _skyline.Streets.Any(street => street.Category == type);

    private SkylineSession? Earlier(SkylineSession? session) => session?.At < _session.At ? session : null;
}
