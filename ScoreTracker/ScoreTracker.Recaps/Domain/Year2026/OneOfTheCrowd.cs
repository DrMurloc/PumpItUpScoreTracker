namespace ScoreTracker.Recaps.Domain.Year2026;

internal sealed class OneOfTheCrowd
{
    private readonly Lazy<IReadOnlyList<ComparedPass>> _hardFirstPasses;
    private readonly Lazy<int?> _peopleNearbyBelow;
    private readonly Lazy<IReadOnlyList<int>> _songsWithEachOther;

    public OneOfTheCrowd(YearForOthers year, Guid person, Crowd crowd)
    {
        (Year, Person, Crowd) = (year, person, crowd);
        _hardFirstPasses = new(() => HowTheyHit.ComparedWithOthers(this));
        _peopleNearbyBelow = new(() => crowd.PeopleNearbyBelow(this));
        _songsWithEachOther = new(() => crowd.Together.SongsWithEachOther(person, year.Finishes));
    }

    public YearForOthers Year { get; }

    public Guid Person { get; }

    public Crowd Crowd { get; }

    public IReadOnlyList<ComparedPass> HardFirstPasses => _hardFirstPasses.Value;

    public int? PeopleNearbyBelow => _peopleNearbyBelow.Value;

    public IReadOnlyList<int> SongsWithEachOther => _songsWithEachOther.Value;
}

internal readonly record struct ComparedPass(double[] Own, double[] Others, int Notes);
