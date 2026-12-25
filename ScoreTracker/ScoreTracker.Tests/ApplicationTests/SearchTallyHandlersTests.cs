using System;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using ScoreTracker.Catalog.Application;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Commands;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Catalog.Domain;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class SearchTallyHandlersTests
{
    private readonly Mock<ISearchTallyRepository> _tallies = new();

    [Theory]
    [InlineData("2027-01-12T21:40:00+00:00", 12)]
    [InlineData("2027-01-12T21:40:00-05:00", 13)]
    [InlineData("2027-01-12T01:40:00+02:00", 11)]
    [Trait("Verifies", "SEARCH-027")]
    public async Task ASearchAddsOneToItsUtcDay(string now, int day)
    {
        await new CountSearchHandler(_tallies.Object, FakeDateTime.At(DateTimeOffset.Parse(now)).Object)
            .Handle(new CountSearchCommand(SearchEnd.LeftWithNothing, true, true), CancellationToken.None);

        _tallies.Verify(t => t.Increment(new DateOnly(2027, 1, day), SearchEnd.LeftWithNothing, true, true,
            It.IsAny<CancellationToken>()), Times.Once);
        _tallies.VerifyNoOtherCalls();
    }

    [Fact]
    [Trait("Verifies", "SEARCH-028")]
    public async Task TheLastThirtyDaysAreCountedForPhonesAndForDesktops()
    {
        _tallies.Setup(t => t.GetTotalsSince(new DateOnly(2027, 1, 2), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new SearchTally(SearchEnd.Taken, false, true, 100),
                new SearchTally(SearchEnd.LeftWithAnswers, true, true, 20),
                new SearchTally(SearchEnd.LeftWithNothing, false, true, 7),
                new SearchTally(SearchEnd.LeftWithNothing, true, true, 5),
                new SearchTally(SearchEnd.Taken, true, false, 3)
            });

        var counts = await new GetSearchCountsHandler(_tallies.Object,
                FakeDateTime.At(new DateTimeOffset(2027, 1, 31, 12, 0, 0, TimeSpan.Zero)).Object)
            .Handle(new GetSearchCountsQuery(), CancellationToken.None);

        Assert.Equal(new[] { new SearchCountRecord(true, 132, 12, 5), new SearchCountRecord(false, 3, 0, 0) }, counts);
    }
}
