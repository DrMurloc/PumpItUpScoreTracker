using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Recaps.Domain;

internal sealed class PlayerOnMix
{
    private static readonly TimeSpan ASessionEndsAfter = TimeSpan.FromHours(8);

    public PlayerOnMix(MixEnum mix, IEnumerable<RecapPlay> plays, IReadOnlyDictionary<Guid, PassedChart> passedCharts)
    {
        Mix = mix;
        Plays = plays.OrderBy(p => p.At).ThenBy(p => p.Chart.Id).ToArray();
        DatedPlays = Plays.Where(p => p.HasADate).ToArray();
        Sessions = SessionsOf(DatedPlays);
        PassedCharts = passedCharts;
    }

    public MixEnum Mix { get; }

    public IReadOnlyList<RecapPlay> Plays { get; }

    public IReadOnlyList<RecapPlay> DatedPlays { get; }

    public IReadOnlyList<IReadOnlyList<RecapPlay>> Sessions { get; }

    public IReadOnlyDictionary<Guid, PassedChart> PassedCharts { get; }

    public bool HasAPassTooLowToBeReal { get; init; }

    public bool HasPassed(Chart chart)
    {
        return PassedCharts.ContainsKey(chart.Id);
    }

    public static IReadOnlyList<IReadOnlyList<RecapPlay>> SessionsOf(IEnumerable<RecapPlay> datedPlays)
    {
        var sessions = new List<List<RecapPlay>>();
        foreach (var play in datedPlays)
        {
            if (sessions.Count == 0 || play.At - sessions[^1][^1].At > ASessionEndsAfter)
                sessions.Add(new List<RecapPlay>());
            sessions[^1].Add(play);
        }

        return sessions;
    }
}
