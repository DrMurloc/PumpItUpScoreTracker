namespace ScoreTracker.Catalog.Contracts.Messages;

[ExcludeFromCodeCoverage]
public sealed record ImportPiuCenterSnapshotCommand(byte[] SnapshotZip)
{
}
