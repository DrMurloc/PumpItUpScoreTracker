namespace ScoreTracker.Catalog.Contracts;

[ExcludeFromCodeCoverage]
public sealed record PlayersCharts(IReadOnlySet<Guid> ToDo, IReadOnlySet<Guid> InTheirTop50, IReadOnlySet<Guid> Passed,
    IReadOnlySet<Guid> PassedOnSomeMix, IReadOnlySet<Guid> Played);
