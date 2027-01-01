using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Moq;
using ScoreTracker.Catalog.Contracts.Commands;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Components;
using ScoreTracker.Domain.Models;
using ScoreTracker.Identity.Contracts.Commands;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Pages.Admin.Parts;
using Xunit;

namespace ScoreTracker.Tests.Components.Admin;

public sealed class AdminFormsTests : AdminTestBase
{
    private static readonly Chart IoliteSky = ChartSlugsTests.BuildChart(song: "Iolite Sky", type: ChartType.Double, level: 21, mix: MixEnum.Phoenix2);

    private static User Player(string? tag, bool isLocked = false, string name = "PlayerNine") => new(Guid.Parse("99999999-9999-9999-9999-999999999999"), Name.From(name), true, tag == null ? (Name?)null : Name.From(tag), new Uri("https://example.com/9.png"), null) { IsContentLocked = isLocked };

    private static string Said(IRenderedFragment form) => Words(form.FindAll("[role=status]").Last());

    private async Task<IRenderedFragment> OpenAsync(string part, string id)
    {
        var page = Open<PartPage>($"/Admin/{part}", ("Part", part));
        await page.Find($"#do-{id} .act > button").ClickAsync(new MouseEventArgs());
        return page;
    }

    private static Task PickAsync<T>(IRenderedFragment page, T? item)
    {
        var picker = page.FindComponent<SearchPicker<T>>();
        return picker.InvokeAsync(() => picker.Instance.ValueChanged.InvokeAsync(item));
    }

    private static AngleSharp.Dom.IElement Button(IRenderedFragment page, string words) => page.FindAll(".ad-form button").Single(button => Words(button) == words);

    [Fact]
    [Trait("Verifies", "ADMIN-015")]
    public async Task AChartsVideoIsFoundByItsSongAndLevelShownAndSaved()
    {
        UiSettings.Setup(u => u.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(MixEnum.Phoenix2);
        Mediator.Setup(m => m.Send(It.Is<GetChartsQuery>(q => q.Mix == MixEnum.Phoenix2), It.IsAny<CancellationToken>())).ReturnsAsync([IoliteSky, ChartSlugsTests.BuildChart(song: "Gargoyle", mix: MixEnum.Phoenix2)]);
        Mediator.Setup(m => m.Send(It.IsAny<GetChartVideosQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync([new ChartVideoInformation(IoliteSky.Id, new Uri("https://www.youtube.com/embed/aaaaaaaaaaa"), "OLD CHANNEL")]);
        var page = await OpenAsync("Charts", "chart-video");
        var picker = page.FindComponent<SearchPicker<Chart>>();

        Assert.Equal([IoliteSky.Id], (await picker.InvokeAsync(() => picker.Instance.Search("iolite d21", CancellationToken.None))).Select(found => found.Item.Id));
        await PickAsync(page, IoliteSky);
        var boxes = page.FindAll(".ad-form input:not([role=combobox])");
        Assert.Equal(["https://www.youtube.com/embed/aaaaaaaaaaa", "OLD CHANNEL"], boxes.Select(box => box.GetAttribute("value")));

        await boxes[0].ChangeAsync(new Microsoft.AspNetCore.Components.ChangeEventArgs { Value = "https://youtu.be/bbbbbbbbbbb" });
        await page.FindAll(".ad-form input:not([role=combobox])")[1].ChangeAsync(new Microsoft.AspNetCore.Components.ChangeEventArgs { Value = "NEW CHANNEL" });
        await Button(page, "Save the video").ClickAsync(new MouseEventArgs());

        Mediator.Verify(m => m.Send(new SetChartVideoCommand(IoliteSky.Id, new Uri("https://www.youtube.com/embed/bbbbbbbbbbb"), "NEW CHANNEL"), It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal("Saved. Iolite Sky D21 shows this video now.", Said(page));
    }

    [Fact]
    [Trait("Verifies", "ADMIN-015")]
    public async Task WhatIsNoVideoIsNotSaved()
    {
        var page = await OpenAsync("Charts", "chart-video");
        await PickAsync(page, IoliteSky);

        await page.FindAll(".ad-form input:not([role=combobox])")[0].ChangeAsync(new Microsoft.AspNetCore.Components.ChangeEventArgs { Value = "https://example.com/video" });
        await Button(page, "Save the video").ClickAsync(new MouseEventArgs());

        Assert.Contains("That’s no video of YouTube’s", page.Find(".ad-form").TextContent);
        Assert.Contains("Whose channel is it?", page.Find(".ad-form").TextContent);
        Mediator.Verify(m => m.Send(It.IsAny<SetChartVideoCommand>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "ADMIN-016")]
    [Trait("Verifies", "ACCOUNT-016")]
    public async Task LockingAPlayerWithAGameTagSaysBothNamesAndThenThatTheyAreLocked()
    {
        var player = Player("PLAYER9", name: "RudeName");
        Mediator.Setup(m => m.Send(new AdminSearchUsersQuery("rude"), It.IsAny<CancellationToken>())).ReturnsAsync(Enumerable.Repeat(player, 30));
        Mediator.Setup(m => m.Send(new GetUserByIdQuery(player.Id), It.IsAny<CancellationToken>())).ReturnsAsync(Player("PLAYER9", true, "PLAYER9"));
        var page = await OpenAsync("Players", "lock");
        var picker = page.FindComponent<SearchPicker<User>>();

        Assert.Equal(25, (await picker.InvokeAsync(() => picker.Instance.Search("rude", CancellationToken.None))).Count);
        await PickAsync(page, player);
        Assert.Contains("RudeName Game tag PLAYER9 Id 99999999-9999-9999-9999-999999999999 Lock Not locked", Words(page.Find(".ad-form .piu-factrows")));
        Assert.Equal("Lock RudeName? The name becomes the game tag: RudeName → PLAYER9. Unlocking doesn’t bring it back.", string.Join(' ', page.FindAll(".ad-form .ask .words > :not(.wrong)").Select(Words)));
        Mediator.Verify(m => m.Send(It.IsAny<SetUserContentLockCommand>(), It.IsAny<CancellationToken>()), Times.Never);

        await page.Find(".ad-form [data-yes]").ClickAsync(new MouseEventArgs());

        Mediator.Verify(m => m.Send(new SetUserContentLockCommand(player.Id, true, null), It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal("PLAYER9 is locked.", Said(page));
        Assert.Contains("Lock Locked", Words(page.Find(".ad-form .piu-factrows")));

        await Button(page, "Unlock").ClickAsync(new MouseEventArgs());
        Mediator.Verify(m => m.Send(new SetUserContentLockCommand(player.Id, false, null), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "ADMIN-016")]
    [Trait("Verifies", "ACCOUNT-016")]
    public async Task APlayerWithoutAGameTagIsLockedOnlyWithANewName()
    {
        var page = await OpenAsync("Players", "lock");
        await PickAsync(page, Player(null));

        await page.Find(".ad-form [data-yes]").ClickAsync(new MouseEventArgs());
        Assert.Contains("Invalid Name", page.Find(".ad-form").TextContent);
        Mediator.Verify(m => m.Send(It.IsAny<SetUserContentLockCommand>(), It.IsAny<CancellationToken>()), Times.Never);

        await page.Find(".ad-form input:not([role=combobox])").ChangeAsync(new Microsoft.AspNetCore.Components.ChangeEventArgs { Value = "SomebodyNice" });
        await page.Find(".ad-form [data-yes]").ClickAsync(new MouseEventArgs());
        Mediator.Verify(m => m.Send(new SetUserContentLockCommand(Player(null).Id, true, Name.From("SomebodyNice")), It.IsAny<CancellationToken>()), Times.Once);
    }
}
