using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Moq;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.EventCompetition.Application;
using ScoreTracker.EventCompetition.Contracts;
using ScoreTracker.EventCompetition.Contracts.Queries;
using ScoreTracker.EventCompetition.Infrastructure;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class QualifiersBoardSagaTests
{
    private static readonly DateTimeOffset Now = new(2026, 5, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly Uri Photo = new("https://piu.test/qualifiers/secret-shot.png");
    private static readonly Guid Cup = Guid.NewGuid();
    private static readonly Guid Leader = Guid.NewGuid();
    private static readonly Guid Rival = Guid.NewGuid();

    private readonly Chart _napalm = new ChartBuilder().WithSongName("Napalm").WithType(ChartType.Double).WithLevel(22).Build();
    private readonly Chart _badApple = new ChartBuilder().WithSongName("Bad Apple").WithLevel(19).Build();
    private readonly Mock<IQualifiersRepository> _qualifiers = new();
    private readonly Mock<IMediator> _mediator = new();
    private readonly Mock<ICurrentUserAccessor> _reader = new();
    private readonly Mock<IScoreReader> _scores = new();
    private readonly Mock<IChartRepository> _charts = new();

    public QualifiersBoardSagaTests()
    {
        var config = new QualifiersConfiguration([_napalm, _badApple], new Dictionary<Guid, int>(), Name.From("Score"), 0, 2, null, false);
        _qualifiers.Setup(q => q.GetQualifiersConfiguration(Cup, It.IsAny<CancellationToken>())).ReturnsAsync(config);
        _qualifiers.Setup(q => q.GetAllUserQualifiers(Cup, config, It.IsAny<CancellationToken>())).ReturnsAsync([Entry(config, "RIVAL", Rival, _badApple, 950_000), Entry(config, "LEADER", Leader, _napalm, 990_000)]);
        _qualifiers.Setup(q => q.GetRegisteredUsers(Cup, It.IsAny<CancellationToken>())).ReturnsAsync([]);
        _mediator.Setup(m => m.Send(It.IsAny<GetAllTournamentsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<TournamentRecord>());
        _scores.Setup(s => s.GetBestScores(It.IsAny<MixEnum>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        _charts.Setup(c => c.GetCharts(It.IsAny<MixEnum>(), It.IsAny<DifficultyLevel?>(), It.IsAny<ChartType?>(), It.IsAny<IEnumerable<Guid>?>(), It.IsAny<CancellationToken>())).ReturnsAsync([_napalm, _badApple]);
    }

    private static UserQualifiers Entry(QualifiersConfiguration config, string name, Guid player, Chart chart, int score)
    {
        var entry = new UserQualifiers(config, Name.From(name), player, new Dictionary<Guid, UserQualifiers.Submission>());
        entry.AddManualScore(chart.Id, score, Photo, Now);
        return entry;
    }

    private Task<QualifierBoard> BoardAsync(Guid? reader)
    {
        _reader.SetupGet(r => r.IsLoggedIn).Returns(reader != null);
        if (reader is { } id) _reader.SetupGet(r => r.User).Returns(new UserBuilder().WithId(id).WithName("READER").Build());
        return new QualifiersBoardSaga(_qualifiers.Object, _mediator.Object, _reader.Object, FakeDateTime.At(Now).Object, _scores.Object, _charts.Object).Handle(new GetQualifiersBoardQuery(Cup), CancellationToken.None);
    }

    public static TheoryData<string, Guid?> Readers => new() { { "nobody signed in", null }, { "the photo's own player", Leader }, { "the next one on the board", Rival }, { "somebody who isn't on it", Guid.NewGuid() } };

    [Theory]
    [MemberData(nameof(Readers))]
    [Trait("Verifies", "QUAL-013")]
    public async Task TheBoardCarriesNoPhotoToAnybody(string who, Guid? reader)
    {
        var everythingItCarries = JsonSerializer.Serialize(await BoardAsync(reader));

        Assert.Contains("Napalm", everythingItCarries);
        Assert.False(everythingItCarries.Contains("secret-shot", StringComparison.Ordinal), $"{who} is handed the photo: {everythingItCarries}");
    }

    [Fact]
    [Trait("Verifies", "QUAL-002")]
    public async Task SomebodyNotSignedInGetsTheStandingsAndTheWholePool()
    {
        var board = await BoardAsync(null);

        Assert.Equal(["Napalm", "Bad Apple"], board.Configuration.Charts.Select(chart => chart.Song.Name.ToString()));
        Assert.Equal([("LEADER", 990_000d), ("RIVAL", 950_000d)], board.Ranked.Select(entry => (entry.UserName.ToString(), entry.Total)));
        Assert.Equal((null, false, 0), (board.Yours, board.AutoSubmitEnabled, board.SuggestedChartIds.Count));
    }
}
