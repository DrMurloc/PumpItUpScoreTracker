using Microsoft.Extensions.Localization;
using ScoreTracker.Components;
using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.Services;

namespace ScoreTracker.Web.Components.SessionsPage;

public sealed record DrawnClimb(IReadOnlyList<ClimbStep> Steps, double Low, double High, IReadOnlyList<BarMark> Marks, string Label, string Began);

public sealed record Shot(Chart Chart, string Words, bool IsLit = true);

public sealed class BuiltPictures(IStringLocalizer<App> L, PlayerSkyline skyline)
{
    private const int MostTries = 8;
    private const double InSight = .7;
    private const double AboveTheGround = .8;

    private readonly SkylineWords _words = new(L, skyline);

    public DrawnClimb? ClimbOf(Built card) => card switch
    {
        BuiltTitle title => OfATitle(title),
        BuiltTitleInTheMaking making => Drawn(making.Steps, FloorUnder(making.Ladder, making.Rung), making.Rung.At, [MarkOf(making.Rung)], RatingOn(making.Ladder), Since(making.Steps, making.Before)),
        BuiltTier tier => Drawn(tier.Steps, 0, Math.Max(ChartsFor(tier.Tier, tier.Size) * 1.12, tier.Passed * 1.04), TiersUpTo(tier.Tier, tier.Size, tier.Passed), _words.NameOf(tier.Folder.Category, tier.Folder.Level), DayOf(tier.Folder.Passes[0].Play.OccurredAt)),
        BuiltFolder folder => OfAFolder(folder),
        BuiltPumbilityLevel level => OfItsLevels(level.To, level.Move.To, level.Steps),
        BuiltWholeLevel level => Drawn(level.Steps, level.Level.Low, level.Level.High, [new BarMark($"{level.Level.Whole}", level.Level.Whole)], L["Competitive level (peers)"], Since(level.Steps)),
        BuiltScore score => OfAScore(score),
        BuiltHardmode hardmode => Drawn(hardmode.Steps, hardmode.Steps.Min(step => step.After) * AboveTheGround, Math.Max(hardmode.Next.At, hardmode.Move.To), [MarkOf(hardmode.Next)], L["Hardmode PUMBILITY"], Since(hardmode.Steps)),
        _ => null
    };

    public DrawnClimb ClimbOf(FolderStory folder)
    {
        var passed = folder.Passes.Count;
        var tiers = new[] { folder.TierHeld, folder.TierAhead }.OfType<int>().Select(tier => (Tier: tier, At: folder.ChartsFor(tier))).Where(tier => passed > tier.At * InSight).ToArray();
        return Drawn(folder.Steps, 0, tiers.Select(tier => (double)tier.At).Append(passed).Max() * 1.06, tiers.Select(tier => new BarMark(tier.At == 1 ? L["{0}%, {1} chart", tier.Tier, tier.At] : L["{0}%, {1} charts", tier.Tier, Count(tier.At)], tier.At)).ToArray(),
            _words.NameOf(folder.Tower), DayOf(folder.Passes[0].Play.OccurredAt));
    }

    public DrawnClimb ClimbOf(SkylineNumber number, SkylineSession session)
    {
        if (number.Kind != NumberKind.Pumbility) return Drawn(number.Way, number.Low, number.High, [new BarMark($"{number.Whole}", number.Whole)], _words.LabelOf(number), Since(number.Way));

        var way = skyline.WayOf(PumbilityPool.Total).To(session);
        if (number.Level is not { } level) return Drawn(way, 0, number.Value, [], L["PUMBILITY"], Since(way));
        var floor = level.Gem is { } gem ? Phoenix2PumbilityLevel.LevelsOf(skyline.Mix, gem)[0].Threshold : 0;
        return OfItsLevels(level, number.Value, way.SkipWhile(step => step.After < floor).ToArray());
    }

    public DrawnClimb WeeksOf(BuiltWeekly weekly)
    {
        var since = SessionDays.Short(weekly.Weeks[0].Monday);
        return new DrawnClimb(weekly.Weeks.Select(week => new ClimbStep(week.Charts - week.Firsts, week.Charts)).ToArray(), 0, weekly.Weeks.Max(week => week.Charts) * 1.04, [],
            L["Weekly Charts, week by week since {0}", since], L["Leaderboards: Week of {0}", since]);
    }

    public IReadOnlyList<Try> TriesOf(Chart chart, IReadOnlyList<KeptPlay> tries) => tries.TakeLast(MostTries).Select(kept => TryOf(kept.Play, chart)).ToArray();

    public IReadOnlyList<Shot> ShotsOf(Built card, SkylineSession session) => card switch
    {
        BuiltStart start => start.Hardest.Select(pass => new Shot(pass.Chart, pass.Play.Score is { } score ? Count(score) : "")).ToArray(),
        BuiltFirst first => new[] { first.Before, first.Pass }.Select(pass => OnItsDay(pass, session)).ToArray(),
        BuiltDebut debut => debut.Folder.Passes.Take(debut.Place).Select(pass => OnItsDay(pass, session)).ToArray(),
        BuiltPastPhoenix past => past.FurthestFirst.Select(play => new Shot(play.Chart, $"+{Count(play.OverPhoenix!.Value)}")).ToArray(),
        BuiltBetterScores better => better.BiggestFirst.Select(play => new Shot(play.Chart, play.By > 0 ? $"+{Count(play.By)}" : play.IsABetterPlate ? L["Plate"] : "")).ToArray(),
        BuiltWeekly weekly => weekly.BestFirst.Select(place => new Shot(place.Chart, PlaceText.Ordinal(place.Place, L), place.IsFirst)).ToArray(),
        BuiltDaily { Entered: var entered } => [new Shot(entered.Chart, Count(entered.Board.Score))],
        BuiltRest { Others: [BuiltAfterAFail, ..] others } => others.OfType<BuiltAfterAFail>().Select(beaten => new Shot(beaten.Chart, L["Sessions: try {0}", beaten.Tries.Count])).ToArray(),
        BuiltRest { Others: [BuiltStillOpen, ..] others } => others.OfType<BuiltStillOpen>().Select(open => new Shot(open.Chart, L["{0} tries", open.Tries.Count])).ToArray(),
        _ => []
    };

    private DrawnClimb OfATitle(BuiltTitle title)
    {
        var low = FloorUnder(title.Ladder, title.Before != null ? title.Rung : title.InOneGo[0]);
        if (title.Steps.Count > 1) return Drawn(title.Steps, low, Math.Max(title.Rung.At, title.Rating), title.Completed.Select(MarkOf).ToArray(), RatingOn(title.Ladder), Since(title.Steps, title.Before));

        var next = title.Ladder.Above(title.Rung.At);
        return Drawn(title.Steps, low, next?.At ?? title.Rung.At, next == null ? [] : [MarkOf(next)], RatingOn(title.Ladder), Since(title.Steps));
    }

    private DrawnClimb OfAFolder(BuiltFolder folder)
    {
        var next = FolderCompletionTier.All.FirstOrDefault(tier => ChartsFor(tier, folder.Size) > folder.Passed, FolderCompletionTier.Lamp);
        return Drawn(folder.Steps, 0, Math.Max(ChartsFor(next, folder.Size) * 1.05, folder.Passed * 1.04), TiersUpTo(next, folder.Size, folder.Size), _words.NameOf(folder.Folder.Category, folder.Folder.Level), DayOf(folder.Folder.Passes[0].Play.OccurredAt));
    }

    private DrawnClimb OfItsLevels(Phoenix2PumbilityLevel level, double rating, IReadOnlyList<WayStep> steps)
    {
        var levels = level.Gem is { } gem ? Phoenix2PumbilityLevel.LevelsOf(skyline.Mix, gem) : [level];
        if (levels[^1].NextThreshold is not { } ahead) return Drawn(steps, levels[0].Threshold, rating, [], L["PUMBILITY"], Since(steps));
        var next = Phoenix2PumbilityLevel.From(skyline.Mix, ahead);
        return Drawn(steps, levels[0].Threshold, next.Threshold, levels.Skip(1).Select(each => new BarMark($"LV.{each.Level}", each.Threshold)).Append(new BarMark(BuiltWords.Plain(next.Gem!.Value), next.Threshold)).ToArray(), L["PUMBILITY"], Since(steps));
    }

    private DrawnClimb OfAScore(BuiltScore score)
    {
        var next = GradeProgress.Of(score.Now, skyline.Mix).NextGrade;
        var marks = PhoenixLetterGradeHelperMethods.LadderFor(skyline.Mix).Select(grade => (Grade: grade, At: (int)grade.GetMinimumScoreFor(skyline.Mix))).Where(grade => grade.At > score.FirstPass.Play.Score && grade.At <= score.Now || grade.Grade == next)
            .OrderBy(grade => grade.At).Select(grade => new BarMark(L["{0}, {1}", grade.Grade.GetName(), Count(grade.At)], grade.At)).ToArray();
        var low = score.Steps[0].Before;
        return Drawn(score.Steps, low, Math.Max(score.Now, marks.LastOrDefault()?.At ?? 0) + (score.Now - low) * .04, marks, L["Score"], DayOf(score.FirstPass.Play.OccurredAt));
    }

    private DrawnClimb Drawn(IReadOnlyList<WayStep> steps, double low, double high, IReadOnlyList<BarMark> marks, string what, string since) =>
        new(steps.Select(step => new ClimbStep(step.Before, step.After)).ToArray(), low, high, marks, L["{0}, session by session since {1}", what, since], since);

    public string RatingOn(Ladder ladder) => ladder.Pool switch
    {
        PumbilityPool.Singles => L["Singles PUMBILITY"],
        PumbilityPool.Doubles => L["Doubles PUMBILITY"],
        PumbilityPool.Total => L["PUMBILITY"],
        _ => L["Rating"]
    };

    private BarMark MarkOf(Rung rung) => new(L["{0}, {1}", BuiltWords.ShortOf(rung), Count(rung.At)], rung.At);

    private static int FloorUnder(Ladder ladder, Rung rung) => ladder.Below(rung)?.At ?? 0;

    private static IReadOnlyList<BarMark> TiersUpTo(int last, int size, int most) => FolderCompletionTier.All.Where(tier => tier <= last).Select(tier => new BarMark($"{tier}%", Math.Min(ChartsFor(tier, size), most))).ToArray();

    public static int ChartsFor(int tier, int size) => (int)Math.Ceiling(size * tier / 100d);

    private Try TryOf(ScoreLedger.Contracts.RecentSessionsPage.ScoreEventRecord play, Chart chart)
    {
        if (!play.IsStageBroken) return new Try(100, DayOf(play.OccurredAt), (play.IsBroken, play.Score) switch
        {
            (true, { } score) => L["Broken at {0}", Count(score)],
            (true, _) => L["Break"],
            (_, { } score) => Count(score),
            _ => L["Sessions: Passed"]
        });

        var far = StageEnds.Of(play, chart).PercentIn;
        return new Try(far ?? 0, DayOf(play.OccurredAt), (play.IsWalkOff, far) switch
        {
            (true, > 0) => L["Walk off, {0}% in", far],
            (true, _) => L["Sessions: Walk off"],
            (_, > 0) => L["Stage break, {0}% in", far],
            _ => L["Stage break"]
        });
    }

    private static Shot OnItsDay(Pass pass, SkylineSession session) => new(pass.Chart, DayOf(pass.Play.OccurredAt), pass.Session == session.At);

    private static string Since(IReadOnlyList<WayStep> steps, SkylineSession? reached = null) => SessionDays.Short(steps[0].Session.Evenings[steps[0].Session.At == reached?.At ? ^1 : 0].FirstDay);

    private static string DayOf(DateTimeOffset moment) => SessionDays.Short(SessionDays.DayOf(moment));

    private static string Count(int many) => many.ToString("N0");
}
