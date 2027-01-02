using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.TestHelpers;
using Xunit;
using static ScoreTracker.SharedKernel.Enums.MixEnum;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class MixPageHandlersTests : MixTestBase
{
    [Fact]
    [Trait("Verifies", "MIXPAGE-001")]
    public async Task EveryMixIsListedTheNewestFirstAndOneNobodyHasTheSongsOfStandsThereWithNone()
    {
        A("Slam", ChartType.Single, (Zero, 5), (Phoenix, 5), (Phoenix2, 5));
        A("Slam", ChartType.Double, (Phoenix2, 9));
        A("DROP FRONT!ER", ChartType.Single, (Phoenix2, 9));
        A("A Ghost", ChartType.Single, new AMixWithIt(Phoenix2, 9) { IsGhost = true });

        var mixes = await MixListHandler().Handle(new GetMixListQuery(), CancellationToken.None);

        Assert.Equal(Enum.GetValues<MixEnum>().OrderByDescending(mix => mix.DisplayOrder()), mixes.Select(mix => mix.Mix));
        var (newest, pro) = (mixes[0], mixes.Single(mix => mix.Mix == Pro));
        Assert.Equal((Phoenix2, 2022, 2, 3, 1, "DROP FRONT!ER"), (newest.Mix, newest.Year, newest.Songs, newest.Charts, newest.NewSongs, newest.Pictures.Single().Name.ToString()));
        Assert.Equal((null, 0, 0, 0), (pro.Year, pro.Songs, pro.Charts, pro.NewSongs));
    }

    [Fact]
    [Trait("Verifies", "MIXPAGE-003")]
    public async Task AMixHasItsNumbersItsLevelsItsUpdatesAndEverySong()
    {
        var first = Update(Phoenix2, "0.90", null, 5);
        var second = Update(Phoenix2, "1.01.0", new DateOnly(2026, 9, 3), 20);
        Update(Phoenix2, "1.02.0", new DateOnly(2026, 10, 15), 30);
        var third = Update(Phoenix2, "JE", null, 40);
        var slam = A("Slam", ChartType.Single, new AMixWithIt(Phoenix, 5), new AMixWithIt(Phoenix2, 5) { Update = first });
        A("Slam", ChartType.HalfDouble, new AMixWithIt(Phoenix2, 5) { Update = second });
        A("Ádios", ChartType.Single, new AMixWithIt(Phoenix2, 7) { Update = second });
        A("Bamboo", ChartType.Double, new AMixWithIt(Phoenix2, 5) { Update = third });
        SeedBests(Phoenix2, PlayerOne, new RecordedPhoenixScore(slam, 971_204, null, false, Morning));

        var (page, phoenix) = (await Page(Phoenix2, reader: PlayerOne), await Page(Phoenix));

        Assert.Equal((4, 2, 0, 1), (page.Charts, page.NewSongs, page.MixesWithMoreCharts, page.Passed));
        Assert.Equal((1, null), (phoenix.MixesWithMoreCharts, phoenix.Passed));
        Assert.Equal([((ChartType.Single, 5), 1), ((ChartType.HalfDouble, 5), 1), ((ChartType.Single, 7), 1), ((ChartType.Double, 5), 1)], page.Levels.Select(folder => (folder.Key, folder.Value)));
        Assert.Equal([("0.90", true, 1, 1), ("1.01.0", false, 2, 2), ("JE", false, 1, 1)], page.Updates.Select(update => (update.Name.Version, update.IsTheRelease, update.Songs, update.Charts)));
        Assert.Equal((3, "A: Ádios S7", "B: Bamboo D5", "S: Slam S5 HD5"), (page.Songs, Letter(0), Letter(1), Letter(2)));

        string Letter(int at)
        {
            return $"{page.EverySong[at].Letter}: {string.Join(", ", page.EverySong[at].Songs.Select(Said))}";
        }
    }

    [Fact]
    [Trait("Verifies", "MIXPAGE-002")]
    public async Task AMixNobodyHasTheSongsOfHasNothingButItsName()
    {
        A("Slam", ChartType.Single, (Phoenix, 5));

        var page = await Page(Pro);

        Assert.Equal((Pro, 0, null), (page.Mix, page.Charts, page.Changed));
        Assert.Empty(page.EverySong);
    }

    [Fact]
    [Trait("Verifies", "MIXPAGE-008")]
    public async Task AnUpdateHasWhatItBroughtWhatsNewAnywhereAndTheHardestOfThose()
    {
        var update = Update(Phoenix2, "1.02.0", new DateOnly(2026, 10, 15), 20);
        Update(Phoenix2, "1.02.5", null, 25);
        var next = Update(Phoenix2, "1.03.0", null, 30);
        A("Until Defined", ChartType.Single, new AMixWithIt(Phoenix2, 21) { Update = update });
        A("Until Defined", ChartType.CoOp, new AMixWithIt(Phoenix2, 5) { Update = update });
        A("Chess and Chase", ChartType.Double, new AMixWithIt(Rise, 27), new AMixWithIt(Phoenix2, 27) { Update = update });
        A("Chess and Chase", ChartType.Single, new AMixWithIt(Phoenix2, 20) { Update = update });
        A("Came With The Release", ChartType.Single, (Phoenix2, 9));
        A("Came With The Release", ChartType.Single, new AMixWithIt(Phoenix2, 11) { Update = update });
        A("Later", ChartType.Single, new AMixWithIt(Phoenix2, 11) { Update = next });

        var page = (await At(Phoenix2, "1.02.0")).Page!;

        Assert.Equal((3, 5, 4, "Until Defined S21"), (page.Songs, page.Charts, page.NeverSeenBefore, $"{page.Hardest!.Song.Name} {page.Hardest.DifficultyString}"));
        Assert.Equal(["Until Defined S21 CoOp5"], page.NewSongs.Select(Said));
        Assert.Equal(["Came With The Release S11", "Chess and Chase S20 D27"], page.OlderSongs.Select(Said));
        Assert.Equal((("1.00.0", true), ("1.03.0", false)), ((page.Before!.Name.Version, page.Before.IsTheRelease), (page.After!.Name.Version, page.After.IsTheRelease)));
        Assert.Null((await At(Phoenix2, "1.03.0")).Page!.After);
    }

    [Theory]
    [Trait("Verifies", "MIXPAGE-002")]
    [InlineData(Prime, "JE", true, false)]
    [InlineData(Prime, "je", true, false)]
    [InlineData(Prime, "1.00.0", false, true)]
    [InlineData(Prime, "1.50", false, false)]
    [InlineData(Prime, "2.12.0", false, false)]
    [InlineData(Prime, "", false, false)]
    [InlineData(Phoenix, "JE", false, false)]
    [InlineData(Pro, "1.00.0", false, false)]
    public async Task AnUpdateIsFoundByItsNameOnItsOwnMixAndTheReleaseLeadsToTheMix(MixEnum mix, string name, bool hasAPage, bool isTheRelease)
    {
        Update(Prime, "1.50", null, 15);
        A("Slam", ChartType.Single, new AMixWithIt(Prime, 5), new AMixWithIt(Phoenix, 5));
        A("Solitary", ChartType.Single, new AMixWithIt(Prime, 5) { Update = Update(Prime, "JE", null, 20) });
        A("Solitary", ChartType.Double, new AMixWithIt(Phoenix, 5) { Update = Update(Phoenix, "2.12.0", null, 20) });

        var found = await At(mix, name);

        Assert.Equal((hasAPage, isTheRelease), (found.Page != null, found.IsTheRelease));
    }

    [Fact]
    [Trait("Verifies", "SEO-014")]
    public async Task EveryMixWithSongsHasAnAddressAndEveryUpdateOfItThatBroughtAChartButNotItsRelease()
    {
        Update(Prime, "1.50", null, 15);
        A("Slam", ChartType.Single, (Zero, 5), (Prime, 5));
        A("Solitary", ChartType.Single, new AMixWithIt(Prime, 5) { Update = Update(Prime, "JE", null, 30) });
        A("Solitary", ChartType.Double, new AMixWithIt(Prime, 5) { Update = Update(Prime, "1.01.0", null, 20) });

        Assert.Equal(["/Mixes/zero", "/Mixes/prime", "/Mixes/prime/1.01.0", "/Mixes/prime/JE"], await MixAddressesHandler().Handle(new GetMixAddressesQuery(), CancellationToken.None));
    }

    [Fact]
    [Trait("Verifies", "MIXPAGE-010")]
    public async Task ForNobodyItAsksForNothingButTheCatalog()
    {
        A("Slam", ChartType.Single, (Phoenix, 5), (Phoenix2, 6));

        await Page(Phoenix2);
        await At(Phoenix2, "1.00.0");
        await MixListHandler().Handle(new GetMixListQuery(), CancellationToken.None);

        Assert.Empty(Scores.Invocations);
        Assert.Empty(TierLists.Invocations);
        Assert.Empty(Metrics.Invocations);
    }
}
