using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ScoreTracker.Catalog.Domain.StepReleases;

namespace ScoreTracker.Tests.TestHelpers;

internal sealed class StepReleasesInMemory : IStepChartReleaseRepository
{
    private readonly Dictionary<DateTimeOffset, IReadOnlyList<string>?> _charts = [];

    public List<MetRelease> Met { get; } = [];

    public Task<IReadOnlyList<MetRelease>> GetAll(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<MetRelease>>(Met.ToArray());

    public Task<IReadOnlyList<string>?> GetChartsOfTheLastLoaded(CancellationToken cancellationToken) =>
        Task.FromResult(Met.Where(release => release.LoadedAt != null).MaxBy(release => release.PublishedAt) is { } last ? _charts.GetValueOrDefault(last.PublishedAt) : null);

    public Task<bool> TryBegin(DateTimeOffset publishedAt, int number, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (Met.All(release => release.PublishedAt != publishedAt)) Met.Add(new MetRelease(publishedAt, number, null, null));
        return Task.FromResult(true);
    }

    public Task Finish(DateTimeOffset publishedAt, int number, DateTimeOffset loadedAt, IReadOnlyCollection<string>? charts, CancellationToken cancellationToken)
    {
        _charts[publishedAt] = charts?.ToArray();
        return Put(new MetRelease(publishedAt, number, loadedAt, null));
    }

    public Task Refuse(DateTimeOffset publishedAt, string why, CancellationToken cancellationToken) => Put(Met.Single(release => release.PublishedAt == publishedAt) with { WhyNot = why });

    public Task LetGo(DateTimeOffset publishedAt, CancellationToken cancellationToken) => Task.CompletedTask;

    private Task Put(MetRelease release)
    {
        Met.RemoveAll(other => other.PublishedAt == release.PublishedAt);
        Met.Add(release);
        return Task.CompletedTask;
    }
}
