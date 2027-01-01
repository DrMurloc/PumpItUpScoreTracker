using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Events;
using ScoreTracker.Catalog.Contracts.Messages;
using ScoreTracker.Catalog.Domain.StepReleases;
using ScoreTracker.Catalog.Wiring;
using ScoreTracker.Domain.SecondaryPorts;

namespace ScoreTracker.Catalog.Application;

internal sealed class StepChartSaga(StepChartDesk desk, IGitHubClient gitHub, StepChartReleases releases, IChartRepository charts, IDateTimeOffsetAccessor clock, IMediator mediator, IOptions<StepFilesConfiguration> configuration, ILogger<StepChartSaga> logger)
    : IConsumer<LookForStepFilesCommand>, IConsumer<WorkOutStepChartsCommand>, IConsumer<FindStepChartReleaseCommand>
{
    private const int HoursAtMost = 3;

    private static readonly IReadOnlyList<(StepChartStep Step, string OnGitHub)> StepsOnGitHub =
    [
        (StepChartStep.Files, "Take the new step files"), (StepChartStep.Analysis, "Work out feet, skills and lookalikes"), (StepChartStep.Comparison, "Compare with the release before")
    ];

    public Task Consume(ConsumeContext<LookForStepFilesCommand> context) => Look(context.CancellationToken);

    public async Task Consume(ConsumeContext<WorkOutStepChartsCommand> context)
    {
        if (desk.IsWorkOpen) return;
        if (desk.Now.Found == null) await Look(context.CancellationToken);
        if (!desk.TryWork(clock.Now)) return;
        try
        {
            await Changed();
            await context.Publish(new LoadStepChartReleaseCommand(await WorkOut(context.CancellationToken)), context.CancellationToken);
        }
        catch (Exception e)
        {
            await Say(work => work with { StoppedBy = e.GetBaseException().Message.Split('\n')[0] });
            throw;
        }
    }

    public async Task Consume(ConsumeContext<FindStepChartReleaseCommand> context)
    {
        if (desk.IsWorkOpen) return;
        try
        {
            var published = await gitHub.GetReleases(context.CancellationToken);
            if (await releases.NextOf(published, context.CancellationToken) is { } release) await context.Publish(new LoadStepChartReleaseCommand(release), context.CancellationToken);
        }
        catch (GitHubIsBusyException e)
        {
            logger.LogWarning("Nobody knows whether a new release of step charts is out. {Why}", e.Message);
        }
    }

    private async Task Look(CancellationToken cancellationToken)
    {
        if (!desk.TryLook(clock.Now)) return;
        try
        {
            await Changed();
            await Compare(cancellationToken);
        }
        catch (Exception e)
        {
            desk.EndLook(look => look with { StoppedBy = e.GetBaseException().Message });
            throw;
        }
        finally
        {
            await Changed();
        }
    }

    private async Task Compare(CancellationToken cancellationToken)
    {
        var collection = await gitHub.GetCollection(cancellationToken);
        var songs = new SongsOfAnUpdate(await charts.GetCatalog(cancellationToken));
        var found = StepFolder.NewSongs(collection.Files, await gitHub.GetRepositoryFiles(cancellationToken));
        if (found.Count > 0) desk.Found(songs.Among(found));
        else desk.EndLook(look => look with { Nothing = new NoNewStepFiles(songs.Newest(StepFolder.SongsIn(collection.Files)), collection.Day) });
    }

    private async Task<StepChartRelease> WorkOut(CancellationToken cancellationToken)
    {
        if (!gitHub.HasToken) throw new InvalidOperationException("The site has no token for GitHub (StepFiles:GitHubToken).");
        if (await gitHub.GetOpenRun(cancellationToken) is { } open)
        {
            await Say(work => work with { OnGitHub = open.Page });
            throw new InvalidOperationException("GitHub is working step charts out already. What it makes loads by itself, at 20 past the hour.");
        }

        var last = clock.Now.AddHours(HoursAtMost);
        var run = await gitHub.StartRun(cancellationToken);
        await Say(work => work with { OnGitHub = run.Page });
        run = await Wait(last, () => Follow(run, cancellationToken), $"GitHub hasn’t finished after {HoursAtMost} hours.\n{run.Page}", cancellationToken);
        var release = await Wait(last, () => PublishedSince(run.CreatedAt, cancellationToken), $"GitHub has finished, and no release of it is there.\n{run.Page}", cancellationToken);
        var numbers = await gitHub.GetNumbers(release, cancellationToken);
        await Say(work => work with { Release = numbers });
        return release;
    }

    private async Task<GitHubRun?> Follow(GitHubRun started, CancellationToken cancellationToken)
    {
        var run = await gitHub.GetRun(started.Id, cancellationToken);
        var step = run.Worked ? StepChartStep.Loading : StepsOnGitHub.Where(each => !run.Steps.Any(done => done.Name == each.OnGitHub && done.IsDone)).Select(each => (StepChartStep?)each.Step).FirstOrDefault() ?? StepChartStep.Loading;
        if (step > desk.Now.Work!.Step) await Say(work => work with { Step = step });
        if (run.Worked) return run;
        if (!run.IsOver) return null;
        throw new InvalidOperationException($"{(run.Steps.FirstOrDefault(each => each.IsBroken) is { } broken ? $"“{broken.Name}” failed on GitHub" : $"GitHub stopped it: {run.Conclusion?.Replace('_', ' ')}")}.\n{run.Page}");
    }

    private async Task<StepChartRelease?> PublishedSince(DateTimeOffset began, CancellationToken cancellationToken) => (await gitHub.GetReleases(cancellationToken)).Where(release => release.PublishedAt >= began).MaxBy(release => release.PublishedAt);

    private async Task<T> Wait<T>(DateTimeOffset last, Func<Task<T?>> ask, string otherwise, CancellationToken cancellationToken) where T : class
    {
        while (true)
        {
            await Task.Delay(configuration.Value.BetweenQuestions, cancellationToken);
            try
            {
                if (await ask() is { } answer) return answer;
            }
            catch (Exception e) when (e is GitHubIsBusyException or HttpRequestException { StatusCode: null or >= System.Net.HttpStatusCode.InternalServerError })
            {
                logger.LogWarning("GitHub is asked again in a moment. {Why}", e.Message);
            }

            if (clock.Now >= last) throw new InvalidOperationException(otherwise);
        }
    }

    private Task Say(Func<StepChartWorkRecord, StepChartWorkRecord> further)
    {
        desk.Write(further);
        return Changed();
    }

    private Task Changed() => mediator.Publish(new StepChartsChangedEvent());
}
