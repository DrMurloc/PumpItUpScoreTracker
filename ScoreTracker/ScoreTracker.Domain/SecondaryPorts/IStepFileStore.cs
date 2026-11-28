namespace ScoreTracker.Domain.SecondaryPorts
{
    public interface IStepFileStore
    {
        bool IsConfigured { get; }

        Task Put(string vintage, string path, Stream content, CancellationToken cancellationToken = default);

        Task<string?> GetText(string vintage, string path, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<string>> List(string vintage, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<string>> ListVintages(CancellationToken cancellationToken = default);
    }
}
