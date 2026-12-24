using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Recaps.Domain;

internal readonly record struct PassedChart(Chart Chart, int? BestScore, PhoenixPlate? Plate);
