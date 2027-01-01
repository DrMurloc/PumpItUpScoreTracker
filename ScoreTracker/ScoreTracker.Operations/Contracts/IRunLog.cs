namespace ScoreTracker.Operations.Contracts;

public interface IRunLog
{
    Action<Exception?> BeginJob(string id, string cron);

    Task KeepWriting(string commit, Action<RunRecord> tell, CancellationToken siteStops);
}
