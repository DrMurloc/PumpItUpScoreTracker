using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using ScoreTracker.EventCompetition.Contracts.Commands;
using ScoreTracker.EventCompetition.Application;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;
using ScoreTracker.EventCompetition.Infrastructure;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class QualifiersSagaTests
{
    private static QualifiersConfiguration Config(IEnumerable<Chart> charts) =>
        new(charts, new Dictionary<Guid, int>(), Name.From("Score"), 0, 1, null, false);

    private static readonly DateTimeOffset ImportedAt = new(2026, 5, 1, 0, 0, 0, TimeSpan.Zero);

    private static Mock<ConsumeContext<ScoreImportCompletedEvent>> ContextOf(ScoreImportCompletedEvent message)
    {
        var ctx = new Mock<ConsumeContext<ScoreImportCompletedEvent>>();
        ctx.SetupGet(c => c.Message).Returns(message);
        ctx.SetupGet(c => c.CancellationToken).Returns(CancellationToken.None);
        return ctx;
    }

    [Fact]
    [Trait("Verifies", "QUAL-015")]
    public async Task SavesQualifiersWhenImportedScoreBeatsPreviousSubmission()
    {
        var chart = new ChartBuilder().WithLevel(20).Build();
        var config = Config(new[] { chart });
        var tournamentId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var existing = new UserQualifiers(config, Name.From("hero"), userId,
            new Dictionary<Guid, UserQualifiers.Submission>());
        existing.AddImportedScore(chart.Id, 900000, ImportedAt);

        var qualifiersRepo = new Mock<IQualifiersRepository>();
        var userRepo = new Mock<IUserReader>();
        var mediator = new Mock<IMediator>();

        qualifiersRepo.Setup(r => r.GetRegisteredTournaments(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { tournamentId });
        qualifiersRepo.Setup(r => r.GetQualifiersConfiguration(tournamentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(config);
        qualifiersRepo.Setup(r => r.GetQualifiers(tournamentId, userId, config, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);

        var saga = new QualifiersSaga(qualifiersRepo.Object, userRepo.Object,
            NullLogger<QualifiersSaga>.Instance, mediator.Object, FakeDateTime.At(ImportedAt).Object);

        var entry = new ScoreImportCompletedEvent.ImportedScore(chart.Id, 950000, "PerfectGame", false);
        var message = ScoreImportCompletedEvent.Create(new DateTimeOffset(2026, 5, 1, 0, 0, 0, TimeSpan.Zero), ScoreImportCompletedEvent.OfficialImportSource, userId, MixEnum.Phoenix, new[] { entry });

        await saga.Consume(ContextOf(message).Object);

        mediator.Verify(m => m.Send(
                It.Is<SaveQualifiersCommand>(c =>
                    c.TournamentId == tournamentId && c.Qualifiers.Submissions[chart.Id].Score == (PhoenixScore)950000),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    [Trait("Verifies", "QUAL-015")]
    public async Task DoesNotSaveWhenImportedScoreIsNotBetter()
    {
        var chart = new ChartBuilder().WithLevel(20).Build();
        var config = Config(new[] { chart });
        var tournamentId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var existing = new UserQualifiers(config, Name.From("hero"), userId,
            new Dictionary<Guid, UserQualifiers.Submission>());
        existing.AddImportedScore(chart.Id, 950000, ImportedAt);

        var qualifiersRepo = new Mock<IQualifiersRepository>();
        var userRepo = new Mock<IUserReader>();
        var mediator = new Mock<IMediator>();

        qualifiersRepo.Setup(r => r.GetRegisteredTournaments(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { tournamentId });
        qualifiersRepo.Setup(r => r.GetQualifiersConfiguration(tournamentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(config);
        qualifiersRepo.Setup(r => r.GetQualifiers(tournamentId, userId, config, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);

        var saga = new QualifiersSaga(qualifiersRepo.Object, userRepo.Object,
            NullLogger<QualifiersSaga>.Instance, mediator.Object, FakeDateTime.At(ImportedAt).Object);

        var entry = new ScoreImportCompletedEvent.ImportedScore(chart.Id, 800000, "PerfectGame", false);
        var message = ScoreImportCompletedEvent.Create(new DateTimeOffset(2026, 5, 1, 0, 0, 0, TimeSpan.Zero), ScoreImportCompletedEvent.OfficialImportSource, userId, MixEnum.Phoenix, new[] { entry });

        await saga.Consume(ContextOf(message).Object);

        mediator.Verify(m => m.Send(It.IsAny<SaveQualifiersCommand>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "QUAL-015")]
    public async Task CreatesNewQualifiersEntryWhenUserHasNoneAndUserLookupSucceeds()
    {
        var chart = new ChartBuilder().WithLevel(20).Build();
        var config = Config(new[] { chart });
        var tournamentId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var user = new UserBuilder().WithId(userId).WithName("hero").Build();

        var qualifiersRepo = new Mock<IQualifiersRepository>();
        var userRepo = new Mock<IUserReader>();
        var mediator = new Mock<IMediator>();

        qualifiersRepo.Setup(r => r.GetRegisteredTournaments(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { tournamentId });
        qualifiersRepo.Setup(r => r.GetQualifiersConfiguration(tournamentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(config);
        qualifiersRepo.Setup(r => r.GetQualifiers(tournamentId, userId, config, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserQualifiers?)null);
        userRepo.Setup(r => r.GetUser(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        var saga = new QualifiersSaga(qualifiersRepo.Object, userRepo.Object,
            NullLogger<QualifiersSaga>.Instance, mediator.Object, FakeDateTime.At(ImportedAt).Object);

        var entry = new ScoreImportCompletedEvent.ImportedScore(chart.Id, 900000, "PerfectGame", false);
        var message = ScoreImportCompletedEvent.Create(new DateTimeOffset(2026, 5, 1, 0, 0, 0, TimeSpan.Zero), ScoreImportCompletedEvent.OfficialImportSource, userId, MixEnum.Phoenix, new[] { entry });

        await saga.Consume(ContextOf(message).Object);

        mediator.Verify(m => m.Send(
                It.Is<SaveQualifiersCommand>(c =>
                    c.TournamentId == tournamentId && c.Qualifiers.UserId == userId &&
                    c.Qualifiers.Submissions[chart.Id].Score == (PhoenixScore)900000),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task SkipsTournamentWhenUserLookupFailsForNewEntry()
    {
        var chart = new ChartBuilder().WithLevel(20).Build();
        var config = Config(new[] { chart });
        var tournamentId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var qualifiersRepo = new Mock<IQualifiersRepository>();
        var userRepo = new Mock<IUserReader>();
        var mediator = new Mock<IMediator>();

        qualifiersRepo.Setup(r => r.GetRegisteredTournaments(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { tournamentId });
        qualifiersRepo.Setup(r => r.GetQualifiersConfiguration(tournamentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(config);
        qualifiersRepo.Setup(r => r.GetQualifiers(tournamentId, userId, config, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserQualifiers?)null);
        userRepo.Setup(r => r.GetUser(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        var saga = new QualifiersSaga(qualifiersRepo.Object, userRepo.Object,
            NullLogger<QualifiersSaga>.Instance, mediator.Object, FakeDateTime.At(ImportedAt).Object);

        var entry = new ScoreImportCompletedEvent.ImportedScore(chart.Id, 900000, "PerfectGame", false);
        var message = ScoreImportCompletedEvent.Create(new DateTimeOffset(2026, 5, 1, 0, 0, 0, TimeSpan.Zero), ScoreImportCompletedEvent.OfficialImportSource, userId, MixEnum.Phoenix, new[] { entry });

        await saga.Consume(ContextOf(message).Object);

        mediator.Verify(m => m.Send(It.IsAny<SaveQualifiersCommand>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
