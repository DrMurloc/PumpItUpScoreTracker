using ScoreTracker.WeeklyChallenge.Wiring;
using ScoreTracker.Catalog.Wiring;
using ScoreTracker.ChartIntelligence.Wiring;
using ScoreTracker.Communities.Wiring;
using ScoreTracker.EventCompetition.Wiring;
using ScoreTracker.Identity.Wiring;
using ScoreTracker.PlayerProgress.Wiring;
using ScoreTracker.OfficialMirror.Wiring;
using System;
using System.Linq;
using MassTransit;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.CompositionRoot;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.ScoreLedger.Application;
using ScoreTracker.ScoreLedger.Wiring;
using ScoreTracker.WeeklyChallenge.Application;
using ScoreTracker.WeeklyChallenge.Contracts.Commands;
using Xunit;

namespace ScoreTracker.Tests.ArchitectureTests;

/// <summary>
///     Vertical-assembly ratchets (docs/ARCHITECTURE.md): within a vertical, only Contracts/ (the
///     published surface) and Wiring/ (the AddXxx DI extension + EF model contribution)
///     are public; everything else is internal and reachable only through those.
///     Rules are added per extracted vertical and never removed.
/// </summary>
public sealed class VerticalBoundaryTests
{
    public static TheoryData<string> Verticals()
    {
        var data = new TheoryData<string>();
        foreach (var assembly in VerticalAssemblies.All()) data.Add(assembly.GetName().Name!);
        return data;
    }

    [Theory]
    [MemberData(nameof(Verticals))]
    public void VerticalPublicSurfaceIsContractsAndWiringOnly(string root)
    {
        var assembly = VerticalAssemblies.All().Single(a => a.GetName().Name == root);
        var offenders = assembly.GetTypes()
            .Where(t => t.IsPublic)
            .Where(t => t.Namespace == null
                        || (!t.Namespace.StartsWith(root + ".Contracts", StringComparison.Ordinal)
                            && t.Namespace != root + ".Wiring"))
            .Select(t => t.FullName)
            .ToArray();

        Assert.True(offenders.Length == 0,
            $"Only Contracts/ and Wiring/ may be public in {root}: {string.Join(", ", offenders)}");
    }

    [Fact]
    public void MassTransitDiscoversTheOfficialMirrorsInternalConsumers()
    {
        var services = new ServiceCollection();
        services.AddMassTransit(x =>
        {
            x.AddOfficialMirrorConsumers();
            x.UsingInMemory((context, cfg) => cfg.ConfigureEndpoints(context));
        });

        Assert.Contains(services,
            d => d.ServiceType == typeof(ScoreTracker.OfficialMirror.Application.LeaderboardSweepSaga));
        Assert.Contains(services,
            d => d.ServiceType == typeof(ScoreTracker.OfficialMirror.Application.OfficialDigestFeedSaga));
        Assert.Contains(services,
            d => d.ServiceType
                 == typeof(ScoreTracker.OfficialMirror.Application.RecoverInterruptedImportsConsumer));
        Assert.Contains(services,
            d => d.ServiceType == typeof(ScoreTracker.OfficialMirror.Application.RunOfficialImportConsumer));
    }

    [Fact]
    public void MassTransitDiscoversTheCatalogsInternalConsumers()
    {
        var services = new ServiceCollection();
        services.AddMassTransit(x =>
        {
            x.AddCatalogConsumers();
            x.UsingInMemory((context, cfg) => cfg.ConfigureEndpoints(context));
        });

        Assert.Contains(services,
            d => d.ServiceType == typeof(Catalog.Application.PiuCenterCrawlSaga));
    }

    [Fact]
    public void MassTransitDiscoversTheChartIntelligencesInternalConsumers()
    {
        var services = new ServiceCollection();
        services.AddMassTransit(x =>
        {
            x.AddChartIntelligenceConsumers();
            x.UsingInMemory((context, cfg) => cfg.ConfigureEndpoints(context));
        });

        Assert.Contains(services,
            d => d.ServiceType == typeof(ScoreTracker.ChartIntelligence.Application.TierListSaga));
        Assert.Contains(services,
            d => d.ServiceType == typeof(ScoreTracker.ChartIntelligence.Application.ScoringDifficultySaga));
        Assert.Contains(services,
            d => d.ServiceType == typeof(ScoreTracker.ChartIntelligence.Application.ChartSimilaritySaga));
    }

    [Fact]
    public void MassTransitDiscoversTheWeeklyChallengesInternalConsumers()
    {
        var services = new ServiceCollection();
        services.AddMassTransit(x =>
        {
            x.AddWeeklyChallengeConsumers();
            x.UsingInMemory((context, cfg) => cfg.ConfigureEndpoints(context));
        });

        Assert.Contains(services,
            d => d.ServiceType == typeof(ScoreTracker.WeeklyChallenge.Application.WeeklyTournamentSaga));
        Assert.Contains(services,
            d => d.ServiceType == typeof(ScoreTracker.WeeklyChallenge.Application.DailyStepSaga));
    }

    [Fact]
    public void MassTransitDiscoversThePlayerProgressInternalConsumers()
    {
        var services = new ServiceCollection();
        services.AddMassTransit(x =>
        {
            x.AddPlayerProgressConsumers();
            x.UsingInMemory((context, cfg) => cfg.ConfigureEndpoints(context));
        });

        Assert.Contains(services,
            d => d.ServiceType == typeof(ScoreTracker.PlayerProgress.Application.PlayerRatingSaga));
        Assert.Contains(services,
            d => d.ServiceType == typeof(ScoreTracker.PlayerProgress.Application.TitleSaga));
        Assert.Contains(services,
            d => d.ServiceType == typeof(ScoreTracker.PlayerProgress.Application.PlayerHistorySaga));
    }

    [Fact]
    public void MassTransitDiscoversTheCommunitiesInternalConsumers()
    {
        var services = new ServiceCollection();
        services.AddMassTransit(x =>
        {
            x.AddCommunitiesConsumers();
            x.UsingInMemory((context, cfg) => cfg.ConfigureEndpoints(context));
        });

        Assert.Contains(services,
            d => d.ServiceType == typeof(ScoreTracker.Communities.Application.CommunitySaga));
        Assert.Contains(services,
            d => d.ServiceType == typeof(ScoreTracker.Communities.Application.DiscordFeedSaga));
    }

    [Fact]
    public void MassTransitDiscoversTheEventCompetitionsInternalConsumers()
    {
        var services = new ServiceCollection();
        services.AddMassTransit(x =>
        {
            x.AddEventCompetitionConsumers();
            x.UsingInMemory((context, cfg) => cfg.ConfigureEndpoints(context));
        });

        Assert.Contains(services,
            d => d.ServiceType == typeof(ScoreTracker.EventCompetition.Application.QualifiersSaga));
        Assert.Contains(services,
            d => d.ServiceType == typeof(ScoreTracker.EventCompetition.Application.MarchOfMurlocsHandler));
    }

    [Fact]
    public void MassTransitDiscoversTheScoreLedgersInternalConsumers()
    {
        var services = new ServiceCollection();
        services.AddMassTransit(x =>
        {
            x.AddScoreLedgerConsumers();
            x.UsingInMemory((context, cfg) => cfg.ConfigureEndpoints(context));
        });

        Assert.Contains(services, d => d.ServiceType == typeof(UpdatePhoenixRecordHandler));
        Assert.Contains(services, d => d.ServiceType == typeof(SessionRecoverySaga));
        Assert.Contains(services, d => d.ServiceType == typeof(BackfillMaxCombosConsumer));
    }

    [Fact]
    public void MediatRDiscoversAVerticalsInternalHandlers()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddMemoryCache();
        services.AddMediatR(o =>
            o.RegisterServicesFromAssemblies(typeof(RegisterWeeklyChartScoreCommand).Assembly));
        services.AddTransient(_ => new Mock<IBus>().Object);
        services.AddTransient(_ => new Mock<IChartRepository>().Object);
        services.AddTransient(_ => new Mock<IWeeklyTournamentRepository>().Object);
        services.AddTransient(_ => new Mock<IPlayerStatsReader>().Object);
        services.AddTransient(_ => new Mock<IUserReader>().Object);
        services.AddTransient(_ => new Mock<IDateTimeOffsetAccessor>().Object);
        services.AddTransient(_ => new Mock<IRandomNumberGenerator>().Object);
        services.AddSingleton<FinishedWeeks>();
        using var provider = services.BuildServiceProvider();

        var handler = provider.GetService<IRequestHandler<RegisterWeeklyChartScoreCommand>>();

        Assert.NotNull(handler);
    }
}
