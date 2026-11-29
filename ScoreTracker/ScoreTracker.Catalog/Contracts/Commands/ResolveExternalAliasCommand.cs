using MediatR;

namespace ScoreTracker.Catalog.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record ResolveExternalAliasCommand(string Source, string ExternalKey, Guid ChartId) : IRequest
{
}
