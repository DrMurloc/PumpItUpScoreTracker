using Hangfire;
using Microsoft.Extensions.DependencyInjection;
using ScoreTracker.Operations.Contracts;
using ScoreTracker.Operations.Contracts.Queries;
using ScoreTracker.Tests.E2E.Support;

namespace ScoreTracker.Tests.E2E.Http;

[Collection("E2E")]
public sealed class RunLogTests(E2EAppFixture fixture) : IAsyncLifetime
{
    public Task InitializeAsync() => fixture.ResetDatabaseAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    [Trait("Verifies", "RUNLOG-001")]
    [Trait("Verifies", "RUNLOG-002")]
    public async Task AJobRunByHandIsWrittenDownAndSoIsThatItsWorkFinished()
    {
        fixture.Site.GetRequiredService<IRecurringJobManager>().Trigger("process-account-purges");

        var run = await TheEndOf("process-account-purges");

        Assert.Equal((RunKind.Job, RunOutcome.Finished), (run.Kind, run.Outcome));
        Assert.Empty(run.Errors);
    }

    private async Task<RunRecord> TheEndOf(string job)
    {
        await using var scope = fixture.Site.CreateAsyncScope();
        var mediator = scope.ServiceProvider.GetRequiredService<MediatR.IMediator>();
        for (var i = 0; i < 600; i++)
        {
            if ((await mediator.Send(new GetRunsQuery(job, 1))).SingleOrDefault() is { EndedAt: not null } run) return run;
            await Task.Delay(200);
        }

        throw new TimeoutException($"{job} did not end in two minutes.");
    }
}
