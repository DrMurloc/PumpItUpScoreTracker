using ScoreTracker.Domain.Models;

namespace ScoreTracker.Rivals.Contracts;

[ExcludeFromCodeCoverage]
public sealed record PeersInCounts(
    IReadOnlyList<PeerSourceInCounts> Sources,
    IReadOnlyList<PeerCrowd> Singles,
    IReadOnlyList<PeerCrowd> Doubles,
    PeersOnChart? OnChart)
{
    public static PeersInCounts Empty { get; } = new(Array.Empty<PeerSourceInCounts>(), Array.Empty<PeerCrowd>(),
        Array.Empty<PeerCrowd>(), null);
}

[ExcludeFromCodeCoverage]
public sealed record PeerSourceInCounts(PeerSource Source, bool Available, int Singles, int Doubles, int BoardOnly);

public sealed record PeerSource(PeerSourceKind Kind, Guid? CommunityId, string? Name, bool IsRegional, bool IsWorld)
{
    public bool IsClub => Kind == PeerSourceKind.Community && !IsRegional && !IsWorld;

    public bool IsTickedIn(PeerSourceSelection ticked) => Kind switch
    {
        PeerSourceKind.Rivals => ticked.Rivals,
        PeerSourceKind.CompetitiveLevel => ticked.CompetitiveLevel,
        PeerSourceKind.Pumbility => ticked.Pumbility,
        _ => CommunityId is { } id && ticked.CommunityIds.Contains(id)
    };
}

[ExcludeFromCodeCoverage]
public sealed record PeerCrowd(IReadOnlyList<int> In, int Players);

[ExcludeFromCodeCoverage]
public sealed record PeerCrowdOnChart(
    IReadOnlyList<int> In,
    int Players,
    int Broke,
    int Better,
    int PerfectGames,
    int FromOfficialBoard,
    IReadOnlyList<int> Passes)
{
    public int Passed => Passes.Sum();
}

public sealed record PeersAtAStep(int Clubmates, int Rivals, int Others)
{
    public int All => Clubmates + Rivals + Others;
}

public sealed record PeersOnChart(
    Guid ChartId,
    IReadOnlyList<PeerSource> Sources,
    IReadOnlyList<PeerCrowdOnChart> Crowds,
    DateTimeOffset? OfficialAsOf)
{
    public const int Steps = 50;
    public const int From = 900_000;
    public const int Through = 1_000_000;

    public static int StepOf(int score) => Math.Clamp((score - From) / ((Through - From) / Steps), 0, Steps - 1);

    public PeerStanding? Among(PeerSourceSelection ticked)
    {
        if (!ticked.Any) return null;

        var peers = Crowds.Where(crowd => crowd.In.Any(at => Sources[at].IsTickedIn(ticked))).ToArray();
        var lines = Sources
            .Select((source, at) => (Source: source, Crowds: Crowds.Where(crowd => crowd.In.Contains(at)).ToArray()))
            .Where(line => line.Source.IsTickedIn(ticked))
            .Select(line => new PeerStandingSource(line.Source.Kind, line.Source.CommunityId, line.Source.Name,
                line.Source.IsRegional, line.Source.IsWorld, line.Crowds.Sum(crowd => crowd.Players),
                line.Crowds.Sum(crowd => crowd.Passed), line.Crowds.Sum(crowd => crowd.Better),
                line.Crowds.Sum(crowd => crowd.FromOfficialBoard)))
            .ToArray();
        return new PeerStanding(peers.Sum(crowd => crowd.Players), peers.Sum(crowd => crowd.Passed),
            peers.Sum(crowd => crowd.Better), peers.Sum(crowd => crowd.PerfectGames),
            peers.Sum(crowd => crowd.Broke), lines,
            peers.Any(crowd => crowd.FromOfficialBoard > 0) ? OfficialAsOf : null);
    }

    public IReadOnlyList<PeersAtAStep> StepByStep(PeerSourceSelection ticked)
    {
        var (clubmates, rivals, others) = (new int[Steps], new int[Steps], new int[Steps]);
        foreach (var crowd in Crowds)
        {
            var sources = crowd.In.Select(at => Sources[at]).Where(source => source.IsTickedIn(ticked)).ToArray();
            if (sources.Length == 0) continue;
            var theirs = sources.Any(source => source.Kind == PeerSourceKind.Rivals) ? rivals
                : sources.Any(source => source.IsClub) ? clubmates
                : others;
            for (var step = 0; step < Steps; step++) theirs[step] += crowd.Passes[step];
        }

        return Enumerable.Range(0, Steps)
            .Select(step => new PeersAtAStep(clubmates[step], rivals[step], others[step])).ToArray();
    }
}
