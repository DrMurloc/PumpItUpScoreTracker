using Microsoft.AspNetCore.Components;
using ScoreTracker.Leaderboards.Contracts;

namespace ScoreTracker.Web.Components.Leaderboards;

public sealed record LeaderboardLine(int Place, string Name, RenderFragment Player, string Mark, double Figure,
    PlayerFigures Figures, Guid? PlayerId = null, int? PlaceOnMonday = null);
