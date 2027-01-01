namespace ScoreTracker.Operations.Contracts;

[ExcludeFromCodeCoverage]
public sealed record HealthRecord(IReadOnlyList<Trouble> Troubles, IReadOnlyList<LosingTool> PutAway, IReadOnlyList<string> NoLongerPutAway);
