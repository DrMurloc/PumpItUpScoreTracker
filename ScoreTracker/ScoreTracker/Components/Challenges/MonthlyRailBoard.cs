using ScoreTracker.WeeklyChallenge.Contracts;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Web.Components.Challenges;

public sealed record MonthlyRailBoard(ChartType? Type, MonthlyLeaderboardView View);
