using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bunit;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using MudBlazor;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.HomePage.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Components.HomeWidgets;
using ScoreTracker.Web.Services.HomeDashboard;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class FolderLevelsConfigPanelTests : ComponentTestBase
{
    private readonly Mock<IMediator> _mediator = new();
    private readonly Guid _me = Guid.NewGuid();

    public FolderLevelsConfigPanelTests()
    {
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(c => c.User)
            .Returns(new User(_me, "Me", true, null, new Uri("https://piu.test/me.png"), null));
        _mediator.Setup(m => m.Send(It.IsAny<GetPlayerStatsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PlayerStatsRecord(_me, 5000, 26, 100, 0, 0, 868, 900000, 21.5,
                852, 900000, 21.3, 774, 880000, 19.9, 20.61, 21.34, 19.87));
        Services.AddSingleton(_mediator.Object);
        this.RenderInteractive();
    }

    private IRenderedComponent<FolderLevelsConfigPanel> Render(string sizePreset,
        params (ChartTypeCategory Type, int Level)[] folders)
    {
        var config = new FolderLevelsConfig
        {
            Folders = folders.Select(f => new FolderLevelsTarget { Type = f.Type, Level = f.Level }).ToList()
        };
        var widget = new HomePageWidgetRecord(Guid.NewGuid(), "folder-levels", null, 0, sizePreset,
            WidgetConfigJson.Write(config), 1);
        return RenderComponent<FolderLevelsConfigPanel>(p => p.Add(c => c.Widget, widget));
    }

    private IRenderedFragment RenderOnAPageOf(MixEnum page, MixEnum? pinned = null)
    {
        var widget = new HomePageWidgetRecord(Guid.NewGuid(), "folder-levels", null, 0, "2x2",
            WidgetConfigJson.Write(new FolderLevelsConfig { Mix = pinned }), 1);
        RenderFragment panel = b =>
        {
            b.OpenComponent<FolderLevelsConfigPanel>(0);
            b.AddAttribute(1, nameof(FolderLevelsConfigPanel.Widget), widget);
            b.CloseComponent();
        };
        return base.Render(builder =>
        {
            builder.OpenComponent<MudPopoverProvider>(0);
            builder.CloseComponent();
            builder.OpenComponent<CascadingValue<MixEnum?>>(1);
            builder.AddAttribute(2, "Name", "EffectiveMix");
            builder.AddAttribute(3, "Value", (MixEnum?)page);
            builder.AddAttribute(4, "ChildContent", panel);
            builder.CloseComponent();
        });
    }

    private void GivenLevelsOn(MixEnum mix, double singles, double doubles)
    {
        _mediator.Setup(m => m.Send(It.Is<GetPlayerStatsQuery>(q => q.Mix == mix), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PlayerStatsRecord(_me, 5000, 26, 100, 0, 0, 868, 900000, 21.5,
                852, 900000, 21.3, 774, 880000, 19.9, singles, singles, doubles));
    }

    private static string[] Chips(IRenderedFragment cut)
    {
        return cut.FindAll(".fl-cfg-picks .mud-chip").Select(c => c.TextContent.Trim()).ToArray();
    }

    [Fact]
    [Trait("Verifies", "PROGWID-014")]
    public async Task SettingsOpenedOnARisePageSuggestAndNameRisesFolders()
    {
        GivenLevelsOn(MixEnum.Rise, 18.4, 16.2);

        var cut = RenderOnAPageOf(MixEnum.Rise);
        await cut.Find(".fl-cfg-anchor button").ClickAsync(new MouseEventArgs());

        Assert.Equal(new[] { "S18", "HD16", "S19", "HD17" }, Chips(cut));
        Assert.Equal(new[] { "Singles", "H. DOUBLE" },
            cut.FindAll(".folder-picker-types button").Select(b => b.TextContent.Trim()));
    }

    [Theory]
    [InlineData(MixEnum.Phoenix, null, "S21 D19 S22 D20")]
    [InlineData(MixEnum.Phoenix2, null, "S15 D14 S16 D15")]
    [InlineData(MixEnum.RiseArcade, null, "S12 D11 S13 D12")]
    [InlineData(MixEnum.XX, null, "S21 D19 S22 D20")]
    [InlineData(MixEnum.Rise, MixEnum.Phoenix2, "S15 D14 S16 D15")]
    [InlineData(MixEnum.Phoenix, MixEnum.Rise, "S18 HD16 S19 HD17")]
    [Trait("Verifies", "PROGWID-002")]
    [Trait("Verifies", "PROGWID-014")]
    public void SuggestionsReadThePinnedMixOrElseThePages(MixEnum page, MixEnum? pinned, string suggested)
    {
        GivenLevelsOn(MixEnum.Phoenix2, 15.2, 14.1);
        GivenLevelsOn(MixEnum.Rise, 18.4, 16.2);
        GivenLevelsOn(MixEnum.RiseArcade, 12.9, 11.3);

        Assert.Equal(suggested, string.Join(" ", Chips(RenderOnAPageOf(page, pinned))));
    }

    [Fact]
    [Trait("Verifies", "PROGWID-002")]
    [Trait("Verifies", "PROGWID-014")]
    public void TheMixSettingOffersFollowAndTheFourMixesTheWidgetRunsOn()
    {
        var cut = RenderOnAPageOf(MixEnum.Phoenix);

        Assert.Equal(new MixEnum?[] { null, MixEnum.Phoenix, MixEnum.Phoenix2, MixEnum.Rise, MixEnum.RiseArcade },
            cut.FindComponents<MudSelectItem<MixEnum?>>().Select(i => i.Instance.Value));
    }

    [Fact]
    [Trait("Verifies", "PROGWID-014")]
    public void TheGridHidesBehindASelectFoldersButtonRatherThanSittingOnThePanel()
    {
        var cut = Render("2x2", (ChartTypeCategory.Single, 22));

        var trigger = cut.Find(".fl-cfg-anchor button");
        Assert.Contains("Select Folders", trigger.TextContent);
        Assert.Equal("false", trigger.GetAttribute("aria-expanded"));

        trigger.Click();

        Assert.Equal("true", cut.Find(".fl-cfg-anchor button").GetAttribute("aria-expanded"));
    }

    [Fact]
    [Trait("Verifies", "PROGWID-014")]
    public void ThePanelSaysHowManySlotsTheSizeHolds()
    {
        Assert.Contains("1 of 7 folders", Render("2x3", (ChartTypeCategory.Single, 22)).Markup);
        Assert.Contains("1 of 4 folders", Render("2x2", (ChartTypeCategory.Single, 22)).Markup);
    }

    [Fact]
    [Trait("Verifies", "PROGWID-014")]
    public void PicksShowAsChipsSoTheChoiceIsVisibleWithTheGridClosed()
    {
        var cut = Render("2x2", (ChartTypeCategory.Single, 22), (ChartTypeCategory.Double, 18));

        Assert.Contains("S22", cut.Markup);
        Assert.Contains("D18", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "PROGWID-014")]
    public void AFullGridGreysTheCellsItCannotTakeAndKeepsThePickedOnesLive()
    {
        var picked = new HashSet<int> { 20, 21, 22, 23 };
        var cut = RenderComponent<FolderGrid>(p => p
            .Add(g => g.IsSelected, (c, l) => c == ChartTypeCategory.Single && picked.Contains(l))
            .Add(g => g.IsDisabled, (c, l) => !(c == ChartTypeCategory.Single && picked.Contains(l))));

        var cells = cut.FindAll(".folder-picker-level");
        var live = cells.Where(c => c.ClassList.Contains("folder-picker-current")).ToArray();
        var greyed = cells.Where(c => !c.ClassList.Contains("folder-picker-current")).ToArray();

        Assert.Equal(4, live.Length);
        Assert.All(live, c => Assert.False(c.HasAttribute("disabled")));
        Assert.All(greyed, c => Assert.True(c.HasAttribute("disabled")));
    }

    [Fact]
    [Trait("Verifies", "PROGWID-014")]
    public void RoomLeftMeansEveryCellStaysLive()
    {
        var cut = RenderComponent<FolderGrid>(p => p
            .Add(g => g.IsSelected, (_, l) => l == 22)
            .Add(g => g.IsDisabled, (_, _) => false));

        Assert.All(cut.FindAll(".folder-picker-level"), c => Assert.False(c.HasAttribute("disabled")));
    }

    [Fact]
    [Trait("Verifies", "PROGWID-014")]
    public void ADisabledCellDoesNotRaiseAPick()
    {
        var picks = new List<int>();
        var cut = RenderComponent<FolderGrid>(p => p
            .Add(g => g.IsDisabled, (_, l) => l != 22)
            .Add(g => g.LevelPicked, f => picks.Add(f.Level)));

        cut.FindAll(".folder-picker-level").First(c => !c.HasAttribute("disabled")).Click();

        Assert.Equal(new[] { 22 }, picks);
    }
}
