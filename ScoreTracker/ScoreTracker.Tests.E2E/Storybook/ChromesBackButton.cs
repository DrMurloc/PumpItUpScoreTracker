using Microsoft.Playwright;

namespace ScoreTracker.Tests.E2E.Storybook;

internal sealed class ChromesBackButton : IDisposable
{
    private const string IsPressed = "chromes-back-button";

    private static readonly IReadOnlyDictionary<string, string> Extension = new Dictionary<string, string>
    {
        ["manifest.json"] = """{ "manifest_version": 3, "name": "Back", "version": "1", "background": { "service_worker": "back.js" }, "content_scripts": [{ "matches": ["http://127.0.0.1/*"], "js": ["hear.js"], "run_at": "document_start" }] }""",
        ["back.js"] = "chrome.runtime.onMessage.addListener((_, { tab }) => { chrome.tabs.goBack(tab.id); });",
        ["hear.js"] = $"addEventListener('{IsPressed}', () => chrome.runtime.sendMessage('back'));"
    };

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("back-button");

    public ChromesBackButton()
    {
        var extension = _folder.CreateSubdirectory("extension").FullName;
        foreach (var (name, text) in Extension) File.WriteAllText(Path.Combine(extension, name), text);
        Arguments = [$"--disable-extensions-except={extension}", $"--load-extension={extension}"];
        Profile = _folder.CreateSubdirectory("profile").FullName;
    }

    public string Profile { get; }

    public IReadOnlyList<string> Arguments { get; }

    public static async Task PressWithoutTouchingThePageAsync(IPage page, string until)
    {
        var chrome = await page.Context.NewCDPSessionAsync(page);
        await chrome.SendAsync("Runtime.evaluate", new Dictionary<string, object>
        {
            ["expression"] = $"new Promise(done => {{ dispatchEvent(new Event('{IsPressed}')); const look = () => {until} ? done() : setTimeout(look, 20); look(); }})", ["awaitPromise"] = true, ["userGesture"] = false
        });
        await chrome.DetachAsync();
    }

    public void Dispose()
    {
        try
        {
            _folder.Delete(true);
        }
        catch (IOException)
        {
        }
    }
}
