using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Web.Services.HomeDashboard;

public sealed record ChartClickContext(Chart Chart, string? SuggestionCategory = null);
