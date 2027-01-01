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
    [Trait("Verifies", "CHLIST-017")]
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

    public static TheoryData<string> Filters =>
    [
        "", "level = S18", "songType = 'Remix' and level >= 18", "passed = false", "level = S18 and passed = true", "(level = S20 or passed = true) and songType <> 'Remix'", "level = S18 and pas", "mkae = 5", "level = S18 and savedIn = 'To Do'",
        "passedOn = none and not (song contains 'slam')", "version = '9.99.9'"
    ];

    [Theory]
    [Trait("Verifies", "CHLIST-015")]
    [Trait("Verifies", "CHLIST-017")]
    [MemberData(nameof(Filters))]
    public async Task TheListTheDrawerAndTheFieldNeverSayDifferentNumbersForTheSameQuestion(string filter)
    {
        SeedBests(MixEnum.Phoenix2, PlayerOne, new RecordedPhoenixScore(_slam.Id, 950_000, PhoenixPlate.FairGame, false, Morning));
        foreach (var player in new Guid?[] { PlayerOne, null })
        foreach (var typed in new[] { null, "slam", "s18", "salm", "nobody" })
        {
            var list = await ListHandler().Handle(new GetChartListQuery(MixEnum.Phoenix2, player) { Filter = filter, Text = typed, Page = 1, PageSize = 24 }, CancellationToken.None);
            var options = await OptionsHandler().Handle(new GetFilterOptionsQuery(MixEnum.Phoenix2, player, filter) { PlainSearch = typed }, CancellationToken.None);
            var help = await HelpHandler().Handle(new GetPqlHelpQuery(MixEnum.Phoenix2, player, filter) { PlainSearch = typed, OffersEveryMix = true }, CancellationToken.None);

            Assert.Equal((list.Count, list.IsWhole), (options.Count, options.IsWhole));
            Assert.Equal(list.Conditions.Select(condition => (condition.Text, condition.Without, condition.CountWithout)), options.Conditions.Select(condition => (condition.Text, condition.Without, condition.CountWithout)));
            if (list.WrittenFilter.Length > 0 || list.IsWhole) Assert.Equal(list.Count, help.Count);
        }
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

    [Theory]
    [Trait("Verifies", "CHLIST-017")]
    [InlineData("level = S18", "everLevel = S18", false, 1)]
    [InlineData("songType = 'Arcade' and level = S18 and song <> 'Bee'", "songType = 'Arcade' and everLevel = S18 and song <> 'Bee'", false, 1)]
    [InlineData("everLevel = S18 and song <> 'Bee'", "level = S18 and song <> 'Bee'", true, 1)]
    [InlineData("level = S20", null, false, 0)]
    [InlineData("song = 'Love'", null, false, 0)]
    [InlineData("level = S18 and mkae = 5", null, false, 0)]
    public async Task ALevelOffersTheChartsThatHadItOnceWithHowManyThatAdds(string filter, string? turned, bool isOn, int adds)
    {
        SeedLove();

        foreach (var mixes in new[] { [MixEnum.Phoenix2], Enum.GetValues<MixEnum>() })
        {
            var options = await OptionsHandler().Handle(new GetFilterOptionsQuery(mixes, null, filter), CancellationToken.None);
            var offered = options.Choices.SingleOrDefault(choices => choices.Kind == FilterKind.EverLevel)?.All.Single();

            Assert.Equal((turned, isOn, adds), (offered?.Pql, offered?.IsOn ?? false, offered?.Count ?? 0));
            if (turned == null) continue;
            var pressed = await OptionsHandler().Handle(new GetFilterOptionsQuery(mixes, null, filter) { Press = new FilterPress(FilterKind.EverLevel, null) }, CancellationToken.None);
            Assert.Equal((turned, options.Count + (isOn ? -adds : adds)), (pressed.Filter, pressed.Count));
            Assert.All(pressed.Conditions.Where(condition => condition.Text.Contains("evel", StringComparison.Ordinal)), condition => Assert.Equal(FilterPart.Level, condition.SaidIn));
        }
    }

    [Fact]
    [Trait("Verifies", "CHLIST-017")]
    public async Task TheMapStaysLitAndGoesOnWritingOnceEveryLevelAChartHadCounts()
    {
        SeedLove();
        var s18 = new FilterLevel(ChartTypeCategory.Single, 18);

        var options = await OptionsHandler().Handle(new GetFilterOptionsQuery(MixEnum.Phoenix2, null, "everLevel = S18"), CancellationToken.None);
        var more = await OptionsHandler().Handle(new GetFilterOptionsQuery(MixEnum.Phoenix2, null, "everLevel = S18") { Levels = [s18, new FilterLevel(ChartTypeCategory.Single, 20)] }, CancellationToken.None);

        Assert.Equal([s18], options.Folders.Where(folder => folder.IsLit).Select(folder => folder.Level));
        Assert.Equal([3, 1, 1], options.Folders.Select(folder => folder.Left));
        Assert.Equal(("everLevel in (S18, S20)", 5), (more.Filter, more.Count));
    }

    private void SeedLove()
    {
        var love = AChart("Love", 18, MixEnum.XX);
        Seed(love, love with { Mix = MixEnum.Phoenix2, Level = 19 });
    }
}
