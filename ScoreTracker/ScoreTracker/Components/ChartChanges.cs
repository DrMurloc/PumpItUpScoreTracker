using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Services;

namespace ScoreTracker.Web.Components;

public sealed record ChartScored(Guid Chart, MixEnum Mix, OwnBest Best, PeerStanding? Standing)
{
    public IReadOnlyDictionary<Guid, PeerStanding> PutIn(IReadOnlyDictionary<Guid, PeerStanding> standings)
    {
        var now = new Dictionary<Guid, PeerStanding>(standings);
        now.Remove(Chart);
        if (Standing != null) now[Chart] = Standing;
        return now;
    }
}

public sealed record ChartListed(Guid Chart, ChartListType List, bool IsOn)
{
    public void PutOn(ChartListType list, ISet<Guid> charts)
    {
        if (List != list) return;
        if (IsOn) charts.Add(Chart);
        else charts.Remove(Chart);
    }
}
