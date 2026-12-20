using AngleSharp.Dom;
using Bunit;
using MudBlazor;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components.Account;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class AvatarPickerDialogTests : ComponentTestBase
{
    private static readonly Uri P2Teddy = new("https://piuimages.arroweclip.se/avatars/p2/teddy.png");
    private static readonly Uri P1Teddy = new("https://piuimages.arroweclip.se/avatars/teddy-p1.png");
    private static readonly Uri P2Jeanne = new("https://piuimages.arroweclip.se/avatars/p2/jeanne.png");
    private static readonly Uri P1Jeanne = new("https://piuimages.arroweclip.se/avatars/jeanne.png");
    private static readonly Uri P2Azura = new("https://piuimages.arroweclip.se/avatars/p2/azura.png");

    private static IReadOnlyList<AvatarRecord> Catalog()
    {
        return new[]
        {
            new AvatarRecord("Azura", new[] { MixEnum.Phoenix, MixEnum.Phoenix2 },
                new[] { new AvatarPictureRecord(P2Azura, new[] { MixEnum.Phoenix2 }, new[] { P2Azura }) }),
            new AvatarRecord("Jeanne", new[] { MixEnum.XX, MixEnum.Phoenix, MixEnum.Phoenix2 },
                new[]
                {
                    new AvatarPictureRecord(P2Jeanne, new[] { MixEnum.Phoenix2 }, new[] { P2Jeanne }),
                    new AvatarPictureRecord(P1Jeanne, new[] { MixEnum.XX, MixEnum.Phoenix }, new[] { P1Jeanne })
                }),
            new AvatarRecord("TEDDY", new[] { MixEnum.Phoenix, MixEnum.Phoenix2 },
                new[]
                {
                    new AvatarPictureRecord(P2Teddy, new[] { MixEnum.Phoenix, MixEnum.Phoenix2 },
                        new[] { P2Teddy, P1Teddy })
                })
        };
    }

    private IRenderedFragment RenderDialog(Uri? current = null, Action<Uri>? onPicked = null)
    {
        return RenderDialog(out _, current, onPicked);
    }

    private IRenderedFragment RenderDialog(out IRenderedComponent<AvatarPickerDialog> dialog,
        Uri? current = null, Action<Uri>? onPicked = null)
    {
        var fragment = Render(builder =>
        {
            builder.OpenComponent<MudDialogProvider>(0);
            builder.CloseComponent();
            builder.OpenComponent<AvatarPickerDialog>(1);
            builder.AddAttribute(2, nameof(AvatarPickerDialog.Avatars), Catalog());
            builder.AddAttribute(3, nameof(AvatarPickerDialog.Current), current ?? P2Teddy);
            builder.AddAttribute(4, nameof(AvatarPickerDialog.Visible), true);
            builder.AddAttribute(5, nameof(AvatarPickerDialog.OnPicked),
                EventCallback.Factory.Create<Uri>(this, u => onPicked?.Invoke(u)));
            builder.CloseComponent();
        });
        dialog = fragment.FindComponent<AvatarPickerDialog>();
        return fragment;
    }

    [Fact]
    [Trait("Verifies", "AVATAR-005")]
    public void ListsEveryAvatarInCatalogOrder()
    {
        var tiles = RenderDialog().FindAll(".av-tile .av-tname").Select(t => t.TextContent.Trim()).ToArray();

        Assert.Equal(new[] { "Azura", "Jeanne", "TEDDY" }, tiles);
    }

    [Fact]
    [Trait("Verifies", "AVATAR-006")]
    public void OpensOnTheAvatarAlreadyWorn()
    {
        var cut = RenderDialog(current: P2Teddy);

        Assert.Equal("TEDDY", cut.Find(".av-strip-name").TextContent.Trim());
        Assert.Contains("Avatar In Use", cut.Find(".av-tile.av-on").TextContent);
    }

    [Fact]
    [Trait("Verifies", "AVATAR-008")]
    public async Task SearchNarrowsByNameCaseInsensitively()
    {
        var cut = RenderDialog();

        await cut.Find(".av-toolbar input").InputAsync(new ChangeEventArgs { Value = "jean" });

        var tiles = cut.FindAll(".av-tile .av-tname").Select(t => t.TextContent.Trim()).ToArray();
        Assert.Equal(new[] { "Jeanne" }, tiles);
        Assert.Contains("1 of 3", cut.Find(".av-count").TextContent);
    }

    [Fact]
    [Trait("Verifies", "AVATAR-008")]
    public async Task SearchWithNoMatchSaysSoRatherThanRenderingAnEmptyGrid()
    {
        var cut = RenderDialog();

        await cut.Find(".av-toolbar input").InputAsync(new ChangeEventArgs { Value = "zzz" });

        Assert.Empty(cut.FindAll(".av-tile"));
        Assert.NotNull(cut.Find(".av-empty"));
    }

    [Fact]
    [Trait("Verifies", "AVATAR-007")]
    public async Task OnlyAnAvatarWithASecondPictureOffersTheChooser()
    {
        var cut = RenderDialog();

        Assert.Empty(cut.FindAll(".av-vbtn"));

        await cut.FindAll(".av-tile")[1].ClickAsync(new MouseEventArgs());

        Assert.Equal(2, cut.FindAll(".av-vbtn").Count);
        Assert.Equal("Jeanne", cut.Find(".av-strip-name").TextContent.Trim());
    }

    [Fact]
    [Trait("Verifies", "AVATAR-009")]
    public async Task PickingReportsTheSelectedPicture()
    {
        Uri? picked = null;
        var cut = RenderDialog(onPicked: u => picked = u);

        await cut.FindAll(".av-tile")[0].ClickAsync(new MouseEventArgs());
        await cut.Find(".av-strip button.mud-button-filled").ClickAsync(new MouseEventArgs());

        Assert.Equal(P2Azura, picked);
    }

    [Fact]
    [Trait("Verifies", "AVATAR-009")]
    public async Task PickingASecondVersionReportsThatPictureNotTheFirst()
    {
        Uri? picked = null;
        var cut = RenderDialog(onPicked: u => picked = u);

        await cut.FindAll(".av-tile")[1].ClickAsync(new MouseEventArgs());
        await cut.FindAll(".av-vbtn")[1].ClickAsync(new MouseEventArgs());
        await cut.Find(".av-strip button.mud-button-filled").ClickAsync(new MouseEventArgs());

        Assert.Equal(P1Jeanne, picked);
    }

    [Fact]
    [Trait("Verifies", "AVATAR-007")]
    public async Task SelectingAnotherAvatarResetsToItsFirstPicture()
    {
        Uri? picked = null;
        var cut = RenderDialog(onPicked: u => picked = u);

        await cut.FindAll(".av-tile")[1].ClickAsync(new MouseEventArgs());
        await cut.FindAll(".av-vbtn")[1].ClickAsync(new MouseEventArgs());
        await cut.FindAll(".av-tile")[2].ClickAsync(new MouseEventArgs());
        await cut.Find(".av-strip button.mud-button-filled").ClickAsync(new MouseEventArgs());

        Assert.Equal(P2Teddy, picked);
    }

    [Fact]
    [Trait("Verifies", "AVATAR-007")]
    public void AvailabilityShowsEveryMixWithTheAbsentOnesMarkedOff()
    {
        var cut = RenderDialog(current: P2Azura);

        var tags = cut.FindAll(".av-mixtag");
        Assert.Equal(3, tags.Count);
        Assert.Single(cut.FindAll(".av-mixtag.av-off"));
        Assert.Contains(MixEnum.XX.GetName(), cut.Find(".av-mixtag.av-off").TextContent);
    }

    [Fact]
    [Trait("Verifies", "AVATAR-006")]
    public void RecognisesTheMirrorPathTheOtherMixServesTheSamePictureAt()
    {
        var cut = RenderDialog(current: P1Teddy);

        Assert.Equal("TEDDY", cut.Find(".av-strip-name").TextContent.Trim());
        Assert.Contains("Avatar In Use", cut.Find(".av-tile.av-on").TextContent);
    }

    [Theory]
    [InlineData("https://piuimages.arroweclip.se/avatars%2fteddy-p1.png")]
    [InlineData("https://piuimages.arroweclip.se//avatars/teddy-p1.png")]
    [Trait("Verifies", "AVATAR-006")]
    public void RecognisesTheMalformedUrlsOlderWritesLeftBehind(string worn)
    {
        var cut = RenderDialog(current: new Uri(worn));

        Assert.Equal("TEDDY", cut.Find(".av-strip-name").TextContent.Trim());
    }

    [Fact]
    [Trait("Verifies", "AVATAR-006")]
    public void AnUncataloguedAvatarSelectsNothingRatherThanBadgingTheWrongTile()
    {
        var cut = RenderDialog(current: new Uri("https://piuimages.arroweclip.se/avatars/unknown.png"));

        Assert.Empty(cut.FindAll(".av-now"));
        Assert.Equal("Azura", cut.Find(".av-strip-name").TextContent.Trim());
    }

    [Fact]
    [Trait("Verifies", "AVATAR-009")]
    public async Task PickingTwiceInOneSessionWorks()
    {
        var picks = new List<Uri>();
        var cut = RenderDialog(out _, onPicked: picks.Add);

        await cut.FindAll(".av-tile")[0].ClickAsync(new MouseEventArgs());
        await cut.Find(".av-strip button.mud-button-filled").ClickAsync(new MouseEventArgs());
        await cut.FindAll(".av-tile")[1].ClickAsync(new MouseEventArgs());
        await cut.Find(".av-strip button.mud-button-filled").ClickAsync(new MouseEventArgs());

        Assert.Equal(new[] { P2Azura, P2Jeanne }, picks);
    }

    [Fact]
    [Trait("Verifies", "AVATAR-006")]
    public void ChangingWhatIsWornMovesTheSelection()
    {
        var cut = RenderDialog(out var dialog, current: P2Azura);
        Assert.Equal("Azura", cut.Find(".av-strip-name").TextContent.Trim());

        dialog.SetParametersAndRender(p => p.Add(x => x.Current, P2Teddy));

        Assert.Equal("TEDDY", cut.Find(".av-strip-name").TextContent.Trim());
        Assert.Contains("Avatar In Use", cut.Find(".av-tile.av-on").TextContent);
    }

    [Fact]
    [Trait("Verifies", "AVATAR-006")]
    public void TheWornTileShowsTheArtYouAreWearingNotTheCanonicalCopy()
    {
        var cut = RenderDialog(current: P1Jeanne);

        var worn = cut.Find(".av-tile.av-on img");
        Assert.Equal(P1Jeanne.ToString(), worn.GetAttribute("src"));
    }
}
