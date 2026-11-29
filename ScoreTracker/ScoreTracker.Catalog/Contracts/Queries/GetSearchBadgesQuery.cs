using System.Diagnostics.CodeAnalysis;
using ScoreTracker.SharedKernel.Messaging;

namespace ScoreTracker.Catalog.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetSearchBadgesQuery : IQuery<IReadOnlyList<ChartBadge>>;
