using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class GetFilterOptionsHandlerTests : FilterHandlerTestBase
{
    private readonly Chart _slam = AChart("Slam", 18);

    public GetFilterOptionsHandlerTests()
    {
        Charts.Setup(c => c.GetSongNames(It.IsAny<Name>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Name, Name>());
        Seed(_slam, AChart("Slam", 20), AChart("Bee", 18), AChart("Wire", 18, more: chart => chart.WithSongType(SongType.Remix)));
    }

    [Theory]
    [InlineData(null, 4, 3, 1)]
    [InlineData("slam", 2, 2, 0)]
    [InlineData("s18", 3, 2, 1)]
    [InlineData("nobody", 0, 0, 0)]
    public async Task TheNumbersAreThoseOfTheListWithWhatIsTypedInItsSearch(string? typed, int all, int arcade, int remixes)
    {
        var options = await OptionsHandler().Handle(new GetFilterOptionsQuery(MixEnum.Phoenix2, null, "") { PlainSearch = typed }, CancellationToken.None);
        var help = await HelpHandler().Handle(new GetPqlHelpQuery(MixEnum.Phoenix2, null, "songType = ", 11) { PlainSearch = typed }, CancellationToken.None);

        Assert.Equal(all, options.Count);
        Assert.Equal([arcade, 0, 0, remixes], options.Choices.Single(choices => choices.Kind == FilterKind.SongType).All.Select(choice => choice.Count));
        Assert.Equal((all, arcade, remixes), (help.Count, CountOf("'Arcade'"), CountOf("'Remix'")));

        int CountOf(string value) => help.List!.Groups.SelectMany(group => group.Offers).Single(offer => offer.Main == value).Count!.Value;
    }

    [Fact]
    public async Task WhatThePlayerDidElsewhereAndWhatTheySavedIsReadOnceItsPartIsOpen()
    {
        SeedBests(MixEnum.Phoenix2, PlayerOne, new RecordedPhoenixScore(_slam.Id, 950_000, PhoenixPlate.FairGame, false, Morning));
        await OptionsHandler().Handle(new GetFilterOptionsQuery(MixEnum.Phoenix2, PlayerOne, "") { Open = [FilterPart.YourScores, FilterPart.SongType] }, CancellationToken.None);

        Scores.Verify(s => s.GetBestScores(MixEnum.Phoenix2, PlayerOne, It.IsAny<CancellationToken>()), Times.Once);
        Scores.Verify(s => s.GetLegacyBests(It.IsAny<IReadOnlyCollection<MixEnum>>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        Lists.Verify(l => l.GetSavedChartsByUser(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        Pools.Verify(p => p.GetChartsInPool(It.IsAny<MixEnum>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);

        await OptionsHandler().Handle(new GetFilterOptionsQuery(MixEnum.Phoenix2, PlayerOne, "") { Open = [FilterPart.GradePlateAndLists, FilterPart.OtherMixes] }, CancellationToken.None);

        Scores.Verify(s => s.GetLegacyBests(It.IsAny<IReadOnlyCollection<MixEnum>>(), PlayerOne, It.IsAny<CancellationToken>()), Times.Once);
        Lists.Verify(l => l.GetSavedChartsByUser(PlayerOne, It.IsAny<CancellationToken>()), Times.Once);
        Pools.Verify(p => p.GetChartsInPool(MixEnum.Phoenix2, PlayerOne, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task APressAboutThePlayerCountsThemThoughItsPartWasShutMeanwhile()
    {
        var chart = AChart("Odin", 22);
        Seed(chart);
        SeedLetters(MixEnum.XX);

        var options = await OptionsHandler().Handle(new GetFilterOptionsQuery(MixEnum.Phoenix2, PlayerOne, "level = S22")
            { Press = new FilterPress(FilterKind.PassedOn, "passedOn <> none"), Open = [] }, CancellationToken.None);

        Assert.Equal(("level = S22 and passedOn <> none", 0), (options.Filter, options.Count));
    }
}
