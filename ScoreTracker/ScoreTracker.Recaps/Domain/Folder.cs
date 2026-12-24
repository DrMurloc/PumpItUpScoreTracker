using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Recaps.Domain;

internal readonly record struct Folder(ChartType Type, int Level);
