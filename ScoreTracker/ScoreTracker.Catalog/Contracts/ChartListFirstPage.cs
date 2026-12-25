using System.Diagnostics.CodeAnalysis;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Catalog.Contracts;

[ExcludeFromCodeCoverage]
public sealed record ChartListFirstPage(IReadOnlyList<Chart> Charts, int TotalCount);
