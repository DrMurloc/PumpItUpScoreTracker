using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Moq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Components;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Identity.Contracts;
using ScoreTracker.Identity.Contracts.Commands;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.Leaderboards.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components.Account.Settings;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class AccountAvatarTests : AccountTestBase
{
    private const string Store = "https://piuimages.arroweclip.se/avatars/";
    private const string Azura = Store + "p2/azura.png";
    private const string Jeanne = Store + "p2/jeanne.png";
    private const string OtherJeanne = Store + "xx/jeanne.png";
    private const string Teddy = Store + "p2/teddy.png";
    private const string TeddyOnPhoenix = Store + "teddy-p1.png";
    private const string NotInTheCatalog = Store + "unknown.png";

    private static readonly MixEnum[] EveryMix = { MixEnum.XX, MixEnum.Phoenix, MixEnum.Phoenix2 };

    private static readonly AvatarRecord[] Catalog =
    {
        new("Azura", new[] { MixEnum.Phoenix, MixEnum.Phoenix2 }, new[] { Picture(Azura, new[] { MixEnum.Phoenix, MixEnum.Phoenix2 }) }),
        new("Jeanne", EveryMix, new[] { Picture(Jeanne, new[] { MixEnum.Phoenix2 }), Picture(OtherJeanne, new[] { MixEnum.XX, MixEnum.Phoenix }) }),
        new("TEDDY", new[] { MixEnum.Phoenix, MixEnum.Phoenix2 }, new[] { Picture(Teddy, new[] { MixEnum.Phoenix, MixEnum.Phoenix2 }, TeddyOnPhoenix) })
    };

    private readonly List<string> _saves = new();
    private User _stored;
    private Task _pinning = Task.CompletedTask;

    public AccountAvatarTests()
    {
        _stored = Me;
        Board = Board with { Place = 112, Above = new[] { Row(111, "Tomas", new PlayerFigures()) } };
        Answer<GetUserByIdQuery, User?>(_ => _stored);
        Answer<GetAvatarCatalogQuery, IReadOnlyList<AvatarRecord>>(_ => Catalog);
        Answer<GetMyAvatarQuery, MyAvatarRecord>(_ => new MyAvatarRecord(_stored.ProfileImage, _stored.AvatarIsPinned, _stored.ImportedProfileImage));
        Mediator.Setup(m => m.Send(It.IsAny<PinAvatarCommand>(), It.IsAny<CancellationToken>())).Returns(async (MediatR.IRequest command, CancellationToken _) =>
        {
            await _pinning;
            var picture = ((PinAvatarCommand)command).ImageUrl;
            _saves.Add($"pin {picture}");
            _stored = _stored with { ProfileImage = picture, AvatarIsPinned = true };
        });
        Mediator.Setup(m => m.Send(It.IsAny<UnpinAvatarCommand>(), It.IsAny<CancellationToken>())).Callback(() =>
        {
            _saves.Add("unpin");
            _stored = _stored with { ProfileImage = _stored.ImportedProfileImage ?? _stored.ProfileImage, AvatarIsPinned = false };
        }).Returns(Task.CompletedTask);
        Mediator.Setup(m => m.Send(It.IsAny<UpdateUserCommand>(), It.IsAny<CancellationToken>())).Callback((MediatR.IRequest command, CancellationToken _) =>
        {
            var to = (UpdateUserCommand)command;
            _saves.Add($"name {to.newName}");
            _stored = _stored with { Name = to.newName, IsPublic = to.newIsPublic, Country = to.newCountry };
        }).Returns(Task.CompletedTask);
    }

    private static AvatarPictureRecord Picture(string address, MixEnum[] mixes, params string[] alsoAt) =>
        new(new Uri(address), mixes, alsoAt.Prepend(address).Select(each => new Uri(each)).ToArray());

    private IRenderedFragment OpenWearing(string picture, bool isPinned = false, string? imported = null)
    {
        _stored = _stored with { ProfileImage = new Uri(picture), AvatarIsPinned = isPinned, ImportedProfileImage = imported == null ? null : new Uri(imported) };
        return Open("/Account?open=name");
    }

    private static string OnTheRow(IRenderedFragment page) => page.Find(".ac-pane .row[data-mark=you] .piu-face img").GetAttribute("src")!;

    private static string InTheList(IRenderedFragment page) => page.Find("[data-row=name] .piu-face img").GetAttribute("src")!;

    private static string OnTheCard(IRenderedFragment page) => page.Find(".ac-avatar > img").GetAttribute("src")!;

    private static string State(IRenderedFragment page) => page.Find(".ac-avatar .piu-tag").TextContent.Trim();

    private static string Corner(IRenderedFragment page) => page.Find(".ac-pane figcaption [role=status]").TextContent.Trim();

    private static string Name(IRenderedFragment page) => page.Find(".ac-chosen h3").TextContent;

    private static string[] Tiles(IRenderedFragment page) => page.FindAll(".ac-picker .pick").Select(tile => string.Join(" ", new[] { tile.QuerySelector(".name")!.TextContent }.Concat(tile.QuerySelectorAll(".mark").Select(mark => mark.TextContent)))).ToArray();

    private static string Tile(IRenderedFragment page, string name) => page.FindAll(".ac-picker .pick").Single(tile => tile.QuerySelector(".name")!.TextContent == name).QuerySelector("img")!.GetAttribute("src")!;

    private static string? PickedTile(IRenderedFragment page) => page.FindAll(".ac-picker .pick:has(input[data-on]) .name").Select(name => name.TextContent).SingleOrDefault();

    private static AngleSharp.Dom.IElement Button(IRenderedFragment page, string words) => page.FindAll(".ac-pane .piu-btn").Single(button => button.TextContent.Trim() == words);

    private static Task Press(IRenderedFragment page, string words) => Button(page, words).ClickAsync(new MouseEventArgs());

    private static Task Undo(IRenderedFragment page) => page.Find("[data-undo]").ClickAsync(new MouseEventArgs());

    private static Task Touch(IRenderedFragment page, string? picture) => page.InvokeAsync(() => page.FindComponent<PicturePick>().Instance.ValueChanged.InvokeAsync(picture));

    private static Task TakeVersion(IRenderedFragment page, int version) => page.FindAll(".ac-two button")[version].ClickAsync(new MouseEventArgs());

    private static Task Find(IRenderedFragment page, string name) => page.InvokeAsync(() => page.FindComponent<TextField>().Instance.ValueChanged.InvokeAsync(name));

    private (string? Name, string? Picture) InTheAppBar => Script.Invocations["wear"].Select(call => ((string?)call.Arguments[0], (string?)call.Arguments[1])).Last();

    private int SignInsRefreshed => JSInterop.Invocations["refreshLogin"].Count;

    [Theory]
    [Trait("Verifies", "AVATAR-004")]
    [InlineData(false, "Auto", "Follows your PIUGAME profile. Every import picks up whatever it wears.", "Change avatar")]
    [InlineData(true, "Pinned", "Imports refresh your scores and game tag but leave this avatar alone.", "Change avatar|Back to Auto")]
    public void ItShowsTheAvatarWhetherItIsPinnedAndWhatImportsDoWithIt(bool isPinned, string state, string line, string buttons)
    {
        var page = OpenWearing(Jeanne, isPinned, Azura);

        Assert.Equal((Jeanne, "Your avatar"), (OnTheCard(page), page.Find(".ac-avatar > img").GetAttribute("alt")));
        Assert.Equal((Jeanne, Jeanne), (OnTheRow(page), InTheList(page)));
        Assert.Equal((state, line), (State(page), page.Find(".ac-avatar .ac-note").TextContent));
        Assert.Equal(buttons.Split('|'), page.FindAll(".ac-you > .ac-avatar .piu-btn").Select(button => button.TextContent.Trim()));
        Assert.Equal(isPinned ? ["Back to Auto"] : [], page.FindAll("[data-auto]").Select(button => button.TextContent.Trim()));
    }

    [Fact]
    [Trait("Verifies", "AVATAR-002")]
    [Trait("Verifies", "AVATAR-004")]
    public void AfterAnImportItIsTheAvatarWornAndNotTheOneTheSignInStillCarries()
    {
        Me = Me with { ProfileImage = new Uri(Azura) };

        var page = OpenWearing(Teddy, imported: Teddy);

        Assert.Equal((Teddy, Teddy, Teddy), (OnTheCard(page), OnTheRow(page), InTheList(page)));
    }

    [Theory]
    [Trait("Verifies", "AVATAR-006")]
    [InlineData(Teddy, "TEDDY")]
    [InlineData(TeddyOnPhoenix, "TEDDY")]
    [InlineData("https://piuimages.arroweclip.se/avatars%2fteddy-p1.png", "TEDDY")]
    [InlineData("https://piuimages.arroweclip.se//avatars/teddy-p1.png", "TEDDY")]
    [InlineData(OtherJeanne, "Jeanne")]
    public async Task ThePickerTakesThePlaceOfTheFieldsAndStartsOnTheAvatarWorn(string worn, string name)
    {
        var page = OpenWearing(worn);
        var atFirst = OnTheRow(page);

        await Press(page, "Change avatar");

        Assert.Empty(page.FindAll(".ac-fields, .ac-avatar"));
        Assert.Equal((name, name), (Name(page), PickedTile(page)));
        Assert.Equal(new[] { "Azura", name == "Jeanne" ? "Jeanne 2 Now" : "Jeanne 2", name == "TEDDY" ? "TEDDY Now" : "TEDDY" }, Tiles(page));
        Assert.Equal(name == "Jeanne" ? OtherJeanne : Teddy, Tile(page, name));
        Assert.Equal(atFirst, OnTheRow(page));
        Assert.True(Button(page, "Use this avatar").HasAttribute("disabled"));
        Assert.Equal("Others see this", Corner(page));
    }

    [Fact]
    [Trait("Verifies", "AVATAR-006")]
    [Trait("Verifies", "AVATAR-009")]
    public async Task WithAnAvatarThatIsNotInTheCatalogTheFirstOneIsSelectedAndCanBeTaken()
    {
        var page = OpenWearing(NotInTheCatalog);

        await Press(page, "Change avatar");

        Assert.Equal(new[] { "Azura", "Jeanne 2", "TEDDY" }, Tiles(page));
        Assert.Equal(("Azura", "Azura", Azura, NotInTheCatalog), (Name(page), PickedTile(page), OnTheRow(page), InTheList(page)));
        await Press(page, "Use this avatar");
        Assert.Equal(new[] { $"pin {Azura}" }, _saves);
    }

    [Fact]
    [Trait("Verifies", "AVATAR-006")]
    public async Task TheButtonWaitsWhileTheCatalogIsReadAndItIsReadOnce()
    {
        var reading = new TaskCompletionSource<IReadOnlyList<AvatarRecord>>();
        Mediator.Setup(m => m.Send(It.IsAny<GetAvatarCatalogQuery>(), It.IsAny<CancellationToken>())).Returns(reading.Task);
        var page = OpenWearing(Azura);
        Mediator.Verify(m => m.Send(It.IsAny<GetAvatarCatalogQuery>(), It.IsAny<CancellationToken>()), Times.Never);

        var pressed = Press(page, "Change avatar");
        Assert.Equal("true", Button(page, "Change avatar").GetAttribute("aria-busy"));
        await Press(page, "Change avatar");
        reading.SetResult(Catalog);
        await pressed;
        await Press(page, "Cancel");
        await Press(page, "Change avatar");

        Assert.Equal(3, Tiles(page).Length);
        Mediator.Verify(m => m.Send(It.IsAny<GetAvatarCatalogQuery>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "AVATAR-006")]
    [Trait("Verifies", "AVATAR-009")]
    public async Task TheOneYouTouchStandsOnYourRowInTheWindowAloneAndCancelTakesItAway()
    {
        var page = OpenWearing(Azura);
        await Press(page, "Change avatar");

        await Touch(page, Teddy);

        Assert.Equal((Teddy, "TEDDY", "TEDDY", Azura), (OnTheRow(page), Name(page), PickedTile(page), InTheList(page)));
        Assert.Equal(new[] { "Azura Now", "Jeanne 2", "TEDDY" }, Tiles(page));
        await Touch(page, null);
        Assert.Equal((Teddy, "TEDDY"), (OnTheRow(page), PickedTile(page)));

        await Press(page, "Cancel");

        Assert.Equal((Azura, Azura, "Auto", "Others see this"), (OnTheRow(page), OnTheCard(page), State(page), Corner(page)));
        Assert.Empty(page.FindAll(".ac-picker"));
        Assert.Empty(_saves);
        Assert.Empty(Script.Invocations["wear"]);
        await Press(page, "Change avatar");
        Assert.Equal(("Azura", Azura), (Name(page), OnTheRow(page)));
    }

    [Fact]
    [Trait("Verifies", "AVATAR-006")]
    public async Task OneThatWasTouchedIsGoneOnceAnotherSettingWasOpen()
    {
        var page = OpenWearing(Azura);
        await Press(page, "Change avatar");
        await Touch(page, Teddy);

        await page.Find("[data-row=theme] .title").ClickAsync(new MouseEventArgs());
        await page.Find("[data-row=name] .title").ClickAsync(new MouseEventArgs());

        Assert.Equal((Azura, Azura), (OnTheRow(page), OnTheCard(page)));
        Assert.Empty(_saves);
    }

    [Theory]
    [Trait("Verifies", "AVATAR-006")]
    [Trait("Verifies", "ACCOUNT-021")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task OnAPhoneTheSameSettingPressedAgainStartsAfreshAndBesideTheListItStays(bool isWide)
    {
        TheWindowIs(isWide);
        var page = OpenWearing(Azura);
        await Press(page, "Change avatar");
        await Touch(page, Teddy);

        await page.Find("[data-row=name] .title").ClickAsync(new MouseEventArgs());

        Assert.Equal((isWide ? 1 : 0, isWide ? Teddy : Azura), (page.FindAll(".ac-picker").Count, OnTheRow(page)));
    }

    [Fact]
    [Trait("Verifies", "AVATAR-007")]
    public async Task ItSaysWhereAnAvatarIsAvailableAndOffersBothVersionsOfOneThatHasTwo()
    {
        var page = OpenWearing(Teddy);
        await Press(page, "Change avatar");
        Assert.Equal("Available inXXPhoenixPhoenix 2", string.Concat(page.Find(".ac-chosen p").TextContent.Split('\n', StringSplitOptions.TrimEntries)));
        Assert.Equal(new[] { "XX" }, page.FindAll(".ac-chosen .piu-tag[aria-hidden]").Select(tag => tag.TextContent.Trim()));
        Assert.Empty(page.FindAll(".ac-two"));

        await Touch(page, Jeanne);

        Assert.Empty(page.FindAll(".ac-chosen .piu-tag[aria-hidden]"));
        Assert.Equal(new[] { "Phoenix 2 true", "XX, Phoenix false" }, Versions());
        await TakeVersion(page, 1);
        Assert.Equal((OtherJeanne, OtherJeanne, "Jeanne"), (OnTheRow(page), Tile(page, "Jeanne"), PickedTile(page)));
        Assert.Equal(new[] { "Phoenix 2 false", "XX, Phoenix true" }, Versions());

        await Touch(page, Azura);
        await Touch(page, Jeanne);
        Assert.Equal(Jeanne, OnTheRow(page));

        string[] Versions() => page.FindAll(".ac-two button").Select(button => $"{button.GetAttribute("aria-label")} {button.GetAttribute("aria-pressed")}").ToArray();
    }

    [Theory]
    [Trait("Verifies", "AVATAR-008")]
    [InlineData("", "3 avatars", "Azura Now|Jeanne 2|TEDDY")]
    [InlineData("  ", "3 avatars", "Azura Now|Jeanne 2|TEDDY")]
    [InlineData("jean", "1 of 3", "Jeanne 2")]
    [InlineData(" Teddy ", "1 of 3", "TEDDY")]
    [InlineData("zzz", "0 of 3", "")]
    public async Task SearchNarrowsTheListAndKeepsTheOneYouTouched(string sought, string count, string tiles)
    {
        var page = OpenWearing(Azura);
        await Press(page, "Change avatar");
        await Touch(page, Teddy);

        await Find(page, sought);

        Assert.Equal(count, page.Find(".ac-picker [role=status]").TextContent);
        Assert.Equal(tiles.Split('|', StringSplitOptions.RemoveEmptyEntries), Tiles(page));
        Assert.Equal(tiles.Length == 0, page.FindAll(".ac-picker > .ac-note").Any(line => line.TextContent == "No avatar by that name."));
        Assert.Equal(("TEDDY", Teddy), (Name(page), OnTheRow(page)));
    }

    [Theory]
    [Trait("Verifies", "AVATAR-009")]
    [Trait("Verifies", "ACCOUNT-023")]
    [InlineData(false, null, "pin " + Azura + "|unpin", "Auto")]
    [InlineData(false, Azura, "unpin", "Auto")]
    [InlineData(true, null, "pin " + Azura, "Pinned")]
    [InlineData(true, TeddyOnPhoenix, "pin " + Azura, "Pinned")]
    public async Task UseThisAvatarPinsItEverywhereAndUndoGivesBackWhatWasThere(bool wasPinned, string? imported, string undone, string state)
    {
        var page = OpenWearing(Azura, wasPinned, imported);
        await Press(page, "Change avatar");
        await Touch(page, Jeanne);
        await TakeVersion(page, 1);

        await Press(page, "Use this avatar");

        Assert.Equal(new[] { $"pin {OtherJeanne}" }, _saves);
        Assert.Equal((OtherJeanne, OtherJeanne, OtherJeanne, "Pinned"), (OnTheRow(page), OnTheCard(page), InTheList(page), State(page)));
        Assert.Equal("SavedUndo", Corner(page));
        Assert.Equal((("NIGHTJAR", OtherJeanne), 1), (InTheAppBar, SignInsRefreshed));
        _saves.Clear();

        await Undo(page);

        Assert.Equal(undone.Split('|'), _saves);
        Assert.Equal((new Uri(Azura), wasPinned, imported == null ? null : new Uri(imported)), (_stored.ProfileImage, _stored.AvatarIsPinned, _stored.ImportedProfileImage));
        Assert.Equal((Azura, Azura, Azura, state), (OnTheRow(page), OnTheCard(page), InTheList(page), State(page)));
        Assert.Equal("Put back", Corner(page));
        Assert.Equal((("NIGHTJAR", Azura), 2), (InTheAppBar, SignInsRefreshed));
    }

    [Theory]
    [Trait("Verifies", "AVATAR-011")]
    [Trait("Verifies", "ACCOUNT-023")]
    [InlineData(Azura, Azura)]
    [InlineData(null, Teddy)]
    public async Task BackToAutoPutsOnTheLastImportedOneAndUndoPinsTheOldOneAgain(string? imported, string onAuto)
    {
        var page = OpenWearing(Teddy, isPinned: true, imported);

        await Press(page, "Back to Auto");

        Assert.Equal((onAuto, onAuto, onAuto, "Auto"), (OnTheRow(page), OnTheCard(page), InTheList(page), State(page)));
        Assert.Equal((new Uri(onAuto), false), (_stored.ProfileImage, _stored.AvatarIsPinned));
        Assert.Equal(("SavedUndo", ("NIGHTJAR", onAuto)), (Corner(page), InTheAppBar));

        await Undo(page);

        Assert.Equal((new Uri(Teddy), true), (_stored.ProfileImage, _stored.AvatarIsPinned));
        Assert.Equal((Teddy, "Pinned"), (OnTheRow(page), State(page)));
    }

    [Fact]
    [Trait("Verifies", "AVATAR-011")]
    public async Task BackToAutoShowsWhatAnImportFoundSinceThePageWasOpened()
    {
        var page = OpenWearing(Teddy, isPinned: true, Azura);
        _stored = _stored with { ImportedProfileImage = new Uri(Jeanne) };

        await Press(page, "Back to Auto");

        Assert.Equal((Jeanne, Jeanne, ("NIGHTJAR", Jeanne)), (OnTheRow(page), InTheList(page), InTheAppBar));
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-023")]
    public async Task ANameAndAnAvatarAreEachSavedAloneAndOneUndoTakesBothBack()
    {
        var page = OpenWearing(Azura, imported: Azura);
        await page.InvokeAsync(() => page.FindComponent<TextField>().Instance.ValueChanged.InvokeAsync("StepQueen"));
        await page.Find(".ac-fields .piu-field").TriggerEventAsync("onfocusout", new FocusEventArgs());
        Assert.Equal(("StepQueen", null), InTheAppBar);
        await Press(page, "Change avatar");
        await Touch(page, Teddy);
        await Press(page, "Use this avatar");
        Assert.Equal(new[] { "name StepQueen", $"pin {Teddy}" }, _saves);

        await Undo(page);

        Assert.Equal(new[] { "name NIGHTJAR", "unpin" }, _saves[2..]);
        Assert.Equal((Azura, ("NIGHTJAR", Azura)), (OnTheRow(page), InTheAppBar));
    }

    [Fact]
    [Trait("Verifies", "AVATAR-009")]
    public async Task OneTouchedWhileTheLastIsStillBeingSavedStaysOnTheRowAndIsNotSaved()
    {
        var saving = new TaskCompletionSource();
        _pinning = saving.Task;
        var page = OpenWearing(Azura);
        await Press(page, "Change avatar");
        await Touch(page, Teddy);
        var used = Press(page, "Use this avatar");
        Assert.Equal((Teddy, Teddy), (OnTheRow(page), InTheList(page)));

        await Press(page, "Change avatar");
        await Touch(page, Jeanne);
        saving.SetResult();
        await used;

        Assert.Equal((Jeanne, "Jeanne", Teddy), (OnTheRow(page), PickedTile(page), InTheList(page)));
        Assert.Equal(new[] { "Azura", "Jeanne 2", "TEDDY Now" }, Tiles(page));
        Assert.Equal(new[] { $"pin {Teddy}" }, _saves);

        await Undo(page);

        Assert.Empty(page.FindAll(".ac-picker"));
        Assert.Equal((Azura, Azura), (OnTheRow(page), OnTheCard(page)));
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-023")]
    public async Task AnAvatarThatCouldNotBeSavedIsSaidAndTheOldOneStands()
    {
        _pinning = Task.FromException(new InvalidOperationException());
        var page = OpenWearing(Azura);
        await Press(page, "Change avatar");
        await Touch(page, Teddy);

        await Press(page, "Use this avatar");

        Assert.Contains(JSInterop.Invocations, call => call.Identifier == "PIU.toast" && $"{call.Arguments[1]}".Contains("That didn’t work."));
        Assert.Equal((Azura, Azura, Azura, "Auto"), (OnTheRow(page), OnTheCard(page), InTheList(page), State(page)));
    }
}
