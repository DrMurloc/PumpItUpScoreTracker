using System.Globalization;
using System.Text;
using WireMock;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;
using WireMock.Types;
using WireMock.Util;

namespace ScoreTracker.Tests.E2E.Support;

public sealed record PretendBest(string Song, string Type, int Level, int Score, DateTimeOffset PlayedAt);

public sealed class PretendBestScores
{
    private const int OnAPage = 20;

    private static readonly TimeSpan OfTheSite = TimeSpan.FromHours(9);

    private readonly TaskCompletionSource _mayGoOn = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int _waitsAt = int.MaxValue;

    public static PretendBestScores On(WireMockServer site, IReadOnlyList<PretendBest> newestFirst)
    {
        var pages = new PretendBestScores();
        site.Given(Request.Create().WithPath("/my_page/my_best_score.php").UsingGet()).AtPriority(-1)
            .RespondWith(Response.Create().WithCallback(async asked =>
            {
                var page = int.Parse(asked.GetParameter("page")![0], CultureInfo.InvariantCulture);
                if (page >= pages._waitsAt) await pages._mayGoOn.Task;
                return new ResponseMessage
                {
                    StatusCode = 200, Headers = new Dictionary<string, WireMockList<string>> { ["Content-Type"] = new("text/html; charset=utf-8") },
                    BodyData = new BodyData { DetectedBodyType = BodyType.String, BodyAsString = Written(newestFirst, page), Encoding = Encoding.UTF8 }
                };
            }));
        return pages;
    }

    public PretendBestScores WaitingAt(int page)
    {
        _waitsAt = page;
        return this;
    }

    public void GoOn() => _mayGoOn.TrySetResult();

    internal static string Written(IReadOnlyList<PretendBest> all, int page)
    {
        var last = Math.Max(1, (all.Count + OnAPage - 1) / OnAPage);
        return $"""
            <!DOCTYPE html><html><body><ul class="recently_playeList flex wrap">{string.Concat(all.Skip((page - 1) * OnAPage).Take(OnAPage).Select(Card))}</ul>
            <div class="board_paging"><button type="button" onclick="location.href='?&&amp;page={last}'" class="icon"><i class="xi last"></i></button></div></body></html>
            """;
    }

    private static string Card(PretendBest best)
    {
        var type = best.Type == "Single" ? "s" : "d";
        var digits = string.Concat($"{best.Level:00}".Select(digit => $"""<div class="imG"><img src="https://piugame.com/l_img/p2/stepball/full/{type}_num_{digit}.png" alt=""></div>"""));
        return $"""
            <li><div class="wrap_in"><div class="in bgfix"><div class="song_name flex"><p>{best.Song}</p></div><ul class="list">
            <li><div class="li_in"><div class="stepBall_img_wrap"><div class="tw"><img src="https://piugame.com/l_img/p2/stepball/full/{type}_text.png" alt=""></div><div class="numw">{digits}</div></div></div></li>
            <li><div class="li_in ac"><img src="https://piugame.com/l_img/p2/grade/sss.png" alt=""><i class="tx">{best.Score.ToString("N0", CultureInfo.InvariantCulture)}</i></div></li>
            <li><div class="li_in st1"><img src="https://piugame.com/l_img/p2/plate/ug.png" alt=""></div></li></ul></div>
            <div class="in2"><p class="recently_date_tt">{best.PlayedAt.ToOffset(OfTheSite).ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)} (GMT+9)</p></div></div></li>
            """;
    }
}
