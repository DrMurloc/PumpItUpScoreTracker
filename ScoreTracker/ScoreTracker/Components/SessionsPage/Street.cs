using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Web.Components.SessionsPage;

public sealed record Street(ChartTypeCategory Category, IReadOnlyList<Tower> Towers)
{
    private const int LevelsAlone = 13;
    private const int StillInSight = 2;
    private const int EnoughForAStreet = 10;

    private static readonly ChartTypeCategory[] Types = [ChartTypeCategory.Single, ChartTypeCategory.Double];

    public static IReadOnlyList<Street> Of(IEnumerable<PassedFolder> played)
    {
        var folders = played.OrderBy(folder => folder.Level).ToLookup(folder => folder.Category);
        var passes = Types.Sum(type => PassesIn(folders[type]));
        var own = Types.Where(type => passes > 0 ? PassesIn(folders[type]) * EnoughForAStreet >= passes : folders[type].Any()).ToArray();
        var streets = own.Select(type => new Street(type, type == ChartTypeCategory.Double
            ? [.. GuestsOf(ChartTypeCategory.Single), .. TowersOf(folders[type].ToArray())]
            : [.. TowersOf(folders[type].ToArray()), .. GuestsOf(ChartTypeCategory.Double)])).ToList();

        var coOps = Together(ChartTypeCategory.CoOp, folders[ChartTypeCategory.CoOp]).ToArray();
        if (streets.Count > 0) streets[^1] = streets[^1] with { Towers = [.. streets[^1].Towers, .. coOps] };
        else if (coOps.Length > 0) streets.Add(new Street(ChartTypeCategory.CoOp, coOps));
        return streets;

        IEnumerable<Tower> GuestsOf(ChartTypeCategory type) => passes == 0 || own.Contains(type) ? [] : Together(type, folders[type]);
    }

    private static IEnumerable<Tower> TowersOf(IReadOnlyList<PassedFolder> folders)
    {
        var hardest = (folders.LastOrDefault(folder => folder.IsPassed) ?? folders[^1]).Level;
        var (alone, low) = (folders.Where(folder => folder.Level > hardest - LevelsAlone), folders.Where(folder => folder.Level <= hardest - LevelsAlone));
        return Together(folders[0].Category, low, areTheLowOnes: true)
            .Concat(alone.Where(folder => folder.IsPassed || Math.Abs(folder.Level - hardest) <= StillInSight).Select(folder => new Tower(folder.Category, [folder])));
    }

    private static IEnumerable<Tower> Together(ChartTypeCategory category, IEnumerable<PassedFolder> folders, bool areTheLowOnes = false)
    {
        var passed = folders.Where(folder => folder.IsPassed).ToArray();
        return passed.Length == 0 ? [] : [new Tower(category, passed) { AreTheLowOnes = areTheLowOnes }];
    }

    private static int PassesIn(IEnumerable<PassedFolder> folders) => folders.Sum(folder => folder.Passes.Count);
}

public sealed record Tower(ChartTypeCategory Category, IReadOnlyList<PassedFolder> Folders)
{
    public bool AreTheLowOnes { get; init; }

    public PassedFolder? Alone => Folders.Count == 1 ? Folders[0] : null;

    public IEnumerable<Pass> Passes => Folders.SelectMany(folder => folder.Passes);
}

public sealed record PassedFolder(ChartTypeCategory Category, int Level, IReadOnlyList<Pass> Passes)
{
    public bool IsPassed => Passes.Count > 0;

    public Tower ByItself => new(Category, [this]);
}

public sealed record Pass(Chart Chart, int Session, int Turn, IReadOnlyList<int> Better, RecentSessionsPage.ScoreEventRecord Play)
{
    public int? Debut { get; init; }
}
