using MediatR;
using Microsoft.AspNetCore.WebUtilities;
using Moq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using ScoreTracker.Web.Services;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class ChartListAddressTests
{
    private readonly Mock<IMediator> _mediator = new();
    private readonly ChartListAddressReader _reader;

    public ChartListAddressTests()
    {
        var clock = new Mock<IDateTimeOffsetAccessor>();
        clock.SetupGet(c => c.Now).Returns(new DateTimeOffset(2026, 12, 31, 23, 0, 0, TimeSpan.Zero));
        _reader = new ChartListAddressReader(_mediator.Object, clock.Object);
        foreach (var mix in Enum.GetValues<MixEnum>()) Seed(mix, []);
        Seed(MixEnum.Phoenix2, ["1.00.0", "1.01.0", "1.02.0", "1.03.0"], A(ChartType.Single, 20), A(ChartType.Double, 20), A(ChartType.CoOp, 2), A(ChartType.CoOp, 3));
        Seed(MixEnum.XX, ["1.00.0", "2.08.0"], A(ChartType.Single, 20, seconds: 0), A(ChartType.Double, 20), A(ChartType.DoublePerformance, 21));
        Seed(MixEnum.Infinity, ["1.10"], A(ChartType.Single, 16), A(ChartType.CoOp, 4), A(ChartType.CoOp, 16, players: 2), A(ChartType.CoOp, 18, players: 2));
        Seed(MixEnum.Prex3, ["Release"], A(ChartType.Single, 9, slot: LegacySlot.Crazy), A(ChartType.Single, 6, slot: LegacySlot.Hard));
    }

    [Theory]
    [InlineData("LevelMin=20&LevelMax=22", "level between 20-22")]
    [InlineData("LevelMin=20", "level >= 20")]
    [InlineData("LevelMin=1&LevelMax=29", null)]
    [InlineData("Difficulty=20&ChartType=Double", "level = D20")]
    [InlineData("LevelMin=20&LevelMax=22&Type=single", "level between S20-S22")]
    [InlineData("LevelMin=20&Type=Double,HalfDouble", "level >= 20 and type in ('Double', 'Half-Double')")]
    [InlineData("LevelMax=10", "level in (1-10, CoOp)")]
    [InlineData("LevelMin=3&LevelMax=4", "level in (3-4, CoOp3-CoOp4)")]
    [InlineData("LevelMax=3&Type=Single,CoOp", "level in (1-3, CoOp2-CoOp3) and type in ('Single', 'Co-op')")]
    [InlineData("LevelMin=3&Type=CoOp", "level >= CoOp3")]
    [InlineData("LevelMin=20&Type=CoOp", "level >= 20 and type = 'Co-op'")]
    [InlineData("LevelMin=22&LevelMax=20", "level >= 22 and level <= 20")]
    [InlineData("LevelMin=40", "level > 29")]
    [InlineData("LevelMax=0", "level < 1")]
    [InlineData("Type=Single,HalfDouble", "type in ('Single', 'Half-Double')")]
    [InlineData("Type=CoOp&CoOp=3,2", "level in (CoOp2, CoOp3)")]
    [InlineData("CoOp=2,3&LevelMin=3", "level = CoOp3")]
    [InlineData("CoOp=2&LevelMin=20", "level = CoOp2 and level >= 20")]
    [InlineData("CoOp=2&Type=Single", "level = CoOp2 and type = 'Single'")]
    [InlineData("SongType=ShortCut,Remix", "songType in ('Short Cut', 'Remix')")]
    [InlineData("Channel=KPop,xross", "channel in ('K-Pop', 'Xross')")]
    [InlineData("Channel=1", "channel = 'K-Pop'")]
    [InlineData("Artist=BanYa,D'AAMC", "artist in ('BanYa', 'D''AAMC')")]
    [InlineData("SongArtist=BanYa&StepArtist=FEFEMZ", "artist = 'BanYa' and stepArtist = 'FEFEMZ'")]
    [InlineData("BpmMin=150&BpmMax=180", "bpm between 150-180")]
    [InlineData("BpmMin=180&BpmMax=150", "bpm >= 180 and bpm <= 150")]
    [InlineData("BpmMin=-5&BpmMax=150.125", "bpm >= -5 and bpm <= 150.12")]
    [InlineData("NpsMin=7.5", "nps >= 7.5")]
    [InlineData("NoteMax=1200", "noteCount <= 1200")]
    [InlineData("SlMin=21&SlMax=21", "scoringLevel = 21")]
    [InlineData("DurMin=90&DurMax=130", "duration between 1:30-2:10")]
    [InlineData("DurMax=130", "duration <= 2:10")]
    [InlineData("DurMin=0&DurMax=130", "duration <= 2:10")]
    [InlineData("DurMax=-1", "duration < 0:00")]
    [InlineData("Badges=twists,bracket_twist", "skill in ('Bracket Twists', 'Twists')")]
    [InlineData("DebutMix=XX", "debutMix = 'XX'")]
    [InlineData("DebutMix=Prex3,nxabsolute", "debutMix in ('Prex 3', 'NXA')")]
    [InlineData("Version=1.02.0", "version = '1.02.0'")]
    [InlineData("Version=1.01.0,1.00.0", "version <= '1.01.0'")]
    [InlineData("Version=1.01.0,1.02.0", "version in ('1.01.0', '1.02.0')")]
    [InlineData("Version=2.08.0", "version = '2.08.0'")]
    [InlineData("Debut=1", "debut = true")]
    [InlineData("PassDiff=Hard,VeryHard&ScoreDiff=Overrated", "passDifficulty in ('Hard', 'Very Hard') and scoreDifficulty = 'Overrated'")]
    [InlineData("State=Unplayed", "played = false")]
    [InlineData("State=Played", "played = true")]
    [InlineData("State=Passed,Played", "played = true")]
    [InlineData("State=Passed", "passed = true")]
    [InlineData("State=Failed", "played = true and passed = false")]
    [InlineData("State=Failed,Unplayed", "passed = false")]
    [InlineData("State=Passed,Unplayed&Debut=1", "debut = true and (played = false or passed = true)")]
    [InlineData("State=Played,Unplayed", null)]
    [InlineData("ScoreState=passed", "passed = true")]
    [InlineData("ScoreState=broken", "played = true and passed = false")]
    [InlineData("ScoreState=notpassed", "played = true and passed = false")]
    [InlineData("ScoreState=ungraded", "played = false")]
    [InlineData("PhxPlate=PerfectGame,UltimateGame", "plate in ('UG', 'PG')")]
    [InlineData("PhxMin=950000&PhxMax=980000", "score between 950000-980000")]
    [InlineData("PhxGrade=AAPlus", "grade >= 'AA+'")]
    [InlineData("LegGrade=S", "grade >= 'S'")]
    [InlineData("LegGrade=S&PhxMin=900000", "score >= 900000")]
    [InlineData("RecFrom=2026-12-01", "recordedDays <= 30")]
    [InlineData("RecTo=2026-12-01", "recordedDays >= 30")]
    [InlineData("RecFrom=2026-12-01&RecTo=2026-12-21", "recordedDays between 10-30")]
    [InlineData("RecFrom=2026-12-01&RecTo=2027-02-01", "recordedDays <= 30")]
    [InlineData("RecTo=2027-02-01", "recordedDays >= 0")]
    [InlineData("RecFrom=2027-02-01", "recordedDays < 0")]
    [InlineData("Saved=Favorites,todo", "savedIn in ('To Do', 'Favorites')")]
    [InlineData("Vote=Hard", null)]
    [InlineData("LevelMin=22&LevelMax=22&Type=Single&Badges=twists", "level = S22 and skill = 'Twists'")]
    [Trait("Verifies", "CHLIST-008")]
    public async Task EveryOlderKeyBecomesAFilter(string address, string? filter)
    {
        var read = await Read(address);

        Assert.Equal(filter, read.Filter);
        Assert.True(read.IsOlder);
        if (filter == null) return;
        var kept = new AMixToFilter(MixEnum.Phoenix2).With("Slam S20").WithVersions("1.00.0", "1.01.0", "1.02.0", "1.03.0", "2.08.0").Read(filter);
        Assert.Empty(kept.Mistakes);
        Assert.Equal(filter, kept.Kept);
    }

    [Theory]
    [InlineData(MixEnum.XX, "LevelMin=20&LevelMax=20&Type=Double", "level = D20")]
    [InlineData(MixEnum.XX, "LevelMin=20&Type=Double", "level >= D20 and type = 'Double'")]
    [InlineData(MixEnum.XX, "LevelMax=10", "level <= 10")]
    [InlineData(MixEnum.XX, "DurMax=130", "duration in (0:00-2:10, none)")]
    [InlineData(MixEnum.XX, "LegGrade=S&PhxMin=900000", "grade >= 'S'")]
    [InlineData(MixEnum.Infinity, "LevelMax=5", "level <= 5")]
    [InlineData(MixEnum.Infinity, "LevelMin=15&LevelMax=20&Type=Single,CoOp", "level between 15-20 and type in ('Single', 'Co-op')")]
    [InlineData(MixEnum.Infinity, "LevelMin=16&LevelMax=16&Type=CoOp", "level = 16 and type = 'Co-op'")]
    [InlineData(MixEnum.Infinity, "LevelMax=5&CoOp=2", "level = CoOp2 and level <= 5")]
    [InlineData(MixEnum.Infinity, "CoOp=2&Type=CoOp", "level = CoOp2")]
    [InlineData(MixEnum.Prex3, "Slots=Crazy,Hard", "level in (Hard, Crazy)")]
    [InlineData(MixEnum.Prex3, "Slots=Crazy&LevelMin=9&LevelMax=9", "level = Crazy9")]
    [InlineData(MixEnum.Prex3, "Slots=Crazy&LevelMin=7&Type=Single", "level >= Crazy7 and type = 'Single'")]
    [InlineData(MixEnum.Prex3, "Slots=Crazy,Hard&LevelMin=7&LevelMax=9", "level in (Hard7-Hard9, Crazy7-Crazy9)")]
    [InlineData(MixEnum.Prex3, "Slots=Crazy,Nightmare", "level = Crazy")]
    [InlineData(MixEnum.Phoenix2, "Slots=Crazy", "level = Crazy")]
    [Trait("Verifies", "CHLIST-008")]
    public async Task AMixThatSaysItOtherwiseGetsTheFilterThatOpensTheSameCharts(MixEnum mix, string address, string filter)
    {
        Assert.Equal(filter, (await Read(address, mix)).Filter);
    }

    [Theory]
    [InlineData("LevelMin=abc&LevelMax=99999999999&Type=,,&CoOp=9,x&SongType=7&Channel=42&BpmMin=fast&DurMin=1e5")]
    [InlineData("Badges=nobodys&DebutMix=Pong&Version=9.99.0&Slots=Insane&PassDiff=Unrecorded&ScoreDiff=Impossible&Debut=yes")]
    [InlineData("State=Sleeping&ScoreState=lost&PhxGrade=A,B&PhxPlate=Gold&LegGrade=Z&RecFrom=yesterday&RecTo=2026-13-01&Saved=Nowhere")]
    [InlineData("LevelMin=&Type=%20&Artist=,&Song=%20")]
    [Trait("Verifies", "CHLIST-008")]
    public async Task WhatNamesNothingIsLeftOut(string address)
    {
        var read = await Read(address);

        Assert.Null(read.Filter);
        Assert.Null(read.Text);
    }

    [Theory]
    [InlineData("", null, null, null, false, 1, false)]
    [InlineData("Text=slam&Filter=level >= S18&Sort=BPM~back&Page=3", "slam", "level >= S18", ChartSearchSort.Bpm, true, 3, false)]
    [InlineData("text=slam&sort=newest content", "slam", null, ChartSearchSort.DebutEra, false, 1, false)]
    [InlineData("Filter=level =", null, "level =", null, false, 1, false)]
    [InlineData("Sort=Rhythm~back&Page=0", null, null, null, false, 1, false)]
    [InlineData("Page=-4", null, null, null, false, 1, false)]
    [InlineData("SongName=slam&LevelMin=20&Page=2", "slam", "level >= 20", null, false, 2, true)]
    [InlineData("Text=slam&Song=bee&Filter=level = S20&LevelMin=5", "slam", "level = S20", null, false, 1, true)]
    [Trait("Verifies", "CHLIST-007")]
    public async Task TheAddressHoldsTheSearchTheFilterTheSortAndThePage(string address, string? text, string? filter,
        ChartSearchSort? sort, bool isTurnedRound, int page, bool isOlder)
    {
        Assert.Equal(new ChartListAddress(text, filter, sort, isTurnedRound, page, isOlder), await Read(address));
    }

    [Theory]
    [InlineData("Sort=DebutEra", ChartSearchSort.DebutEra, true)]
    [InlineData("Sort=DebutEra&Dir=desc", ChartSearchSort.DebutEra, false)]
    [InlineData("Sort=Duration&LevelMin=20", ChartSearchSort.Duration, true)]
    [InlineData("Sort=Duration&Dir=desc", ChartSearchSort.Duration, false)]
    [InlineData("Sort=Name&LevelMin=20", ChartSearchSort.Name, false)]
    [InlineData("Sort=Name&Dir=desc", ChartSearchSort.Name, true)]
    [InlineData("Sort=ScoringLevel", ChartSearchSort.ScoringLevel, false)]
    [InlineData("Sort=MyGrade&Dir=asc", ChartSearchSort.MyGrade, true)]
    [InlineData("Dir=asc", ChartSearchSort.Level, true)]
    [InlineData("Dir=desc", null, false)]
    [Trait("Verifies", "CHLIST-008")]
    public async Task AnOlderSortRunsTheWayItRan(string address, ChartSearchSort? sort, bool isTurnedRound)
    {
        var read = await Read(address);

        Assert.Equal((sort, isTurnedRound, true), (read.Sort, read.IsTurnedRound, read.IsOlder));
    }

    [Theory]
    [Trait("Verifies", "CHLIST-019")]
    [InlineData("All", "All", 33)]
    [InlineData("all", "All", 33)]
    [InlineData("xx", "xx", 1)]
    [InlineData("phoenix-2", "phoenix-2", 1)]
    [InlineData("nx-new-xenesis..fiesta-2", "nx-new-xenesis..fiesta-2", 6)]
    [InlineData("fiesta-2..nx-new-xenesis", "nx-new-xenesis..fiesta-2", 6)]
    [InlineData("fiesta-2, fiesta, fiesta-ex", "fiesta..fiesta-2", 3)]
    [InlineData("nx-new-xenesis..nx2-next-xenesis", "nx-new-xenesis,nx2-next-xenesis", 2)]
    [InlineData("prime,fiesta", "fiesta,prime", 2)]
    [InlineData("rise,infinity,phoenix-2", "phoenix-2,rise,infinity", 3)]
    [InlineData("prime,pong", "prime", 1)]
    [InlineData("the-1st-dance-floor..infinity", "All", 33)]
    [InlineData("pong", null, null)]
    [InlineData("prime..pong", null, null)]
    [InlineData("..", null, null)]
    public async Task TheAddressHoldsTheMixesLookedAtAndANameNobodyKnowsIsTheMixInView(string mixes, string? written, int? count)
    {
        var read = await Read($"Mixes={mixes}&Text=slam&You=1", MixEnum.Rise);

        Assert.Equal((count, written != null), (read.Mixes?.Count, read.You));
        Assert.Equal(written == null ? "/Charts?Text=slam" : $"/Charts?Mixes={written}&Text=slam&You=1", read.Written);
        if (written == null) Assert.Equal([MixEnum.Rise], read.LookingAt(MixEnum.Rise));
        else Assert.Equal((await Read($"Mixes={written}")).Mixes, read.LookingAt(MixEnum.Rise));
    }

    [Theory]
    [Trait("Verifies", "CHLIST-023")]
    [InlineData("", true, ChartSearchSort.Level, "")]
    [InlineData("Mixes=All", true, ChartSearchSort.MixesItStoodOn, "Mixes=All")]
    [InlineData("Mixes=xx,phoenix", true, ChartSearchSort.Level, "Mixes=xx,phoenix")]
    [InlineData("Mixes=All&You=1", true, ChartSearchSort.YoursFirst, "Mixes=All&You=1")]
    [InlineData("Mixes=All&You=1", false, ChartSearchSort.MixesItStoodOn, "Mixes=All")]
    [InlineData("You=1", true, ChartSearchSort.Level, "")]
    [InlineData("Mixes=All&Sort=Level", true, ChartSearchSort.Level, "Mixes=All&Sort=Level")]
    [InlineData("Mixes=All&Sort=Mixes it stood on", true, ChartSearchSort.MixesItStoodOn, "Mixes=All")]
    [InlineData("Mixes=All&Sort=Mixes it stood on~back", true, ChartSearchSort.MixesItStoodOn, "Mixes=All&Sort=Mixes%20it%20stood%20on~back")]
    [InlineData("Mixes=xx,phoenix&Sort=level changes", true, ChartSearchSort.LevelChanges, "Mixes=xx,phoenix&Sort=Level%20changes")]
    [InlineData("Mixes=xx&Sort=Level changes~back", true, ChartSearchSort.Level, "Mixes=xx")]
    [InlineData("Sort=Mixes it stood on", true, ChartSearchSort.Level, "")]
    [InlineData("Mixes=All&Sort=My grade~back", false, ChartSearchSort.MixesItStoodOn, "Mixes=All")]
    public async Task WhatTheListOpensOnGoesByTheMixesAndByYou(string address, bool isSignedIn, ChartSearchSort sort, string written)
    {
        var read = (await Read(address)).For(isSignedIn);

        Assert.Equal((sort, written), (read.SortInUse, read.Written.Split('?').ElementAtOrDefault(1) ?? ""));
    }

    [Fact]
    [Trait("Verifies", "CHLIST-006")]
    public async Task ASortPressedOverAllMixesTurnsTheOneInUseAndTheUsualOneLeavesTheAddress()
    {
        var all = (await Read("Mixes=All&Page=3")).For(isSignedIn: true);

        var turned = all.SortedBy(ChartSearchSort.MixesItStoodOn);
        Assert.Equal((ChartSearchSort.MixesItStoodOn, true, 1), (turned.SortInUse, turned.IsTurnedRound, turned.Page));
        Assert.Equal("/Charts?Mixes=All", turned.SortedBy(ChartSearchSort.MixesItStoodOn).Written);
        Assert.Equal("/Charts?Mixes=All&Sort=Level", all.SortedBy(ChartSearchSort.Level).Written);
    }

    [Theory]
    [Trait("Verifies", "CHLIST-007")]
    [InlineData("Mixes=All&Filter=passed = false&FilterFrom=phoenix-2&Page=2", "phoenix-2", "Mixes=All&Filter=passed%20%3D%20false&FilterFrom=phoenix-2&Page=2")]
    [InlineData("Filter=passedOn = none&FilterFrom=all", "All", "Filter=passedOn%20%3D%20none&FilterFrom=All")]
    [InlineData("Mixes=All&Filter=passed = false&FilterFrom=pong", null, "Mixes=All&Filter=passed%20%3D%20false")]
    [InlineData("Mixes=All&FilterFrom=phoenix-2", null, "Mixes=All")]
    public async Task UntilItsListIsThereTheAddressSaysWhichMixesTheFilterWasWrittenFor(string address, string? from, string written)
    {
        var read = (await Read(address)).For(isSignedIn: true);

        Assert.Equal((from, $"/Charts?{written}"), (ChartListMixes.Write(read.FilterIsFrom), read.Written));
        var songs = await _reader.Read(read.On(Listed.Songs).Written, MixEnum.Phoenix2, of: Listed.Songs);
        Assert.Equal((from, read.Filter, $"/Songs?{written.Replace("&Page=2", "")}"), (ChartListMixes.Write(songs.FilterIsFrom), songs.Filter, songs.Written));
    }

    [Theory]
    [Trait("Verifies", "CHLIST-007")]
    [InlineData("Mixes=All&Text=slam&Filter=level = S20&You=1&Sort=BPM&Page=3", "xx", "Mixes=xx&Text=slam&Filter=level%20%3D%20S20&You=1&Sort=BPM")]
    [InlineData("Mixes=All&Text=slam&You=1&Page=3", null, "Text=slam")]
    [InlineData("Mixes=All&Sort=Level changes", "xx", "Mixes=xx")]
    [InlineData("Text=slam&Page=2", "All", "Mixes=All&Text=slam")]
    public async Task OverOtherMixesTheSearchGoesAlongAndThePageDoesnt(string address, string? mixes, string written)
    {
        var read = (await Read(address)).For(isSignedIn: true);

        Assert.Equal($"/Charts?{written}", read.Over(ChartListMixes.Read(mixes)).Written);
    }

    [Theory]
    [Trait("Verifies", "CHLIST-019")]
    [InlineData(MixEnum.Phoenix2)]
    [InlineData(MixEnum.Infinity)]
    public async Task AnOlderAddressWithMixesOpensTheSameChartsWhateverTheMixInView(MixEnum mixInView)
    {
        Assert.Equal("level in (3-4, CoOp3-CoOp4)", (await Read("Mixes=All&LevelMin=3&LevelMax=4", mixInView)).Filter);
        Assert.Equal("level between 3-4", (await Read("Mixes=infinity&LevelMin=3&LevelMax=4", mixInView)).Filter);
    }

    [Fact]
    [Trait("Verifies", "CHLIST-007")]
    public async Task ANewAddressAsksForNothing()
    {
        await Read("Text=slam&Filter=level = S20&Sort=Name&Page=2");

        _mediator.VerifyNoOtherCalls();
    }

    private Task<ChartListAddress> Read(string address, MixEnum mix = MixEnum.Phoenix2)
    {
        return _reader.Read(QueryHelpers.ParseQuery(address), mix);
    }

    private void Seed(MixEnum mix, string[] versions, params Chart[] charts)
    {
        _mediator.Setup(m => m.Send(It.Is<GetChartsQuery>(q => q.Mix == mix), It.IsAny<CancellationToken>())).ReturnsAsync(charts);
        _mediator.Setup(m => m.Send(It.Is<GetMixVersionsQuery>(q => q.Mix == mix), It.IsAny<CancellationToken>()))
            .ReturnsAsync(versions.Select((name, i) => new MixVersionRecord(mix, name, null, i, 1)).ToArray());
    }

    private static Chart A(ChartType type, int level, int seconds = 120, LegacySlot? slot = null, int? players = null)
    {
        var chart = new ChartBuilder().WithType(type).WithLevel(level).Lasting(seconds);
        if (players is { } count) chart.WithPlayerCount(count);
        return slot is { } name ? chart.WithSlot(name) : chart;
    }
}
