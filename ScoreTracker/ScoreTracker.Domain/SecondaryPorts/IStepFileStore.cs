namespace ScoreTracker.Domain.SecondaryPorts
{
    public interface IStepFileStore
    {
        bool IsConfigured { get; }

        Task Put(string vintage, string path, Stream content, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<string>> List(string vintage, CancellationToken cancellationToken = default);
    }
}
