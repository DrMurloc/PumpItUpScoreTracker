namespace ScoreTracker.Operations.Contracts;

public interface IRunLog
{
    Action<Exception?> BeginJob(string id, string cron);

    Task KeepWriting(string commit, CancellationToken siteStops);
}
