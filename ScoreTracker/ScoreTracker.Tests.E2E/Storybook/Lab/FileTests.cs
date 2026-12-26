using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class FileTests(StorybookFixture storybook) : LabTest(storybook)
{
    private static readonly FilePayload Pdf = new() { Name = "result.pdf", MimeType = "application/pdf", Buffer = "%PDF-1.7"u8.ToArray() };

    private static readonly FilePayload Scores = new() { Name = "scores.csv", MimeType = "text/csv", Buffer = "Song,Difficulty,Score"u8.ToArray() };

    private ILocator Photo => Page.Locator("#photo");

    private ILocator Words => Page.Locator("#photo .say");

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ABigPhotoIsMadeSmallerInTheBrowserAndArrivesWhole(Engine engine)
    {
        await OpenAsync("LiveFiles", engine);
        await Photo.Locator(".file-in").SetInputFilesAsync(await PhotoAsync("night_out.png", 3000, 2000));

        await Expect(Box("page-photo")).ToHaveTextAsync("night_out.jpg, True");
        await Expect(Words).ToContainTextAsync("night_out.png");
        await Expect(Photo.Locator(".how")).ToContainTextAsync("made smaller from");
        Assert.Equal("2400 by 1600", await Photo.EvaluateAsync<string>("async drop => { const photo = await createImageBitmap(drop.querySelector('.file-in').files[0]); return `${photo.width} by ${photo.height}`; }"));
        await Expect(Photo.Locator(".pic > img[data-mine]")).ToBeVisibleAsync();
        await TicksAsync(2);
        await Expect(Photo.Locator(".pic > img[data-mine]")).ToBeVisibleAsync();

        await Button("Remove").First.ClickAsync();
        await Expect(Box("page-photo")).ToHaveTextAsync("taken away");
        await Expect(Photo.Locator(".pic > img")).ToHaveCountAsync(0);
        await Expect(Photo.Locator(".file-in")).ToBeFocusedAsync();
    }

    [Theory]
    [Trait("Verifies", "LIB-019")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WhatDoesNotFitSaysSoAndThePageNeverSeesIt(Engine engine)
    {
        await OpenAsync("LiveFiles", engine);
        await Photo.Locator(".file-in").SetInputFilesAsync(Pdf);
        await Expect(Words).ToHaveTextAsync("That’s a PDF. A photo is needed.");
        await Photo.Locator("[capture]").SetInputFilesAsync(new FilePayload { Name = "broken.jpg", MimeType = "image/jpeg", Buffer = Pdf.Buffer });
        await Expect(Words).ToHaveTextAsync("That photo can’t be opened. Try another.");
        await Page.Locator("#scores .file-in").SetInputFilesAsync(new FilePayload { Name = Scores.Name, MimeType = Scores.MimeType, Buffer = new byte[1_200_000] });
        await Expect(Page.Locator("#scores .say")).ToHaveTextAsync("That’s 1.2 MB. The most is 1 MB.");

        await Expect(Box("page-photo")).ToHaveTextAsync("nothing");
        await Expect(Box("page-scores")).ToHaveTextAsync("nothing");
        await Photo.Locator("[capture]").SetInputFilesAsync(await PhotoAsync("small.jpg", 300, 200));
        await Expect(Box("page-photo")).ToHaveTextAsync("small.jpg, True");
    }

    [Theory]
    [Trait("Verifies", "LIB-014")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WhatDidNotArriveStartsAgainOnceAndThenOnAPress(Engine engine)
    {
        await OpenAsync("LiveFiles", engine);
        await Page.Locator("#scores .file-in").SetInputFilesAsync(Scores);
        await Expect(Page.Locator("#scores .how")).ToHaveTextAsync("Connection lost. Starting again…");
        await Expect(Page.Locator("#scores .how")).ToHaveTextAsync("Connection lost.");

        await Page.Locator("#scores .acts [data-again]").ClickAsync();
        await Expect(Box("page-scores")).ToHaveTextAsync("scores.csv, True");
        await Expect(Page.Locator("#scores .how")).ToHaveTextAsync("1 KB");
        await Expect(Page.Locator("#scores .file-in")).ToBeFocusedAsync();
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task HeldOverThePageEveryBoxLightsUpAndSaysBeforehandWhatItThinks(Engine engine)
    {
        await OpenAsync("LiveFiles", engine);
        await DragAsync("#photo .box", "dragover", "image/jpeg");
        await Expect(Photo).ToHaveAttributeAsync("data-over", "");
        await Expect(Page.Locator("#scores[data-near]")).ToHaveCountAsync(1);
        await Expect(Photo.Locator(".let")).ToHaveTextAsync("Let go to add it");
        await DragAsync("#photo .box", "dragover", "application/pdf");
        await Expect(Photo).ToHaveAttributeAsync("data-over", "no");
        await Expect(Photo.Locator(".let")).ToHaveTextAsync("That’s a PDF");

        await DragAsync("#own", "dragover", "image/jpeg");
        await Expect(Page.Locator("[data-over]")).ToHaveCountAsync(0);
        await DragAsync("#own", "drop", "application/pdf");
        await Expect(Page.Locator("[data-near]")).ToHaveCountAsync(0);
        await DragAsync("#photo .box", "drop", "application/pdf");
        await Expect(Words).ToHaveTextAsync("That’s a PDF. A photo is needed.");
        await Expect(Box("page-photo")).ToHaveTextAsync("nothing");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task APictureIsPastedIntoTheBoxThatHasTheFocusAndWordsStayWhereTheyWerePasted(Engine engine)
    {
        await OpenAsync("LiveFiles", engine);
        await Photo.Locator(".file-in").FocusAsync();
        Assert.True(await PasteAsync("result.pdf", "application/pdf", withWords: false));
        await Expect(Words).ToHaveTextAsync("That’s a PDF. A photo is needed.");

        await Box("own").FocusAsync();
        Assert.False(await PasteAsync("table.png", "image/png", withWords: true));
        Assert.False(await PasteAsync("table.png", "image/png", withWords: false));
        await Expect(Words).ToHaveTextAsync("That’s a PDF. A photo is needed.");
    }

    [Theory]
    [Trait("Verifies", "LIB-014")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WithoutTheLineItTakesNothingAndWaitsUntilItIsBack(Engine engine)
    {
        await OpenAsync("LiveFiles", engine);
        await LoseTheLineAsync();
        await Expect(Photo.Locator(".file-in")).ToHaveAttributeAsync("aria-disabled", "true");
        await DragAsync("#photo .box", "drop", "application/pdf");
        await BringTheLineBackAsync();

        await Expect(Photo.Locator(".file-in")).Not.ToHaveAttributeAsync("aria-disabled", "true");
        await TicksAsync(1);
        await Expect(Photo).ToHaveAttributeAsync("data-drop", "empty");
        await Photo.Locator(".file-in").SetInputFilesAsync(await PhotoAsync("small.jpg", 300, 200));
        await Expect(Box("page-photo")).ToHaveTextAsync("small.jpg, True");
    }

    private async Task<FilePayload> PhotoAsync(string name, int width, int height)
    {
        var type = name.EndsWith("png", StringComparison.Ordinal) ? "image/png" : "image/jpeg";
        var bytes = await Page.EvaluateAsync<string>("""
            async ({ width, height, type }) => {
              const paper = Object.assign(document.createElement('canvas'), { width, height }), pen = paper.getContext('2d'); for (let i = 0; i < 40; i++) { const x = i * 371 % width, y = i * 253 % height, light = pen.createRadialGradient(x, y, 0, x, y, width / 3); light.addColorStop(0, `hsl(${i * 37} 80% 50% / .5)`); light.addColorStop(1, 'transparent'); pen.fillStyle = light; pen.fillRect(0, 0, width, height); }
              return paper.toDataURL(type).split(',')[1];
            }
            """, new { width, height, type });
        return new FilePayload { Name = name, MimeType = type, Buffer = Convert.FromBase64String(bytes) };
    }

    private Task DragAsync(string over, string what, string type) => Page.EvaluateAsync("""
        ({ over, what, type }) => { const files = new DataTransfer(); files.items.add(new File(['x'], type === 'image/jpeg' ? 'a.jpg' : 'a.pdf', { type })); document.querySelector(over).dispatchEvent(new DragEvent(what, { bubbles: true, cancelable: true, dataTransfer: files })); }
        """, new { over, what, type });

    private Task<bool> PasteAsync(string name, string type, bool withWords) => Page.EvaluateAsync<bool>("""
        ({ name, type, withWords }) => {
          const paste = Object.assign(new Event('paste', { bubbles: true, cancelable: true }), { clipboardData: { files: [new File(['x'], name, { type })], types: withWords ? ['text/plain', 'Files'] : ['Files'] } }); document.activeElement.dispatchEvent(paste); return paste.defaultPrevented;
        }
        """, new { name, type, withWords });

    private async Task TicksAsync(int many)
    {
        var from = int.Parse(await Box("ticks").InnerTextAsync());
        await Page.WaitForFunctionAsync("until => +document.getElementById('ticks').textContent >= until", from + many, new PageWaitForFunctionOptions { PollingInterval = 50 });
    }
}
