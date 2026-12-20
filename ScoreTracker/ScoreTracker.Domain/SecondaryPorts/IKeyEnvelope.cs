namespace ScoreTracker.Domain.SecondaryPorts
{
    public interface IKeyEnvelope
    {
        Task<byte[]> Wrap(byte[] dataKey, CancellationToken cancellationToken = default);
        Task<byte[]> Unwrap(byte[] wrappedDataKey, CancellationToken cancellationToken = default);
    }
}
