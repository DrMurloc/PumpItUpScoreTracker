using System.Diagnostics.CodeAnalysis;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.SharedKernel.Models;

[ExcludeFromCodeCoverage]
public sealed record VersionStamp(MixEnum Mix, string Version, DateOnly? ReleaseDate, int SortOrder);
