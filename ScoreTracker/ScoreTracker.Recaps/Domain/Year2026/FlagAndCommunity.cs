namespace ScoreTracker.Recaps.Domain.Year2026;

internal static class FlagAndCommunity
{
    private const int OthersWhoTriedIt = 3;
    private const int FewestPeopleOfACommunity = 3;
    private const int FewestPeopleOfAFlag = 2;
    private const int FewestPeopleOfAWatch = 3;
    private const int DaysOfAWatch = 14;
    private const int DaysUntilAWatchIsSettled = 28;
    private const int DaysOfAHold = 30;

    public static Deed? TheOnlyOneToPassIt(PlayersYear year, Others others)
    {
        var passes = year.Passes.Where(pass => pass.Chart.IsASingleOrDouble()).DistinctBy(pass => pass.Chart.Id).ToArray();
        return TheFirstOf(others.OnPhoenix2InTheirCommunities()
            .SelectMany(community => passes.Where(pass => !community.Others.Any(other => other.HasPassed(pass.Chart.Id)))
                .Select(pass => (community.Id, Pass: pass, Tried: community.Others.Count(other => other.HasTried(pass.Chart.Id)))))
            .Where(stand => stand.Tried >= OthersWhoTriedIt)
            .OrderByDescending(stand => stand.Tried).ThenByDescending(stand => (int)stand.Pass.Chart.Level)
            .ThenBy(stand => stand.Pass.At)
            .Select(stand => ((Guid?)stand.Id, Deed.With(year, stand.Pass) with { Number = stand.Tried })));
    }

    public static Deed? TheFirstUnderTheFlag(PlayersYear year, Others others)
    {
        return year.Player.Country != null && OwnDays.FirstPlayOnPhoenix2(year.Player) is { } first
            && !others.UnderTheirFlag().Any(other => other.HadScoredBefore(first.At))
                ? Deed.With(year, first)
                : null;
    }

    public static Deed? EverybodyOnTheSameDay(PlayersYear year, Others others)
    {
        var own = OwnDays.WithAPlayOnPhoenix2(year.Player);
        return TheFirstOf(others.OnPhoenix2InTheirCommunities().Where(community => community.Others.Count + 1 >= FewestPeopleOfACommunity)
            .SelectMany(community => own.Where(day => community.Others.All(other => other.DaysOnPhoenix2.Contains(day)))
                .Select(day => (Community: (Guid?)community.Id, Day: day, People: community.Others.Count + 1)))
            .Concat(DaysOfTheWholeFlag(year, others).Select(day => (Community: (Guid?)null, day.Day, day.People)))
            .OrderBy(day => day.Day).ThenByDescending(day => day.People)
            .Select(day => (day.Community, new Deed { Day = day.Day, Number = day.People })));
    }

    public static Deed? TheOnlyOneUnderTheFlagThatDay(PlayersYear year, Others others)
    {
        var flag = others.UnderTheirFlag();
        if (flag.Count(other => other.IsOnPhoenix2) + 1 < FewestPeopleOfAWatch) return null;

        return DaysHeldAlone(OwnDays.WithAPlayForTheFlag(year.Player), flag.Select(other => other.DaysForTheFlag),
                DaysOfAWatch)
            .Where(day => day.Day.AddDays(DaysUntilAWatchIsSettled) <= others.Everybody.Today)
            .OrderByDescending(day => day.Run)
            .Select(day => new Deed { Day = day.Day, Number = day.Run })
            .FirstOrDefault();
    }

    public static Deed? TheOnlyOneInTheCommunityThatDay(PlayersYear year, Others others)
    {
        var own = OwnDays.WithAPlayOnPhoenix2(year.Player);
        return TheFirstOf(others.OnPhoenix2InTheirCommunities().Where(community => community.Others.Count + 1 >= FewestPeopleOfACommunity)
            .SelectMany(community => DaysHeldAlone(own, community.Others.Select(other => other.DaysOnPhoenix2), DaysOfAHold)
                .Select(day => (community.Id, day.Day, day.Run)))
            .OrderByDescending(day => day.Run).ThenByDescending(day => day.Day)
            .Select(day => ((Guid?)day.Id, new Deed { Day = day.Day, Number = day.Run })));
    }

    private static Deed? TheFirstOf(IEnumerable<(Guid? Community, Deed Deed)> inOrder)
    {
        var all = inOrder.ToArray();
        return all.Length == 0
            ? null
            : all[0].Deed with
            {
                InCommunities = all.Any(one => one.Community == null) ? null : all.Select(one => one.Community!.Value).Distinct().Order().ToArray()
            };
    }

    private static IEnumerable<(DateOnly Day, int People)> DaysOfTheWholeFlag(PlayersYear year, Others others)
    {
        var flag = others.UnderTheirFlag().Where(other => other.IsOnPhoenix2).ToArray();
        return flag.Length + 1 < FewestPeopleOfAFlag
            ? Array.Empty<(DateOnly, int)>()
            : OwnDays.WithAPlayForTheFlag(year.Player)
                .Where(day => flag.All(other => other.DaysForTheFlag.Contains(day)))
                .Select(day => (day, flag.Length + 1));
    }

    private static IEnumerable<(DateOnly Day, int Run)> DaysHeldAlone(IReadOnlySet<DateOnly> own,
        IEnumerable<IEnumerable<DateOnly>> others, int shortestRun)
    {
        var theirs = others.SelectMany(days => days).ToHashSet();
        var days = own.Union(theirs).Order().ToArray();
        var from = 0;
        for (var i = 1; i <= days.Length; i++)
        {
            if (i < days.Length && days[i] == days[i - 1].AddDays(1)) continue;

            var run = i - from;
            for (var day = from + 1; day < i - 1 && run >= shortestRun; day++)
                if (!theirs.Contains(days[day]))
                    yield return (days[day], run);
            from = i;
        }
    }
}
