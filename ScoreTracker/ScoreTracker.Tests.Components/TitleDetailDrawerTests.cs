using Bunit;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Components.Theming;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Services;
using ScoreTracker.Web.Services.Theming;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class TitleDetailDrawerTests : ComponentTestBase
{
    private readonly Mock<IMediator> _mediator = new();

    public TitleDetailDrawerTests()
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetTitleHoldersQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TitleHoldersRecord(Array.Empty<TitleHolder>(), 0));
        Services.AddSingleton(_mediator.Object);
        Services.AddSingleton(Mock.Of<ScoreTracker.Domain.SecondaryPorts.IUserRepository>());
        this.RenderInteractive();
    }

    private IRenderedComponent<TitleDetailDrawer> Open(string titleName)
    {
        var progress = Phoenix2TitleList
            .BuildProgress(new Dictionary<Guid, Chart>(), Array.Empty<RecordedPhoenixScore>(),
                new HashSet<Name>())
            .Single(p => p.Title.Name == (Name)titleName);

        var rung = new TitleRung(progress, RungState.Locked, false, 0, 0, RarityBand.Common);

        return RenderComponent<TitleDetailDrawer>(p => p
            .Add(c => c.Rung, rung)
            .Add(c => c.Mix, MixEnum.Phoenix2)
            .Add(c => c.IsLoggedIn, true)
            .Add(c => c.TrackedPlayers, 1562));
    }

    private static string[] Rows(IRenderedComponent<TitleDetailDrawer> drawer)
    {
        return drawer.FindAll(".title-suggest-row")
            .Select(r => string.Join(" ",
                r.TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)))
            .ToArray();
    }

    [Fact]
    public void EachGradeTravelsOnTheSameLineAsItsFolder()
    {
        var rows = Rows(Open("[S] ADVANCED LV.1"));

        Assert.Equal(new[] { "S13 at SSS+", "S14 at SS", "S16 at AAA" }, rows);
    }

    [Fact]
    public void AMergedPoolNamesBothTypesOnEveryRow()
    {
        var rows = Rows(Open("[P.B] GOLD"));

        Assert.Equal(new[] { "S13 · D14 at SSS+", "S14 · D15 at SS", "S16 · D17 at AAA" }, rows);
    }

    [Fact]
    public void GradesSharingAFolderRenderOnceRatherThanAsIdenticalRows()
    {
        var rows = Rows(Open("[S] INTERMEDIATE LV.10"));

        Assert.Equal(new[] { "S11 at SS or better", "S13 at AAA" }, rows);
    }

    [Fact]
    public void ATitleTheFloorFlattensRendersASingleRow()
    {
        var rows = Rows(Open("[S] INTERMEDIATE LV.1"));

        Assert.Equal("S10 at AAA or better", Assert.Single(rows));
    }

    [Fact]
    public void NoRowFallsShortAtTheseReferenceGrades()
    {
        var drawer = Open("ABYSS ABSOLUTE");

        Assert.Equal(new[] { "S25 · D26 at SSS+", "S26 · D27 at SS", "S27 · D28 at AAA" },
            Rows(drawer));
        Assert.Empty(drawer.FindAll(".title-suggest-row.short"));
    }

    [Fact]
    [Trait("Verifies", "TITLE-020")]
    public void ThePlateIsStatedOnceBeneathTheRowsRatherThanOnEveryOne()
    {
        var drawer = Open("[S] ADVANCED LV.1");

        Assert.Contains("Fifty charts, TG plate.",
            drawer.FindAll(".title-hint").Select(h => h.TextContent.Trim()));
    }

    private static User Player(string name, Guid? id = null)
    {
        return new User(id ?? Guid.NewGuid(), name, true, name, new Uri("https://example.test/p.png"), "US");
    }

    private IRenderedComponent<TitleDetailDrawer> OpenWithHolders(string titleName,
        TitleHoldersRecord holders, Guid? currentUserId = null)
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetTitleHoldersQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(holders);

        var progress = Phoenix2TitleList
            .BuildProgress(new Dictionary<Guid, Chart>(), Array.Empty<RecordedPhoenixScore>(),
                new HashSet<Name>())
            .Single(p => p.Title.Name == (Name)titleName);
        var rung = new TitleRung(progress, RungState.Locked, false, 0, 0, RarityBand.Common);

        return RenderComponent<TitleDetailDrawer>(p => p
            .Add(c => c.Rung, rung)
            .Add(c => c.Mix, MixEnum.Phoenix2)
            .Add(c => c.IsLoggedIn, true)
            .Add(c => c.CurrentUserId, currentUserId)
            .Add(c => c.TrackedPlayers, 1562));
    }

    [Fact]
    [Trait("Verifies", "TITLE-021")]
    public void AGemRungGroupsItsHoldersByLevelStrongestFirst()
    {
        var drawer = OpenWithHolders("[P.B] DIAMOND", new TitleHoldersRecord(new[]
        {
            new TitleHolder(Player("Top"), 17_841.10),
            new TitleHolder(Player("Mid"), 17_641.20),
            new TitleHolder(Player("Low"), 17_050.90)
        }, 0));

        drawer.WaitForAssertion(() =>
        {
            var heads = drawer.FindAll(".title-lvl-head .title-lvl-name").Select(h => h.TextContent).ToArray();
            Assert.Equal(new[] { "LV.5", "LV.4", "LV.3", "LV.2", "LV.1" }, heads);

            var groups = drawer.FindAll(".title-lvl");
            Assert.Contains("Top", groups[0].TextContent);
            Assert.Contains("Mid", groups[1].TextContent);
            Assert.Contains("Low", groups[4].TextContent);
            Assert.Equal(2, drawer.FindAll(".title-lvl.empty").Count);
        });
    }

    [Fact]
    [Trait("Verifies", "TITLE-021")]
    public void AHolderWhoOutranTheStandingSetClampsIntoTheGem()
    {
        var drawer = OpenWithHolders("[P.B] DIAMOND", new TitleHoldersRecord(new[]
        {
            new TitleHolder(Player("Outran"), 19_050.00)
        }, 0));

        drawer.WaitForAssertion(() =>
        {
            var groups = drawer.FindAll(".title-lvl");
            Assert.Contains("Outran", groups[0].TextContent);
        });
    }

    [Fact]
    [Trait("Verifies", "TITLE-021")]
    public void ThePoolPrintsWholeBesideEachName()
    {
        var drawer = OpenWithHolders("[P.B] DIAMOND", new TitleHoldersRecord(new[]
        {
            new TitleHolder(Player("Someone"), 17_641.20)
        }, 0));

        drawer.WaitForAssertion(() =>
            Assert.Equal("17,641", drawer.Find(".title-lvl-pool").TextContent));
    }

    [Fact]
    [Trait("Verifies", "TITLE-018")]
    public void OnlyTheViewersOwnRowIsMarked()
    {
        var meId = Guid.NewGuid();
        var drawer = OpenWithHolders("[P.B] DIAMOND", new TitleHoldersRecord(new[]
        {
            new TitleHolder(Player("Me", meId), 17_641.20),
            new TitleHolder(Player("Neighbour"), 17_650.00)
        }, 0), meId);

        drawer.WaitForAssertion(() =>
        {
            var mine = Assert.Single(drawer.FindAll(".olb-row-me"));
            Assert.Contains("Me", mine.TextContent);
            Assert.DoesNotContain("olb-row-me",
                string.Join(" ", drawer.FindAll(".title-lvl-head").Select(h => h.OuterHtml)));
        });
    }

    [Fact]
    [Trait("Verifies", "TITLE-021")]
    public void AGemRungsProgressBarWearsTheRungsItClimbsThrough()
    {
        var drawer = OpenWithHolders("[P.B] DIAMOND", new TitleHoldersRecord(Array.Empty<TitleHolder>(), 0));

        Assert.Equal(4, drawer.FindAll(".pmb-lvl-tick").Count);
    }

    [Fact]
    public void TheFirstRungsBarStaysBareBecauseNothingSitsBelowBronze()
    {
        var drawer = OpenWithHolders("[P.B] BRONZE", new TitleHoldersRecord(Array.Empty<TitleHolder>(), 0));

        Assert.Empty(drawer.FindAll(".pmb-lvl-tick"));
    }

    [Fact]
    public void ALadderTitlesBarStaysBareOnThePerTypePools()
    {
        var drawer = OpenWithHolders("[S] ADVANCED LV.1", new TitleHoldersRecord(Array.Empty<TitleHolder>(), 0));

        Assert.Empty(drawer.FindAll(".pmb-lvl-tick"));
    }

    [Fact]
    public void ANonGemTitleKeepsItsFlatHolderList()
    {
        var drawer = OpenWithHolders("[S] ADVANCED LV.1", new TitleHoldersRecord(new[]
        {
            new TitleHolder(Player("Someone"))
        }, 0));

        drawer.WaitForAssertion(() =>
        {
            Assert.Single(drawer.FindAll(".title-holders"));
            Assert.Empty(drawer.FindAll(".title-lvls"));
        });
    }
}
