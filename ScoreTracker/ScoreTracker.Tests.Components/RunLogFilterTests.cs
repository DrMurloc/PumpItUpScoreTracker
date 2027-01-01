using Hangfire;
using Hangfire.Common;
using Hangfire.Server;
using Hangfire.Storage;
using Moq;
using ScoreTracker.Operations.Contracts;
using ScoreTracker.Web.HostedServices;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class RunLogFilterTests
{
    private readonly Mock<IRunLog> _runs = new();
    private readonly List<Exception?> _ends = new();

    public RunLogFilterTests()
    {
        _runs.Setup(r => r.BeginJob(It.IsAny<string>(), It.IsAny<string>())).Returns(_ends.Add);
    }

    private void Fire(Exception? crash, params KeyValuePair<string, string>[] parameters)
    {
        var filter = new RunLogFilter(_runs.Object, new Dictionary<string, string> { ["count-scores"] = "10 */6 * * *" });
        var firing = new PerformContext(null, Mock.Of<IStorageConnection>(), new BackgroundJob("1", Job.FromExpression<RecurringJobRunner>(r => r.PublishCountScores()),
            DateTime.UnixEpoch, new Dictionary<string, string>(parameters)), Mock.Of<IJobCancellationToken>());
        filter.OnPerforming(new PerformingContext(firing));
        filter.OnPerformed(new PerformedContext(firing, null, false, crash));
    }

    [Fact]
    [Trait("Verifies", "RUNLOG-001")]
    [Trait("Verifies", "RUNLOG-002")]
    public void AFiringIsARunOfItsJobAndEndsWithWhatStoppedItsHandOver()
    {
        var reason = new InvalidOperationException("No bus");

        Fire(new JobPerformanceException("An exception occurred during performance of the job.", reason), new KeyValuePair<string, string>("RecurringJobId", "\"count-scores\""));

        _runs.Verify(r => r.BeginJob("count-scores", "10 */6 * * *"), Times.Once);
        Assert.Same(reason, Assert.Single(_ends));
    }

    [Fact]
    public void AFiringOfNoRecurringJobIsNoRun()
    {
        Fire(null);

        _runs.VerifyNoOtherCalls();
    }
}
