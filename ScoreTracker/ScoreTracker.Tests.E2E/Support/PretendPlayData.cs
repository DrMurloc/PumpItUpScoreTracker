using System.Globalization;
using WireMock;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;
using WireMock.Types;
using WireMock.Util;

namespace ScoreTracker.Tests.E2E.Support;

public sealed class PretendPlayData
{
    private readonly TaskCompletionSource _mayGoOn = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private string? _waitsAt;

    public static PretendPlayData On(WireMockServer site, IReadOnlyList<PretendBest> onTheSite)
    {
        var data = new PretendPlayData();
        var levels = onTheSite.Select(best => LevelOf(best)).Distinct().Order().ToArray();
        var offered = string.Concat(levels.Select(level => $"""<option value="{level}">{level}</option>"""));
        Answer(site, "/my_page/play_data.php", async asked =>
        {
            var level = asked.GetParameter("lv")?[0] ?? "";
            if (level == data._waitsAt) await data._mayGoOn.Task;
            var passes = onTheSite.Count(best => level.Length == 0 || LevelOf(best) == level);
            return $"""<select onchange="location.href='?lv='+this.value"><option value="">All</option>{offered}</select><div class="clear_w"><div class="t1">{passes}/4,000</div></div>""";
        });
        Answer(site, "/my_page/pumbility.php", _ => Task.FromResult("""<div class="pumbility_total_wrap">15,010.00</div>"""));
        site.Given(Request.Create().WithPath("/my_page/my_best_score.php").WithParam("lv").UsingGet()).AtPriority(-2)
            .RespondWith(Response.Create().WithCallback(asked => Html(PretendBestScores.Written(
                onTheSite.Where(best => LevelOf(best) == asked.GetParameter("lv")![0]).ToArray(), int.Parse(asked.GetParameter("page")![0], CultureInfo.InvariantCulture)))));
        return data;
    }

    public PretendPlayData WaitingAt(int level)
    {
        _waitsAt = $"{level}";
        return this;
    }

    public void GoOn() => _mayGoOn.TrySetResult();

    private static string LevelOf(PretendBest best) => $"{best.Level}";

    private static void Answer(WireMockServer site, string path, Func<IRequestMessage, Task<string>> body) =>
        site.Given(Request.Create().WithPath(path).UsingGet()).AtPriority(-1).RespondWith(Response.Create().WithCallback(async asked => Html($"<!DOCTYPE html><html><body>{await body(asked)}</body></html>")));

    private static ResponseMessage Html(string page) => new()
    {
        StatusCode = 200, Headers = new Dictionary<string, WireMockList<string>> { ["Content-Type"] = new("text/html; charset=utf-8") },
        BodyData = new BodyData { DetectedBodyType = BodyType.String, BodyAsString = page, Encoding = System.Text.Encoding.UTF8 }
    };
}
