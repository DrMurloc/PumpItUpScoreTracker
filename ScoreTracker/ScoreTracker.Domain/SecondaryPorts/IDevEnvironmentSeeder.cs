namespace ScoreTracker.Domain.SecondaryPorts;

public interface IDevEnvironmentSeeder
{
    Task PopulateFromApi(string apiToken, Guid localUserId, Action<string> reportProgress,
        CancellationToken cancellationToken = default);
}
