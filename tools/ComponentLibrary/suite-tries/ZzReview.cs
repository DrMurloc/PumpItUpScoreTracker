using System.Reflection;
using System.Text;
using System.Text.Json;
using Microsoft.Playwright;
using ScoreTracker.Tests.E2E.Storybook;

namespace ScoreTracker.Tests.E2E;

public sealed class ZzReview
{
    private sealed record Try(string Name, string Page, int Width, string Engine, string Script, int? Patience);

    [Fact]
    public async Task Tries()
    {
        var from = Environment.GetEnvironmentVariable("REVIEW_TRIES");
        if (from == null) return;
        var shared = Environment.GetEnvironmentVariable("REVIEW_SHARED") == "1";
        var tries = JsonSerializer.Deserialize<Try[]>(await File.ReadAllTextAsync(from), new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
        var said = new string[tries.Length];
        using var room = new SemaphoreSlim(shared ? 1 : 4);
        var one = new EveryPage();
        await one.InitializeAsync();
        await Task.WhenAll(tries.Select(async (each, i) =>
        {
            await room.WaitAsync();
            var text = new StringBuilder($"## {each.Name} [{each.Page} {each.Width} {each.Engine}]\n");
            try
            {
                var pages = shared ? one : new EveryPage();
                if (!shared) await pages.InitializeAsync();
                var wrong = await pages.LookAtAsync(new Opening(each.Page, each.Width, Enum.Parse<Engine>(each.Engine)),
                    async page => { if (each.Script.Length > 0) await page.EvaluateAsync(each.Script); }, each.Patience ?? 30_000);
                if (wrong.Count == 0) text.Append("   (nothing said)\n");
                foreach (var one in wrong) text.Append($"   - {one}\n");
            }
            catch (Exception problem)
            {
                text.Append($"   !! {problem.GetType().Name}: {problem.Message.Split('\n')[0]}\n");
            }
            finally
            {
                room.Release();
            }

            said[i] = text.ToString();
        }));
        await File.WriteAllTextAsync(from + ".out.txt", string.Concat(said));
    }

    [Fact]
    public async Task DumpMud()
    {
        var to = Environment.GetEnvironmentVariable("REVIEW_MUD");
        if (to == null) return;
        var type = typeof(EveryPage).Assembly.GetType("ScoreTracker.Tests.E2E.Storybook.MudBlazorBeside")!;
        await File.WriteAllTextAsync(to, await (Task<string>)type.GetMethod("StylesAsync", BindingFlags.Public | BindingFlags.Static)!.Invoke(null, null)!);
    }
}
