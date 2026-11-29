namespace ScoreTracker.Identity.Infrastructure.Entities;

internal sealed class UserImportCredentialKeyEntity
{
    public Guid KeyId { get; set; }
    public Guid UserId { get; set; }
    public byte[] WrappedDataKey { get; set; } = Array.Empty<byte>();
    public DateTimeOffset CreatedAt { get; set; }
}
