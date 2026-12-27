using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Domain.Models;
using ScoreTracker.EventCompetition.Contracts;
using PeerStanding = ScoreTracker.Domain.Models.PeerStanding;

namespace ScoreTracker.Web.Components.SessionsPage;

public sealed record LaterAnswers
{
    public static readonly LaterAnswers None = new();

    public IReadOnlyDictionary<ScoreOnChart, PeerStanding>? Standings { get; init; }

    public MoMOnRamp? March { get; init; }
}
