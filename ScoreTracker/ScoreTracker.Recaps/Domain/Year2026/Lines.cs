using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal sealed class Lines(TheirYear year, ChosenType? type, WhatHappened what,
    IReadOnlyDictionary<Achievement2026, Deed> achievements, Morning morning)
{
    private static readonly IReadOnlyDictionary<Badge2026, KindOfYear2026[]> SaidByTheirYear =
        new Dictionary<Badge2026, KindOfYear2026[]>
        {
            [Badge2026.NoSecondDates] = [KindOfYear2026.NewGround, KindOfYear2026.TheRebuild, KindOfYear2026.TheUpgrade],
            [Badge2026.BanYaRaisedYouRight] = [KindOfYear2026.NewGround]
        };

    private readonly IReadOnlyDictionary<Guid, Chart> _charts = year.Year.Crowd.Charts.All;

    public TheirYear Year => year;

    public ChosenType? Type => type;

    public WhatHappened What => what;

    public Morning Morning => morning;

    public Line? HardestPass()
    {
        return SinglesAndDoubles().OrderByDescending(passed => (int)passed.Chart.Level).ThenByDescending(passed => passed.BestScore)
            .ThenBy(passed => passed.Chart.FullName(), StringComparer.Ordinal)
            .Select(passed => new Line(new PlainProof.HardestPass(passed.Chart.Id, passed.BestScore!.Value), passed.Chart))
            .FirstOrDefault();
    }

    public Line? BestScore()
    {
        return SinglesAndDoubles().OrderByDescending(passed => passed.BestScore)
            .ThenBy(passed => passed.Chart.FullName(), StringComparer.Ordinal)
            .Select(passed => new Line(new PlainProof.BestScore(passed.BestScore!.Value, passed.Chart.Id), passed.Chart))
            .FirstOrDefault();
    }

    public Line? ChartsPassed()
    {
        return year.Phoenix2.PassedCharts.Count is > 0 and var charts ? new Line(new PlainProof.ChartsPassed(charts), null) : null;
    }

    public Line? AheadOf(int people)
    {
        return AheadOfTheMost.Of(year.Phoenix2, year.Year.Person, morning.BestPasses[MixEnum.Phoenix2]) is { } ahead && ahead.People >= people
            ? new Line(new PlainProof.AheadOf(ahead.People, ahead.ChartId), _charts[ahead.ChartId])
            : null;
    }

    public IEnumerable<(WorldPlace Place, Chart Chart)> PlacesInTheWorld(int atWorst)
    {
        return WorldPlaces.InOrder(year.Year.Player.WorldPlaces.GetValueOrDefault(MixEnum.Phoenix2) ?? [], _charts)
            .Where(place => place.Place <= atWorst).Select(place => (place, _charts[place.ChartId]));
    }

    public Line? FeetAgainstHands()
    {
        return LineOf(Badge2026.FeetFirst) ?? LineOf(Badge2026.LookNoFeet);
    }

    public IEnumerable<Line> BadgesFromTheHighest()
    {
        return Badges.AboutPhoenix2
            .Where(badge => year.Year.Holds(badge) && !IsBehindTheirType(badge) && !SaysOtherwiseThanTheirType(badge)
                && !(SaidByTheirYear.TryGetValue(badge, out var kinds) && kinds.Contains(what.Kind)))
            .OrderByDescending(badge => morning.Compared.Ranks.Of(year.Year, badge).Worth).ThenBy(badge => badge)
            .Select(LineOf).OfType<Line>()
            .Where(line => line.Proof is not BadgeProof.IsItMondayYet weeks || weeks.TellsItsWeeks());
    }

    public IEnumerable<Line> AchievementsFromTheRarest(int heldByAtMost, Told told)
    {
        return achievements
            .Select(done => (done.Key, Did: done.Value, Holders: morning.HoldersOf(done.Key)))
            .Where(done => done.Holders <= heldByAtMost && !(told.HasTheirCoOps && done.Did.Title is { } title && CoOpLadder.Rungs.Any(rung => title == rung.Title))
                && !(done.Key == Achievement2026.HowLowCanYouGo && year.Phoenix2.HasAPassTooLowToBeReal))
            .OrderBy(done => done.Holders).ThenBy(done => done.Key).Where(done => !told.Has(done.Key))
            .Select(done => AchievementProofs.ProofOf(done.Key, done.Did) is { } proof
                ? new Line(proof, done.Key == Achievement2026.StairwayToHeaven ? null : done.Did.Chart) { Achievement = done.Key }
                : null).OfType<Line>();
    }

    public bool IsBehindTheirType(Badge2026 badge)
    {
        return type is { Type: var own } && (Types.All[own].CarriedBy.Contains(badge)
            || (own == PlayerType2026.Regular && badge == Badge2026.StretchFirst));
    }

    private bool SaysOtherwiseThanTheirType(Badge2026 badge)
    {
        return type != null && Types.All[type.Type].SpokenAgainstBy.Contains(badge);
    }

    private Line? LineOf(Badge2026 badge)
    {
        return year.Year.ProofOf(badge, morning.Compared.MostPeople) is { } proof
            ? new Line(proof, proof is BadgeProof.TheNationalAnthem anthem ? _charts[anthem.ChartOfTheSongId] : null)
                { Badge = badge }
            : null;
    }

    private IEnumerable<PassedChart> SinglesAndDoubles()
    {
        return year.Phoenix2.PassedCharts.Values.Where(passed => passed.Chart.IsASingleOrDouble() && passed.BestScore != null);
    }
}

internal sealed record Line(Proof Proof, Chart? Chart)
{
    public Badge2026? Badge { get; init; }

    public Achievement2026? Achievement { get; init; }

    public bool NamesASingleOrDouble => Chart?.IsASingleOrDouble() == true
        && Proof is not (BadgeProof.TheNationalAnthem or AchievementProof.TheWholeSongAndDance);

    public string? Artist => Proof switch
    {
        BadgeProof.FanClubPresident fan => fan.Artist,
        AchievementProof.FullDiscography every => every.Artist,
        _ => null
    };
}
