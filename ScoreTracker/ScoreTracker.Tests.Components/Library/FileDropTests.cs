using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class FileDropTests : ComponentTestBase
{
    private const string Photo = "image/*";

    private readonly List<string?> _heard = [];

    public FileDropTests()
    {
        this.RenderInteractive();
    }

    [Theory]
    [InlineData("image/*", "Drop a photo here, or choose one", "Add a photo", "JPG or PNG, up to 10 MB")]
    [InlineData(".jpg,.jpeg", "Drop a photo here, or choose one", "Add a photo", "JPG, up to 10 MB")]
    [InlineData(".csv", "Drop a CSV file here, or choose one", "Add a CSV file", "CSV, up to 10 MB")]
    [InlineData(".csv, .xlsx, .txt", "Drop a CSV, XLSX or TXT file here, or choose one", "Add a CSV, XLSX or TXT file", "CSV, XLSX or TXT, up to 10 MB")]
    public void EmptyItSaysWhatItTakesAndHowMuch(string accept, string wide, string onAPhone, string fits)
    {
        var drop = Draw(accept);

        Assert.Equal(("empty", wide, onAPhone, fits), (State(drop), drop.Find(".say > .wide").TextContent, drop.Find(".say > .thin").TextContent, How(drop)));
        Assert.Equal((accept, "10"), (drop.Find(".piu-drop").GetAttribute("data-accept"), drop.Find(".piu-drop").GetAttribute("data-max")));
        Assert.Equal(wide.Contains("photo", StringComparison.Ordinal), drop.Find(".piu-drop").HasAttribute("data-photo"));
        Assert.Equal("", Said(drop));
    }

    [Theory]
    [Trait("Verifies", "LIB-019")]
    [InlineData(Photo, "result.pdf", "kind", "That’s a PDF. A photo is needed.")]
    [InlineData(Photo, "clip.mov", "kind", "That’s a video. A photo is needed.")]
    [InlineData(Photo, "scores.xlsx", "kind", "That’s an Excel file. A photo is needed.")]
    [InlineData(Photo, "game.exe", "kind", "That’s an EXE file. A photo is needed.")]
    [InlineData(Photo, "steps.ucs", "kind", "That’s a UCS file. A photo is needed.")]
    [InlineData(Photo, "README", "kind", "That’s a file without a kind. A photo is needed.")]
    [InlineData(Photo, "October", "folder", "That’s a folder. A photo is needed.")]
    [InlineData(".csv", "IMG_2043.jpg", "kind", "That’s a picture. A CSV file is needed.")]
    [InlineData(".csv", "scores.csv", "size", "That’s 24.6 MB. The most is 10 MB.")]
    [InlineData(Photo, "IMG_2043.HEIC", "broken", "A HEIC photo can’t be opened here. Save it as a JPG first.")]
    [InlineData(Photo, "IMG_2043.jpg", "broken", "That photo can’t be opened. Try another.")]
    public async Task WhatDoesNotFitIsSaidInTheBoxAndNeverHandedOn(string accept, string name, string problem, string says)
    {
        var drop = Draw(accept);

        await SayAsync(drop, name, 24_600_000, problem);

        Assert.Equal(("wrong", says, says, "true"), (State(drop), Words(drop), Said(drop), drop.Find("input").GetAttribute("aria-invalid")));
        Assert.Contains(drop.Find(".say").Id!, drop.Find("input").GetAttribute("aria-describedby")!.Split(' '));
        Assert.Empty(drop.FindAll(".piu-field > .error"));
        Assert.Empty(_heard);
    }

    [Fact]
    public async Task AFileThatFitsIsHandedOnOnceAndTheXTakesItAway()
    {
        var drop = Draw(Photo);

        await GiveAsync(drop, "IMG_2043.jpg", 3_100_000);
        Assert.Equal(("done", "IMG_2043.jpg", "3.1 MB", "IMG_2043.jpg is there"), (State(drop), Words(drop), How(drop), Said(drop)));
        Assert.Equal(["IMG_2043.jpg"], _heard);

        await drop.Find("[data-gone]").ClickAsync(new());
        Assert.Equal(("empty", "Removed"), (State(drop), Said(drop)));
        Assert.Equal(["IMG_2043.jpg", null], _heard);
    }

    [Fact]
    [Trait("Verifies", "LIB-019")]
    public async Task AWrongFileTakesTheOneBeforeItAwayFromThePageToo()
    {
        var drop = Draw(Photo);
        await GiveAsync(drop, "IMG_2043.jpg", 3_100_000);

        await SayAsync(drop, "result.pdf", 84_000, "kind");

        Assert.Equal(["IMG_2043.jpg", null], _heard);
        Assert.Equal("wrong", State(drop));
        await GiveAsync(drop, "IMG_2044.jpg", 2_000_000);
        Assert.Equal(("done", "IMG_2044.jpg"), (State(drop), Words(drop)));
    }

    [Fact]
    public async Task APhotoMadeSmallerSaysFromWhatAndKeepsItsOwnName()
    {
        var drop = Draw(Photo);
        await SayAsync(drop, "20261021_221407.png", 14_200_000, isBeingMadeSmaller: true);
        Assert.Equal(("sending", "Making it smaller…", "Making it smaller…"), (State(drop), How(drop), Said(drop)));

        await GiveAsync(drop, "20261021_221407.png", 14_200_000, as_: "20261021_221407.jpg", now: 400_000);

        Assert.Equal(("done", "400 KB, made smaller from 14.2 MB"), (State(drop), How(drop)));
        Assert.Equal(["20261021_2", "21407.png"], drop.FindAll(".file > :is(.a, .z)").Select(half => half.TextContent));
        Assert.Equal(["20261021_221407.jpg"], _heard);
    }

    [Fact]
    public async Task OnItsWayItSaysHowFarAndThereOnceItIs()
    {
        var drop = Draw(Photo, p => p.Add(d => d.Progress, .4));
        await GiveAsync(drop, "IMG_2043.jpg", 3_100_000);
        Assert.Equal(("sending", "40% sent", "40", "--p:0.4", "Sending"), (State(drop), How(drop), drop.Find("[role=progressbar]").GetAttribute("aria-valuenow"), drop.Find(".box").GetAttribute("style"), Said(drop)));

        drop.SetParametersAndRender(p => p.Add(d => d.Progress, 1d).Add(d => d.PreviewUrl, "/photos/7.jpg"));

        Assert.Equal(("done", "3.1 MB", "Sent", "/photos/7.jpg"), (State(drop), How(drop), Said(drop), drop.Find(".pic > img").GetAttribute("src")));
    }

    [Fact]
    [Trait("Verifies", "LIB-014")]
    public async Task WhatThrowsStartsAgainByItselfOnceAndThenWaitsForTryAgain()
    {
        var works = false;
        var drop = RenderComponent<FileDrop>(p => p.Add(d => d.Label, "Photo").Add(d => d.Accept, Photo).Add(d => d.OnFile, EventCallback.Factory.Create<IBrowserFile?>(this, file =>
        {
            _heard.Add(file?.Name);
            if (!works) throw new TimeoutException();
        })));

        var sending = GiveAsync(drop, "IMG_2043.jpg", 3_100_000);
        Assert.Equal(("sending", "Connection lost. Starting again…"), (State(drop), How(drop)));
        await sending;
        Assert.Equal(("failed", "Connection lost.", 2), (State(drop), How(drop), _heard.Count));

        works = true;
        await drop.Find(".acts [data-again]").ClickAsync(new());
        Assert.Equal(("done", 3), (State(drop), _heard.Count));
    }

    [Fact]
    public async Task APressOnTryAgainRightAfterRemoveDoesNothing()
    {
        var drop = Draw(Photo);
        await GiveAsync(drop, "IMG_2043.jpg", 3_100_000);
        await drop.Find("[data-gone]").ClickAsync(new());
        var before = _heard.Count;

        await drop.Find(".acts [data-again]").ClickAsync(new());

        Assert.Equal(before, _heard.Count);
        Assert.Equal("Removed", Said(drop));
    }

    [Fact]
    public async Task TakenAwayWhileItWaitsToStartAgainItStaysAway()
    {
        var drop = RenderComponent<FileDrop>(p => p.Add(d => d.Label, "Photo").Add(d => d.Accept, Photo).Add(d => d.OnFile, EventCallback.Factory.Create<IBrowserFile?>(this, file =>
        {
            _heard.Add(file?.Name);
            if (file != null) throw new TimeoutException();
        })));
        var sending = GiveAsync(drop, "IMG_2043.jpg", 3_100_000);

        await drop.Find("[data-gone]").ClickAsync(new());
        await sending;

        Assert.Equal(["IMG_2043.jpg", null], _heard);
        Assert.Equal("empty", State(drop));
    }

    [Fact]
    public async Task WhatThePageFindsWrongIsSaidInTheBoxAndAPictureItHasIsThereFromTheStart()
    {
        var drop = Draw(".csv");
        await GiveAsync(drop, "scores.csv", 84_000);
        drop.SetParametersAndRender(p => p.Add(d => d.Error, "There’s no Score column in it."));
        Assert.Equal(("wrong", "There’s no Score column in it."), (State(drop), Words(drop)));

        var saved = Draw(Photo, p => p.Add(d => d.PreviewUrl, "/photos/7.jpg"));
        Assert.Equal(("done", "/photos/7.jpg", ""), (State(saved), saved.Find(".pic > img").GetAttribute("src"), Said(saved)));
        await saved.Find("[data-gone]").ClickAsync(new());
        Assert.Contains(null, _heard);
    }

    [Fact]
    public async Task AFileOverTheMostNeverReachesThePageWhateverTheBrowserSaidOfIt()
    {
        var drop = Draw(".csv", p => p.Add(d => d.MaxMb, 2));

        await GiveAsync(drop, "scores.csv", 1_000, now: 2_100_000);

        Assert.Equal(("wrong", "That’s 2.1 MB. The most is 2 MB."), (State(drop), Words(drop)));
        Assert.Empty(_heard);
    }

    [Theory]
    [InlineData("our_first_pass_of_it_🎉_abc.jpg", "our_first_pass_of_it_", "🎉_abc.jpg")]
    [InlineData("IMG_2043.jpg", null, null)]
    [InlineData("a_file_without_an_ending", "a_file_witho", "ut_an_ending")]
    public async Task ALongNameKeepsItsStartAndItsKind(string name, string? start, string? end)
    {
        var drop = Draw(Photo);
        await GiveAsync(drop, name, 3_100_000);

        Assert.Equal((start, end), (drop.FindAll(".file > .a").SingleOrDefault()?.TextContent, drop.FindAll(".file > .z").SingleOrDefault()?.TextContent));
        Assert.Equal(name, drop.FindAll(".file > .piu-hide").SingleOrDefault()?.TextContent ?? drop.Find(".file").TextContent);
    }

    [Fact]
    [Trait("Verifies", "LIB-002")]
    public void TheCameraAndTheChooserHaveNamesAndWhatIsOffSaysWhy()
    {
        var drop = Draw(Photo, p => p.Add(d => d.Camera, true).Add(d => d.Disabled, true).Add(d => d.Why, "The qualifier closed on 12 Oct."));

        Assert.Equal("Take a photo: Photo of the result screen", drop.Find("[capture]").GetAttribute("aria-label"));
        Assert.All(drop.FindAll("input"), input => Assert.True(input.HasAttribute("disabled")));
        Assert.Equal((drop.Find(".file-in").Id, "The qualifier closed on 12 Oct."), (drop.Find(".label > label").GetAttribute("for"), drop.Find(".help").TextContent));
        Assert.Empty(Draw(Photo).FindAll("[capture]"));
        Assert.Equal("A photo", Draw(Photo, label: "").Find(".file-in").GetAttribute("aria-label"));
    }

    private IRenderedComponent<FileDrop> Draw(string accept, Action<ComponentParameterCollectionBuilder<FileDrop>>? more = null, string label = "Photo of the result screen") => RenderComponent<FileDrop>(p =>
    {
        p.Add(d => d.Label, label).Add(d => d.Accept, accept).Add(d => d.OnFile, EventCallback.Factory.Create<IBrowserFile?>(this, file => _heard.Add(file?.Name)));
        more?.Invoke(p);
    });

    private static Task SayAsync(IRenderedFragment drop, string name, long size, string? problem = null, bool isBeingMadeSmaller = false) =>
        drop.Find(".box").TriggerEventAsync("onfilegiven", new FileGivenEventArgs { Name = name, Size = size, Problem = problem, IsBeingMadeSmaller = isBeingMadeSmaller });

    private static async Task GiveAsync(IRenderedFragment drop, string name, long size, string? as_ = null, long? now = null)
    {
        await SayAsync(drop, name, size);
        var chooser = ((IRenderedComponent<FileDrop>)drop).FindComponent<InputFile>();
        await chooser.InvokeAsync(() => chooser.Instance.OnChange.InvokeAsync(new InputFileChangeEventArgs([new File(as_ ?? name, now ?? size)])));
    }

    private static string? State(IRenderedFragment drop) => drop.Find(".piu-drop").GetAttribute("data-drop");

    private static string Words(IRenderedFragment drop) => drop.Find(".say").TextContent.Trim();

    private static string How(IRenderedFragment drop) => drop.Find(".how").TextContent;

    private static string Said(IRenderedFragment drop) => drop.Find("[role=status]").TextContent;

    private sealed record File(string Name, long Size) : IBrowserFile
    {
        public DateTimeOffset LastModified => default;

        public string ContentType => "image/jpeg";

        public Stream OpenReadStream(long maxAllowedSize = 512000, CancellationToken cancellationToken = default) => Stream.Null;
    }
}
