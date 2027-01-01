using System.Globalization;
using System.Net;
using System.Security.Authentication;
using System.Text.RegularExpressions;
using System.Web;
using HtmlAgilityPack;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.VisualBasic.FileIO;
using ScoreTracker.OfficialMirror.Infrastructure.Apis.Contracts;
using ScoreTracker.OfficialMirror.Infrastructure.Apis.Dtos;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.OfficialMirror.Wiring;

namespace ScoreTracker.OfficialMirror.Infrastructure.Apis;

internal sealed class PiuGameApi : IPiuGameApi
{
    private static readonly Regex LevelRegex =
        new(@"^https\:\/\/(?:phoenix\.)?piugame\.com\/l_img\/(?:p2\/)?stepball\/full\/[a-zA-Z]_num_([0-9])\.png$", RegexOptions.Compiled);

    private static readonly Regex TypeRegex =
        new(@"^https\:\/\/(?:phoenix\.)?piugame\.com\/l_img\/(?:p2\/)?stepball\/full\/([a-zA-Z])_text\.png$", RegexOptions.Compiled);

    private static readonly Regex ShortTypeRegex =
        new(@"\/stepball\/full\/([a-zA-Z]+)_bg\.png", RegexOptions.Compiled);

    private static readonly Regex ShortLevelRegex =
        new(@"\/stepball\/full\/[a-zA-Z]+_num_([0-9])\.png", RegexOptions.Compiled);

    private static readonly Regex PlateRegex =
        new(@"\/plate\/([a-zA-Z]+)\.png", RegexOptions.Compiled);

    private static readonly Regex
        IdRegex = new(@"over_ranking_view\.php\?no=([a-zA-Z0-9]+)", RegexOptions.Compiled);

    private const string UpdateNotices = "/phoenix2_notice?sca=update";

    private static readonly Regex JacketRegex =
        new(@"https\:\/\/(?:phoenix\.)?piugame\.com\/data\/song_img2?\/[A-Za-z0-9]+\.[A-Za-z]+", RegexOptions.Compiled);

    private static readonly Regex NoticeIdRegex =
        new(@"[?&]wr_id=(\d+)", RegexOptions.Compiled);

    private static readonly Regex ScriptRegex =
        new("<script.*?</script>", RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.Singleline);

    private static readonly Regex LineEndRegex =
        new(@"<(?:br|/p|/div|/li|/tr|/td|/th|/h\d)[^>]*>", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly Regex TagRegex =
        new("<[^>]+>", RegexOptions.Compiled);

    private readonly HttpClient _client;
    private readonly ILogger _logger;
    private readonly ICurrentUserAccessor _currentUser;
    private readonly PiuGameConfiguration _urls;

    public PiuGameApi(HttpClient client, ILogger<PiuGameApi> logger, ICurrentUserAccessor currentUser,
        IOptions<PiuGameConfiguration> configuration)
    {
        _client = client;
        _logger = logger;
        _currentUser = currentUser;
        _urls = configuration.Value;
    }

    public async Task<PiuGameGetSongsResult> Get20AboveSongs(MixEnum mix, int page,
        CancellationToken cancellationToken, HttpClient? client = null, string filter = "")
    {
        var response = await GetWithRetries(
            $"{_urls.BaseUrlFor(mix)}/leaderboard/over_ranking.php?lv={filter}&search=&&page={page}",
            cancellationToken, client);
        var document = new HtmlDocument();
        document.LoadHtml(response);
        var result = new List<PiuGameGetSongsResult.SongDto>();
        foreach (var songLi in document.DocumentNode.SelectNodes(
                                   @"//ul[contains(@class, 'rating_ranking_list')]//div[contains(@class, 'li_in')]")
                               ?? throw new InvalidOperationException("PIUGAME's list of boards came without a chart: the sign-in may not have held."))
        {
            if (songLi == null) continue;

            var linkUrl = songLi.SelectNodes(@".//a[contains(@class,'wrap')]").FirstOrDefault()
                ?.GetAttributeValue("href", "Unknown");

            var songName = songLi.SelectNodes(@".//div[contains(@class,'songName_w')]//p[contains(@class,'tt')]")
                .FirstOrDefault()?.InnerText.Trim() ?? "Unknown";
            var idMatch = IdRegex.Match(linkUrl);
            var id = idMatch.Success ? idMatch.Groups[1].Value : "Unknown";
            var chartTypeUrl = songLi
                .SelectNodes(@".//div[contains(@class,'stepBall_img_wrap')]//div[contains(@class,'tw')]//img")
                .FirstOrDefault()?.GetAttributeValue("src", "Unknown");

            var chartType = GetChartTypeFromUrl(chartTypeUrl);
            var difficultyLevelUrls = songLi
                .SelectNodes(@".//div[contains(@class,'stepBall_img_wrap')]//div[contains(@class,'numw')]//img")
                .Select(i => i.GetAttributeValue("src", "Unknown")).ToArray();
            var level = 0;
            foreach (var url in difficultyLevelUrls)
            {
                level *= 10;
                var match = LevelRegex.Match(url);
                if (!match.Success || !int.TryParse(match.Groups[1].Value, out var parsedLevel)) continue;

                level += parsedLevel;
            }

            if (level == 0) level = 29;
            songName = HttpUtility.HtmlDecode(songName);
            if (songName.Contains("End of a Dream"))
                songName = "Re:End of a Dream";
            else if (songName.Contains("CROSS RAY"))
                songName = "Cross Ray";
            else if (songName.Contains("Kasou Shinja") &&
                     !songName.Contains("SHORT", StringComparison.OrdinalIgnoreCase))
                songName = "Kasou Shinja";
            else if (songName.Contains("Yoropiku Pikuyoro")) songName = "Yoropiku Pikuyoro !";
            result.Add(new PiuGameGetSongsResult.SongDto
            {
                Difficulty = level,
                Id = id,
                Name = songName,
                Type = chartType.ToString(),
                Jacket = JacketRegex.Match(songLi.InnerHtml).Value
            });
        }

        var nextIcon = document.DocumentNode.SelectNodes("//i[contains(@class,'next')]");
        var lastIcon = document.DocumentNode.SelectNodes("//i[contains(@class,'last')]");
        return new PiuGameGetSongsResult
        {
            Language = LanguageOf(document),
            Results = result.ToArray(),
            IsEnd = (nextIcon == null || !nextIcon.Any()) && (lastIcon == null || !lastIcon.Any())
        };
    }


    public async Task<PiuGameGetSongLeaderboardResult> GetSongLeaderboard(MixEnum mix, string songId, int page,
        CancellationToken cancellationToken, HttpClient? client = null)
    {
        var response =
            await GetWithRetries($"{_urls.BaseUrlFor(mix)}/leaderboard/over_ranking_view.php?no={songId}&page={page}",
                cancellationToken, client);
        var document = new HtmlDocument();
        document.LoadHtml(response);
        var results = new List<PiuGameGetSongLeaderboardResult.EntryResultDto>();
        var failedRows = 0;
        var lis = document.DocumentNode.SelectNodes("//div[contains(@class,'rangking_list_w')]//li");
        if (lis != null)
            foreach (var li in lis)
            {
                var scoreNode = li.SelectSingleNode(".//div[contains(@class,'score')]//i[contains(@class,'tt')]");
                var profileName = string.Join("", li.SelectNodes(".//div[contains(@class,'profile_name')]")
                    .Select(n => n.InnerText));
                var avatarNode =
                    li.SelectSingleNode(".//div[contains(@class,'profile_img')]//div[contains(@class,'bgfix')]");
                try
                {
                    results.Add(new PiuGameGetSongLeaderboardResult.EntryResultDto
                    {
                        Score = int.Parse(scoreNode.InnerText, NumberStyles.AllowThousands, CultureInfo.InvariantCulture),
                        ProfileName = profileName,
                        AvatarUrl = new Uri(ImageRegex.Match(avatarNode.GetAttributeValue("style", "")).Groups[1].Value)
                    });
                }
                catch (Exception)
                {
                    failedRows++;
                }
            }

        if (failedRows > 0)
            _logger.LogWarning("Board {SongId} page {Page}: {Failed} of {Total} rows failed to parse", songId,
                page, failedRows, lis?.Count ?? 0);

        var nextIcon = document.DocumentNode.SelectNodes("//i[contains(@class,'next')]");
        var lastIcon = document.DocumentNode.SelectNodes("//i[contains(@class,'last')]");
        return new PiuGameGetSongLeaderboardResult
        {
            Results = results.ToArray(),
            FailedRows = failedRows,
            IsEnd = (nextIcon == null || !nextIcon.Any()) && (lastIcon == null || !lastIcon.Any())
        };
    }

    public async Task<PiuGameGetPumbilityRankingResult> GetPumbilityRankings(MixEnum mix, ChartType? chartType,
        int page, HttpClient? client, CancellationToken cancellationToken)
    {
        var tab = chartType switch
        {
            null => "",
            ChartType.Single => "s",
            ChartType.Double => "d",
            _ => throw new ArgumentOutOfRangeException(nameof(chartType), chartType,
                "The PUMBILITY ranking only has All/Single/Double tabs")
        };
        var response = await GetWithRetries(
            $"{_urls.BaseUrlFor(mix)}/leaderboard/pumbility_ranking.php?t={tab}&page={page}",
            cancellationToken, client);
        var document = new HtmlDocument();
        document.LoadHtml(response);

        var lis = document.DocumentNode.SelectNodes(
            "//ul[contains(@class,'pumbilitySt') and not(ancestor::div[contains(@class,'my_pumblitiy_wrap')])]/li");
        var entries = new List<PiuGameGetPumbilityRankingResult.Entry>();
        if (lis != null)
            foreach (var li in lis)
                try
                {
                    var profileName = string.Join("", li.SelectNodes(".//div[contains(@class,'profile_name')]")
                        .Select(n => n.InnerText.Trim()));
                    var title = li.SelectSingleNode(".//div[contains(@class,'profile_title')]")?.InnerText.Trim()
                                ?? string.Empty;
                    var scoreText = li.SelectSingleNode(".//div[contains(@class,'score')]//i[contains(@class,'tt')]")
                        .InnerText.Replace(",", "").Trim();
                    var avatarNode =
                        li.SelectSingleNode(".//div[contains(@class,'profile_img')]//div[contains(@class,'bgfix')]");
                    var avatarMatch = ImageRegex.Match(avatarNode?.GetAttributeValue("style", "") ?? "");
                    entries.Add(new PiuGameGetPumbilityRankingResult.Entry
                    {
                        ProfileName = HttpUtility.HtmlDecode(profileName),
                        Title = HttpUtility.HtmlDecode(title),
                        Pumbility = double.Parse(scoreText, NumberStyles.AllowDecimalPoint,
                            CultureInfo.InvariantCulture),
                        AvatarUrl = avatarMatch.Success ? new Uri(avatarMatch.Groups[1].Value) : null
                    });
                }
                catch (Exception e)
                {
                    _logger.LogError(e, "Error parsing a PUMBILITY ranking row on page {Page}", page);
                }

        var nextIcon = document.DocumentNode.SelectNodes("//i[contains(@class,'next')]");
        var lastIcon = document.DocumentNode.SelectNodes("//i[contains(@class,'last')]");
        return new PiuGameGetPumbilityRankingResult
        {
            Entries = entries.ToArray(),
            IsEnd = (nextIcon == null || !nextIcon.Any()) && (lastIcon == null || !lastIcon.Any())
        };
    }

    public async Task<PiuGameGetLeaderboardListResult> GetLeaderboards(MixEnum mix, CancellationToken cancellationToken)
    {
        var response =
            await GetWithRetries($"{_urls.BaseUrlFor(mix)}/leaderboard/rating_ranking.php", cancellationToken);

        var document = new HtmlDocument();
        document.LoadHtml(response);

        var results = new List<PiuGameGetLeaderboardListResult.Entry>();
        var options = document.DocumentNode.SelectNodes(".//div[contains(@class,'search')]//option");
        if (options != null)
            results.AddRange(options.Select(option => new PiuGameGetLeaderboardListResult.Entry
                { Id = option.GetAttributeValue("value", ""), Name = option.InnerText }));
        else throw new MalformedLineException("Missing options to search for leaderboards");


        return new PiuGameGetLeaderboardListResult
        {
            Entries = results.ToArray()
        };
    }

    public async Task<PiuGameGetLeaderboardResult> GetLeaderboard(MixEnum mix, string leaderboardId,
        CancellationToken cancellationToken)
    {
        var response =
            await GetWithRetries($"{_urls.BaseUrlFor(mix)}/leaderboard/rating_ranking.php?lv=" + leaderboardId,
                cancellationToken);

        var document = new HtmlDocument();
        document.LoadHtml(response);
        var lis = document.DocumentNode.SelectNodes(".//div[contains(@class,'rating_ranking_wrap')]//li");
        if (lis == null)
            throw new MalformedLineException($"Couldn't get lis from {leaderboardId} leaderboard");

        var results = new List<PiuGameGetLeaderboardResult.Entry>();
        foreach (var li in lis)
        {
            var userName = string.Join("",
                li.SelectNodes(".//div[contains(@class,'profile_name')]").Select(n => n.InnerText));
            var rating = int.Parse(li.SelectSingleNode(".//div[contains(@class,'score')]/i").InnerText,
                NumberStyles.AllowThousands, CultureInfo.InvariantCulture);
            results.Add(new PiuGameGetLeaderboardResult.Entry
            {
                ProfileName = userName,
                Rating = rating
            });
        }

        return new PiuGameGetLeaderboardResult
        {
            Entries = results.ToArray()
        };
    }

    public async Task<PiuGameGetChartPopularityLeaderboardResult> GetChartPopularityLeaderboard(MixEnum mix, int page,
        DateTimeOffset asOf, CancellationToken cancellationToken, HttpClient? client = null)
    {
        var target = asOf - TimeSpan.FromDays(1);
        var response = await PostWithRetries($"{_urls.BaseUrlFor(mix)}/ajax/top_steps.php",
            new Dictionary<string, string>
            {
                { "page", page.ToString() },
                { "date", $"{target.Year}{target.Month:00}" },
                { "mode", "full" }
            }, cancellationToken, client);
        var results = new List<PiuGameGetChartPopularityLeaderboardResult.Entry>();
        var document = new HtmlDocument();
        document.LoadHtml(response);
        var lis = document.DocumentNode.SelectNodes("./li");
        if (lis == null)
            return new PiuGameGetChartPopularityLeaderboardResult
            {
                Entries = results.ToArray(),
                RawRowCount = 0
            };

        foreach (var li in lis)
        {
            var placeIcon = li.SelectSingleNode(".//div[contains(@class,'num')]/i[contains(@class,'tt')]");
            int place;
            if (placeIcon == null)
            {
                var medal = li.SelectSingleNode(".//span[contains(@class,'medal_wrap')]//img");
                if (medal == null) continue;

                switch (medal.GetAttributeValue("src", "/").ToLower().Split("/")[^1])
                {
                    case "goldmedal.png":
                        place = 1;
                        break;
                    case "silvermedal.png":
                        place = 2;
                        break;
                    case "bronzemedal.png":
                        place = 3;
                        break;
                    default:
                        continue;
                }
            }
            else
            {
                place = int.Parse(placeIcon.InnerText);
            }

            var songImage = li.SelectSingleNode(".//div[contains(@class,'bgfix')]");

            var scoreP = li.SelectSingleNode(".//div[contains(@class,'profile_name')]/p[contains(@class,'t1')]");
            if (scoreP == null) continue;

            var difficultyLevelUrls = li
                .SelectNodes(@".//div[contains(@class,'stepBall_img_wrap')]//div[contains(@class,'numw')]//img")
                .Select(i => i.GetAttributeValue("src", "Unknown")).ToArray();
            var level = 0;
            foreach (var url in difficultyLevelUrls)
            {
                level *= 10;
                var match = LevelRegex.Match(url);

                if (!match.Success || !int.TryParse(match.Groups[1].Value, out var parsedLevel)) continue;

                level += parsedLevel;
            }

            var songName = HttpUtility.HtmlDecode(scoreP.InnerText);
            if (level == 0)
            {
                if (songName == "1948")
                    level = 29;
                else
                    continue;
            }

            var chartTypeUrl = li
                .SelectNodes(@".//div[contains(@class,'stepBall_img_wrap')]//div[contains(@class,'tw')]//img")
                .FirstOrDefault()?.GetAttributeValue("src", "Unknown");
            if (chartTypeUrl == null) continue;
            var chartType = GetChartTypeFromUrl(chartTypeUrl);
            if (chartType == null) continue;
            var image = ImageRegex.Match(songImage.GetAttributeValue("style", "")).Groups[1].Value;
            results.Add(new PiuGameGetChartPopularityLeaderboardResult.Entry
            {
                ChartLevel = level,
                ChartType = chartType!.Value,
                Place = place,
                SongName = HttpUtility.HtmlDecode(scoreP.InnerText),
                SongImage = image
            });
        }

        return new PiuGameGetChartPopularityLeaderboardResult
        {
            Entries = results.ToArray(),
            RawRowCount = lis.Count
        };
    }

    public async Task<IEnumerable<PiuGameGetRecentScoresResult>> GetRecentScores(MixEnum mix, HttpClient client,
        CancellationToken cancellationToken)
    {
        var response = await GetWithRetries($"{_urls.BaseUrlFor(mix)}/my_page/recently_played.php",
            cancellationToken, client);

        var document = new HtmlDocument();
        document.LoadHtml(response);
        var cards = document.DocumentNode.SelectNodes(
            ".//ul[contains(@class,'recently_playeList')]/li");
        if (cards == null) return Array.Empty<PiuGameGetRecentScoresResult>();
        var results = new List<PiuGameGetRecentScoresResult>();
        foreach (var card in cards)
            try
            {
                var isBroken = !(card.SelectNodes(".//div[contains(@class,'li_in')]/img")
                    ?.Any(n => n.GetAttributeValue("src", "").Contains("/plate/")) ?? false);
                var scoreCell = card.SelectSingleNode(".//div[contains(@class,'li_in') and contains(@class,'ac')]");
                var scoreText = scoreCell?.SelectSingleNode("./i[contains(@class,'tx')]")?.InnerText.Trim() ?? "";
                var isStageBroken = isBroken && (scoreText == "STAGE BREAK" || GradeSlotIsEmpty(scoreCell));
                PhoenixScore? score = isStageBroken
                    ? null
                    : int.Parse(scoreText.Replace(",", ""), NumberStyles.AllowThousands, CultureInfo.InvariantCulture);
                var songName =
                    HttpUtility.HtmlDecode(card.SelectSingleNode(".//div[contains(@class,'song_name')]/p").InnerText);
                var chartTypeUrl = card
                    .SelectNodes(@".//div[contains(@class,'stepBall_img_wrap')]//div[contains(@class,'tw')]//img")
                    .FirstOrDefault()?.GetAttributeValue("src", "Unknown");

                var chartType = GetChartTypeFromUrl(chartTypeUrl);
                if (chartType == null) continue;
                var difficultyLevelUrls = card
                    .SelectNodes(@".//div[contains(@class,'stepBall_img_wrap')]//div[contains(@class,'numw')]//img")
                    .Select(i => i.GetAttributeValue("src", "Unknown")).ToArray();
                var level = 0;
                foreach (var url in difficultyLevelUrls)
                {
                    level *= 10;
                    var match = LevelRegex.Match(url);

                    if (!match.Success || !int.TryParse(match.Groups[1].Value, out var parsedLevel)) continue;

                    level += parsedLevel;
                }

                if (level == 0) level = 29;
                var perfects = int.Parse(card.SelectSingleNode(".//td[contains(@data-th,'PERFECT')]/div").InnerText,
                    NumberStyles.AllowThousands, CultureInfo.InvariantCulture);
                var greats = int.Parse(card.SelectSingleNode(".//td[contains(@data-th,'GREAT')]/div").InnerText,
                    NumberStyles.AllowThousands, CultureInfo.InvariantCulture);
                var goods = int.Parse(card.SelectSingleNode(".//td[contains(@data-th,'GOOD')]/div").InnerText,
                    NumberStyles.AllowThousands, CultureInfo.InvariantCulture);
                var bads = int.Parse(card.SelectSingleNode(".//td[contains(@data-th,'BAD')]/div").InnerText,
                    NumberStyles.AllowThousands, CultureInfo.InvariantCulture);
                var misses = int.Parse(card.SelectSingleNode(".//td[contains(@data-th,'MISS')]/div").InnerText,
                    NumberStyles.AllowThousands, CultureInfo.InvariantCulture);
                var plate = isBroken
                    ? (PhoenixPlate?)null
                    : new ScoreScreen(perfects, greats, goods, bads, misses, 0).PlateText;
                results.Add(new PiuGameGetRecentScoresResult
                {
                    ChartType = chartType!.Value,
                    Level = level,
                    NoteCount = perfects + greats + goods + bads + misses,
                    Plate = plate,
                    Grade = GradeFrom(card.InnerHtml),
                    SongName = songName,
                    IsBroken = isBroken,
                    IsStageBroken = isStageBroken,
                    Score = score,
                    Perfects = perfects,
                    Greats = greats,
                    Goods = goods,
                    Bads = bads,
                    Misses = misses,
                    RecordedAt = ParseRecordedAt(card)
                });
            }
            catch (Exception e)
            {
                _logger.LogError(e,
                    _currentUser.IsLoggedIn
                        ? $"Error parsing recent score for {_currentUser.User.Id} {_currentUser.User.Name} - {_currentUser.User.GameTag}"
                        : "Error parsing recent scores");
            }

        return results;
    }

    private Task<string> PostWithRetries(string url, IDictionary<string, string> form,
        CancellationToken cancellationToken = default, HttpClient? client = null)
    {
        return WithRetries(async () =>
        {
            var response = await (client ?? _client).PostAsync(url, new FormUrlEncodedContent(form),
                cancellationToken);
            ThrowIfSsoBounced(response);
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadAsStringAsync(cancellationToken);
        }, url, cancellationToken);
    }

    private Task<HttpResponseMessage> PostForMessageWithRetries(string url, IDictionary<string, string> form,
        CancellationToken cancellationToken = default, HttpClient? client = null)
    {
        return WithRetries(async () =>
        {
            var response =
                await (client ?? _client).PostAsync(url, new FormUrlEncodedContent(form), cancellationToken);

            ThrowIfSsoBounced(response);
            return response;
        }, url, cancellationToken);
    }

    private Task<string> GetWithRetries(string url, CancellationToken cancellationToken = default,
        HttpClient? client = null)
    {
        return WithRetries(async () =>
        {
            var request = new HttpRequestMessage(HttpMethod.Get, url);
            var response = await (client ?? _client).SendAsync(request, cancellationToken);
            ThrowIfSsoBounced(response);
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadAsStringAsync(cancellationToken);
        }, url, cancellationToken);
    }

    private async Task<T> WithRetries<T>(Func<Task<T>> attempt, string url, CancellationToken cancellationToken)
    {
        for (var retry = 0;; retry++)
            try
            {
                return await attempt();
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception e) when (retry < MaxRetries)
            {
                var delay = _urls.RetryBaseDelayMilliseconds * (1 << retry);
                if (e is SsoBounceException)
                    _logger.LogDebug("{Url} bounced through SSO; retrying with session cookies", url);
                else
                    _logger.LogWarning(e, "{Url} failed (attempt {Attempt} of {Total}); retrying in {Delay}ms", url,
                        retry + 1, MaxRetries + 1, delay);
                if (delay > 0) await Task.Delay(delay, cancellationToken);
            }
            catch (OperationCanceledException e)
            {
                throw new HttpRequestException($"{url} didn't answer in time", e);
            }
    }

    private const int MaxRetries = 3;
    private static readonly TimeSpan LongestWaitForAConnection = TimeSpan.FromSeconds(20);

    private static HttpClient SessionClient(string baseUrl, CookieContainer cookies)
    {
        var client = new HttpClient(new SocketsHttpHandler
        {
            CookieContainer = cookies,
            ConnectTimeout = LongestWaitForAConnection
        });
        client.DefaultRequestHeaders.Add("origin", baseUrl);
        return client;
    }

    private static void ThrowIfSsoBounced(HttpResponseMessage response)
    {
        if (response.RequestMessage?.RequestUri?.AbsolutePath.Contains("ssoc", StringComparison.OrdinalIgnoreCase) ==
            true)
            throw new SsoBounceException(
                $"Bounced to the am-pass SSO handshake ({response.RequestMessage.RequestUri.GetLeftPart(UriPartial.Path)}); retrying now that session cookies are set.");
    }

    private sealed class SsoBounceException : HttpRequestException
    {
        public SsoBounceException(string message) : base(message)
        {
        }
    }

    private ChartType? GetChartTypeFromUrl(string chartTypeUrl)
    {
        var typeMatch = TypeRegex.Match(chartTypeUrl);
        return typeMatch.Success
            ? typeMatch.Groups[1].Value.ToLower() switch
            {
                "c" => ChartType.CoOp,
                "s" => ChartType.Single,
                "d" => ChartType.Double,
                "sp" => ChartType.SinglePerformance,
                "dp" => ChartType.DoublePerformance,
                _ => null
            }
            : ChartType.SinglePerformance;
    }

    public async Task<(HttpClient client, string sid)> GetSessionId(MixEnum mix, string username, string password,
        CancellationToken cancellationToken)
    {
        var baseUrl = _urls.BaseUrlFor(mix);
        var cookieContainer = new CookieContainer();
        var client = SessionClient(baseUrl, cookieContainer);

        await WithRetries(() => client.GetAsync(baseUrl, cancellationToken), baseUrl, cancellationToken);

        var result = await PostForMessageWithRetries($"{baseUrl}/bbs/login_check.php",
            new Dictionary<string, string>
            {
                { "url", "/" },
                { "mb_id", username },
                { "mb_password", password }
            }, cancellationToken, client);

        var sid = cookieContainer
            .GetCookies(new Uri(baseUrl))
            .FirstOrDefault(v => v.Name.StartsWith("sid", StringComparison.OrdinalIgnoreCase))?.Value;
        if (sid == null)
            throw new InvalidCredentialException("Could not log in user to PIUgame",
                result.StatusCode >= HttpStatusCode.InternalServerError
                    ? new HttpRequestException($"The login page answered {(int)result.StatusCode}", null,
                        result.StatusCode)
                    : null);
        await WithRetries(() => client.GetAsync(_urls.AmPassUrl, cancellationToken), _urls.AmPassUrl,
            cancellationToken);
        return (client, sid);
    }

    public HttpClient ClientForSid(MixEnum mix, string sid)
    {
        var baseUrl = _urls.BaseUrlFor(mix);
        var cookieContainer = new CookieContainer();
        cookieContainer.Add(new Uri(baseUrl), new Cookie("sid", sid));
        return SessionClient(baseUrl, cookieContainer);
    }

    public async Task<PiuGameGetBestScoresResult> GetBestScores(MixEnum mix, HttpClient client, int page,
        CancellationToken cancellationToken, string? bucket = null)
    {
        var filter = string.IsNullOrEmpty(bucket) ? "" : $"lv={HttpUtility.UrlEncode(bucket)}";
        var response = await GetWithRetries(
            $"{_urls.BaseUrlFor(mix)}/my_page/my_best_score.php?{filter}&&page={page}",
            cancellationToken, client);

        var document = new HtmlDocument();
        document.LoadHtml(response);

        var result = document.DocumentNode.SelectSingleNode(".//ul[contains(@class,'my_best_scoreList')]") != null
            ? ParseClassicBestScores(document, page)
            : ParseRedesignedBestScores(document, page);
        result.TotalCharts = ParseTotalCharts(document);
        return result;
    }

    private static int? ParseTotalCharts(HtmlDocument document)
    {
        var wrap = document.DocumentNode.SelectSingleNode("//*[contains(@class,'total_wrap')]");
        if (wrap == null) return null;
        var match = CountRegex.Match(HttpUtility.HtmlDecode(wrap.InnerText));
        return match.Success ? int.Parse(match.Value.Replace(",", ""), CultureInfo.InvariantCulture) : null;
    }

    private static int ParseBestScoresMaxPage(HtmlDocument document, int page)
    {
        var lastI = document.DocumentNode.SelectNodes(".//i[contains(@class,'last')]")?.First();
        var maxPageStrings = lastI?.ParentNode
            .GetAttributeValue("onclick", "")
            .Split("=") ?? Array.Empty<string>();
        return maxPageStrings.Length > 0 ? int.Parse(maxPageStrings[^1].TrimEnd('\'') ?? "") : page;
    }

    private static bool GradeSlotIsEmpty(HtmlNode? scoreCell)
    {
        var grade = scoreCell?.SelectSingleNode("./img");
        return grade != null && string.IsNullOrWhiteSpace(grade.GetAttributeValue("src", ""));
    }

    private static readonly Regex RecordedAtRegex =
        new(@"(\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2})\s*\(GMT([+-]\d{1,2})\)", RegexOptions.Compiled);

    private static DateTimeOffset? ParseRecordedAt(HtmlNode card)
    {
        var text = card.SelectSingleNode(".//p[contains(@class,'recently_date_tt')]")?.InnerText;
        if (text == null) return null;

        var match = RecordedAtRegex.Match(text);
        if (!match.Success) return null;

        var local = DateTime.ParseExact(match.Groups[1].Value, "yyyy-MM-dd HH:mm:ss",
            CultureInfo.InvariantCulture, DateTimeStyles.None);
        return new DateTimeOffset(local,
            TimeSpan.FromHours(int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture)));
    }

    private PiuGameGetBestScoresResult ParseRedesignedBestScores(HtmlDocument document, int page)
    {
        var result = new PiuGameGetBestScoresResult
        {
            MaxPage = ParseBestScoresMaxPage(document, page)
        };
        var cards = document.DocumentNode.SelectNodes(".//ul[contains(@class,'recently_playeList')]/li");
        if (cards == null) return result;

        var scores = new List<PiuGameGetBestScoresResult.ScoreDto>();
        foreach (var card in cards)
            try
            {
                var typeUrl = card
                    .SelectNodes(".//div[contains(@class,'stepBall_img_wrap')]//div[contains(@class,'tw')]//img")
                    .First().GetAttributeValue("src", "");
                if (typeUrl.Contains("u_text", StringComparison.OrdinalIgnoreCase))
                    continue;

                var chartType = GetChartTypeFromUrl(typeUrl);
                if (chartType == null) continue;

                var level = 0;
                foreach (var url in card
                             .SelectNodes(
                                 ".//div[contains(@class,'stepBall_img_wrap')]//div[contains(@class,'numw')]//img")
                             .Select(i => i.GetAttributeValue("src", "Unknown")))
                {
                    level *= 10;
                    var match = LevelRegex.Match(url);
                    if (!match.Success || !int.TryParse(match.Groups[1].Value, out var parsedLevel)) continue;

                    level += parsedLevel;
                }

                if (level == 0) level = 29;

                var scoreCell = card.SelectSingleNode(".//div[contains(@class,'li_in') and contains(@class,'ac')]");
                var score = int.Parse(
                    scoreCell.SelectSingleNode("./i[contains(@class,'tx')]").InnerText.Replace(",", ""),
                    NumberStyles.AllowThousands, CultureInfo.InvariantCulture);

                var plateMatch = card
                    .SelectNodes(".//div[contains(@class,'li_in')]/img")
                    ?.Select(i => PlateRegex.Match(i.GetAttributeValue("src", "")))
                    .FirstOrDefault(m => m.Success);
                var isBroken = plateMatch == null;

                scores.Add(new PiuGameGetBestScoresResult.ScoreDto
                {
                    SongName = HttpUtility.HtmlDecode(
                        card.SelectSingleNode(".//div[contains(@class,'song_name')]/p").InnerText),
                    ChartType = chartType.Value,
                    Level = level,
                    Score = score,
                    Plate = plateMatch == null
                        ? null
                        : PhoenixPlateHelperMethods.ParseShorthand(plateMatch.Groups[1].Value),
                    IsBroken = isBroken,
                    IsStageBroken = isBroken && GradeSlotIsEmpty(scoreCell),
                    RecordedAt = ParseRecordedAt(card)
                });
            }
            catch (Exception e)
            {
                _logger.LogError(e, "Error parsing a redesigned best-score card");
            }

        result.Scores = scores.ToArray();
        return result;
    }

    private PiuGameGetBestScoresResult ParseClassicBestScores(HtmlDocument document, int page)
    {
        var result = new PiuGameGetBestScoresResult
        {
            MaxPage = ParseBestScoresMaxPage(document, page)
        };

        var foundScores =
            document.DocumentNode.SelectNodes(
                ".//ul[contains(@class,'my_best_scoreList')]/li/div[contains(@class,'in')]");
        if (foundScores == null) return result;
        var scores = new List<PiuGameGetBestScoresResult.ScoreDto>();
        foreach (var scoreCard in foundScores)
        {
            var songName = HttpUtility.HtmlDecode(scoreCard.SelectNodes(".//div[contains(@class,'song_name')]").First()
                .ChildNodes.First()
                .InnerText);
            var typeString = scoreCard
                .SelectNodes(".//div[contains(@class,'stepBall_img_wrap')]//div[contains(@class,'tw')]//img")
                .First().GetAttributeValue("src", "");
            if (typeString.Contains("u_text", StringComparison.OrdinalIgnoreCase))
                continue;
            var chartType = GetChartTypeFromUrl(typeString);

            var difficultyDigits = string.Join("",
                scoreCard.SelectNodes(".//div[contains(@class,'stepBall_img_wrap')]//div[contains(@class,'imG')]//img")
                    .Select(n => ShortLevelRegex.Match(n.GetAttributeValue("src", "")))
                    .Where(m => m.Success)
                    .Select(m => m.Groups[1].Value));
            var difficulty = difficultyDigits.Length == 0 ? 29 : int.Parse(difficultyDigits);

            var scoreList = scoreCard.SelectNodes(".//div[contains(@class,'etc_con')]//ul").First();

            var score = scoreList.ChildNodes[1].ChildNodes[1].ChildNodes[1].ChildNodes[0].InnerText.Trim()
                .Replace(",", "");
            var plate = PlateRegex.Match(scoreList.ChildNodes[5].ChildNodes[1].ChildNodes[1].ChildNodes[0]
                .GetAttributeValue("src", "")).Groups[1].Value;
            try
            {
                scores.Add(new PiuGameGetBestScoresResult.ScoreDto
                {
                    ChartType = chartType!.Value,
                    Level = difficulty,
                    Plate = PhoenixPlateHelperMethods.ParseShorthand(plate),
                    Score = int.Parse(score),
                    SongName = songName
                });
            }
            catch (Exception e)
            {
                _logger.LogError(e, "Error parsing best score for {SongName}", songName);
            }
        }

        result.Scores = scores.ToArray();
        return result;
    }

    private static readonly TimeSpan RegexTimeout = TimeSpan.FromSeconds(2);

    private static readonly Regex CountRegex = new(@"\d[\d,]*", RegexOptions.Compiled, RegexTimeout);

    private static readonly Regex DecimalRegex =
        new(@"\d[\d,]*(?:\.\d+)?", RegexOptions.Compiled, RegexTimeout);

    private static readonly Regex PumbilityBadgeRegex = new(
        @"(?<path>(?:https?:)?(?:\/\/[^""']+)?\/l_img\/pumbility\/pumbility_(?<n>\d+)\.png)",
        RegexOptions.Compiled, RegexTimeout);

    private static readonly Regex PumbilityValueRegex = new(
        @"(?s)class=""in score"".*?>\s*([0-9,]+)<span class=""pumbility-point-sub"">\.(\d+)</span>",
        RegexOptions.Compiled, RegexTimeout);

    private static readonly Regex PageNumberRegex = new(@"page=(\d+)", RegexOptions.Compiled, RegexTimeout);

    private static readonly Regex GradeImageRegex =
        new(@"\/grade\/([a-z_]+)\.png", RegexOptions.Compiled | RegexOptions.IgnoreCase, RegexTimeout);

    private static readonly Regex PlateImageRegex =
        new(@"\/plate\/(?:s_)?([a-zA-Z]+)\.png", RegexOptions.Compiled, RegexTimeout);

    public async Task<PiuGameGetPlayDataResult> GetPlayData(MixEnum mix, HttpClient client, string bucket,
        CancellationToken cancellationToken)
    {
        var response = await GetWithRetries(
            $"{_urls.BaseUrlFor(mix)}/my_page/play_data.php?lv={HttpUtility.UrlEncode(bucket)}",
            cancellationToken, client);
        var document = new HtmlDocument();
        document.LoadHtml(response);

        var grades = new List<(string Type, int Count)>();
        var plates = new List<(string Type, int Count)>();
        int? catalogTotal = null;
        var tiles = document.DocumentNode
            .SelectNodes("//a[contains(@class,'play_log_btn')][.//i[contains(@class,'t_num')]]");
        foreach (var tile in tiles ?? new HtmlNodeCollection(null))
        {
            var text = HttpUtility.HtmlDecode(
                tile.SelectSingleNode(".//i[contains(@class,'t_num')]")?.InnerText ?? "");
            var numbers = CountRegex.Matches(text)
                .Select(m => int.Parse(m.Value.Replace(",", ""), CultureInfo.InvariantCulture)).ToArray();
            if (numbers.Length == 0) continue;
            if (numbers.Length > 1) catalogTotal ??= numbers[1];

            var type = tile.GetAttributeValue("data-type", "");
            if (type.Length == 0) continue;
            if (tile.GetAttributeValue("data-division", "plate") == "grade") grades.Add((type, numbers[0]));
            else plates.Add((type, numbers[0]));
        }

        var cumulative = mix == MixEnum.Phoenix2;
        var passes = cumulative
            ? grades.Concat(plates).Select(t => t.Count).DefaultIfEmpty(0).Max()
            : 0;

        var clearText = document.DocumentNode
            .SelectSingleNode("//div[contains(@class,'clear_w')]//div[contains(@class,'t1')]")?.InnerText;
        if (clearText != null)
        {
            var parts = CountRegex.Matches(HttpUtility.HtmlDecode(clearText))
                .Select(m => int.Parse(m.Value.Replace(",", ""), CultureInfo.InvariantCulture)).ToArray();
            if (parts.Length > 0) passes = parts[0];
            if (parts.Length > 1) catalogTotal = parts[1];
        }

        return new PiuGameGetPlayDataResult
        {
            Bucket = bucket,
            Passes = passes,
            CatalogTotal = catalogTotal,
            GradeCounts = cumulative ? DeCumulate(grades) : Exact(grades),
            PlateCounts = cumulative ? DeCumulate(plates) : Exact(plates),
            Buckets = LevelBuckets(document)
        };
    }

    private static IReadOnlyDictionary<string, int> DeCumulate(IReadOnlyList<(string Type, int Count)> tiles)
    {
        var result = new Dictionary<string, int>(StringComparer.Ordinal);
        var previous = 0;
        foreach (var (type, count) in tiles)
        {
            result[type] = count - previous;
            previous = count;
        }

        return result;
    }

    private static IReadOnlyDictionary<string, int> Exact(IReadOnlyList<(string Type, int Count)> tiles)
    {
        var result = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var (type, count) in tiles) result[type] = count;
        return result;
    }

    private static string[] LevelBuckets(HtmlDocument document)
    {
        var select = document.DocumentNode.SelectNodes("//select")
            ?.FirstOrDefault(s => s.GetAttributeValue("onchange", "")
                .Contains("lv=", StringComparison.OrdinalIgnoreCase));
        return select?.SelectNodes(".//option")
            ?.Select(o => o.GetAttributeValue("value", ""))
            .ToArray() ?? Array.Empty<string>();
    }

    public async Task<PiuGameGetPumbilityResult> GetPumbility(MixEnum mix, HttpClient client,
        CancellationToken cancellationToken)
    {
        var response = await GetWithRetries($"{_urls.BaseUrlFor(mix)}/my_page/pumbility.php",
            cancellationToken, client);
        var document = new HtmlDocument();
        document.LoadHtml(response);

        var totalText = HttpUtility.HtmlDecode(document.DocumentNode
            .SelectSingleNode("//div[contains(@class,'pumbility_total_wrap')]")?.InnerText ?? "");
        var totalMatch = DecimalRegex.Match(totalText);
        var total = totalMatch.Success
            ? double.Parse(totalMatch.Value.Replace(",", ""), NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture)
            : 0;

        var cards = document.DocumentNode.SelectNodes("//li[div[contains(@class,'top-wrap')]]");
        var entries = cards is { Count: > 0 }
            ? ParsePumbilityCards(cards)
            : ParsePumbilityRows(document.DocumentNode.SelectNodes(
                "//div[contains(@class,'pumblitiySt')]//ul[contains(@class,'list')]/li"));

        var badge = PumbilityBadgeRegex.Match(response);

        return new PiuGameGetPumbilityResult
        {
            Total = total,
            Entries = entries,
            BadgeIndex = badge.Success
                ? int.Parse(badge.Groups["n"].Value, NumberStyles.None, CultureInfo.InvariantCulture)
                : null,
            BadgeImageUrl = badge.Success
                ? new Uri(new Uri(_urls.BaseUrlFor(mix)), HttpUtility.HtmlDecode(badge.Groups["path"].Value))
                : null
        };
    }

    private PiuGameGetPumbilityResult.Entry[] ParsePumbilityCards(HtmlNodeCollection cards)
    {
        var entries = new List<PiuGameGetPumbilityResult.Entry>();
        foreach (var card in cards)
            try
            {
                var inner = card.InnerHtml;
                var type = ShortChartType(inner);
                if (type == null) continue;

                var value = PumbilityValueRegex.Match(inner);
                if (!value.Success) continue;

                entries.Add(new PiuGameGetPumbilityResult.Entry
                {
                    SongName = SongFromLabel(HttpUtility.HtmlDecode(
                        card.SelectSingleNode(".//div[contains(@class,'mid-wrap')]")?.InnerText.Trim() ?? "")),
                    ChartType = type.Value,
                    Level = ShortLevel(inner),
                    Grade = GradeFrom(inner),
                    Plate = PlateFrom(inner),
                    Value = double.Parse(
                        value.Groups[1].Value.Replace(",", "") + "." + value.Groups[2].Value,
                        NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture)
                });
            }
            catch (Exception e)
            {
                _logger.LogError(e, "Error parsing Phoenix 2 PUMBILITY card");
            }

        return entries.ToArray();
    }

    private PiuGameGetPumbilityResult.Entry[] ParsePumbilityRows(HtmlNodeCollection? rows)
    {
        var entries = new List<PiuGameGetPumbilityResult.Entry>();
        foreach (var row in rows ?? new HtmlNodeCollection(null))
            try
            {
                var inner = row.InnerHtml;
                var type = ShortChartType(inner);
                if (type == null) continue;

                var valueText = row
                    .SelectSingleNode(".//div[contains(@class,'score')]//i[contains(@class,'tt')]")?.InnerText;
                if (valueText == null) continue;

                entries.Add(new PiuGameGetPumbilityResult.Entry
                {
                    SongName = HttpUtility.HtmlDecode(row
                        .SelectSingleNode(".//div[contains(@class,'profile_name')]//p[contains(@class,'t1')]")
                        ?.InnerText.Trim() ?? ""),
                    ChartType = type.Value,
                    Level = ShortLevel(inner),
                    Grade = GradeFrom(inner),
                    Value = double.Parse(valueText.Replace(",", "").Trim(),
                        NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture)
                });
            }
            catch (Exception e)
            {
                _logger.LogError(e, "Error parsing Phoenix PUMBILITY row");
            }

        return entries.ToArray();
    }

    public async Task<PiuGameGetPlayLogResult> GetPlayLog(MixEnum mix, HttpClient client, string bucket,
        string type, bool isGrade, int page, CancellationToken cancellationToken)
    {
        var endpoint = isGrade ? "user_play_log_detail2.php" : "user_play_log_detail.php";
        var response = await GetWithRetries(
            $"{_urls.BaseUrlFor(mix)}/ajax/{endpoint}?lv={HttpUtility.UrlEncode(bucket)}" +
            $"&type={HttpUtility.UrlEncode(type)}&page={page}", cancellationToken, client);
        var document = new HtmlDocument();
        document.LoadHtml(response);

        var entries = new List<PiuGameGetPlayLogResult.Entry>();
        foreach (var li in document.DocumentNode.SelectNodes("//li[.//div[contains(@class,'song_name')]]")
                           ?? new HtmlNodeCollection(null))
        {
            var chartType = ShortChartType(li.InnerHtml);
            if (chartType == null) continue;

            entries.Add(new PiuGameGetPlayLogResult.Entry
            {
                SongName = HttpUtility.HtmlDecode(
                    li.SelectSingleNode(".//div[contains(@class,'song_name')]//p")?.InnerText.Trim()
                    ?? li.SelectSingleNode(".//div[contains(@class,'song_name')]")?.InnerText.Trim() ?? ""),
                ChartType = chartType.Value,
                Level = ShortLevel(li.InnerHtml)
            });
        }

        var maxPage = PageNumberRegex.Matches(response)
            .Select(m => int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture))
            .DefaultIfEmpty(1).Max();

        return new PiuGameGetPlayLogResult { Entries = entries.ToArray(), MaxPage = maxPage };
    }

    private static string SongFromLabel(string label)
    {
        var separator = label.LastIndexOf(" - ", StringComparison.Ordinal);
        return separator <= 0 ? label : label[..separator].Trim();
    }

    private static ChartType? ShortChartType(string html)
    {
        var match = ShortTypeRegex.Match(html);
        if (!match.Success) return null;
        return match.Groups[1].Value.ToLowerInvariant() switch
        {
            "s" => ChartType.Single,
            "d" => ChartType.Double,
            "c" => ChartType.CoOp,
            "sp" => ChartType.SinglePerformance,
            "dp" => ChartType.DoublePerformance,
            _ => null
        };
    }

    private static int ShortLevel(string html)
    {
        var digits = string.Join("", ShortLevelRegex.Matches(html).Select(m => m.Groups[1].Value));
        return digits.Length == 0 ? 29 : int.Parse(digits, CultureInfo.InvariantCulture);
    }

    private static PhoenixLetterGrade? GradeFrom(string html)
    {
        var match = GradeImageRegex.Match(html);
        if (!match.Success) return null;
        var stem = match.Groups[1].Value.ToLowerInvariant();
        if (stem.StartsWith("x_", StringComparison.Ordinal)) stem = stem[2..];
        return stem switch
        {
            "f" => PhoenixLetterGrade.F,
            "d" => PhoenixLetterGrade.D,
            "c" => PhoenixLetterGrade.C,
            "b" => PhoenixLetterGrade.B,
            "a" => PhoenixLetterGrade.A,
            "a_p" => PhoenixLetterGrade.APlus,
            "aa" => PhoenixLetterGrade.AA,
            "aa_p" => PhoenixLetterGrade.AAPlus,
            "aaa" => PhoenixLetterGrade.AAA,
            "aaa_p" => PhoenixLetterGrade.AAAPlus,
            "s" => PhoenixLetterGrade.S,
            "s_p" => PhoenixLetterGrade.SPlus,
            "ss" => PhoenixLetterGrade.SS,
            "ss_p" => PhoenixLetterGrade.SSPlus,
            "sss" => PhoenixLetterGrade.SSS,
            "sss_p" => PhoenixLetterGrade.SSSPlus,
            _ => null
        };
    }

    private static PhoenixPlate? PlateFrom(string html)
    {
        var match = PlateImageRegex.Match(html);
        if (!match.Success) return null;
        try
        {
            return PhoenixPlateHelperMethods.ParseShorthand(match.Groups[1].Value);
        }
        catch (KeyNotFoundException)
        {
            return null;
        }
    }

    private static readonly Regex ImageRegex =
        new(
            @"url\(\'(https\:\/\/(?:phoenix\.)?piugame\.com\/data\/(avatar|song)_img2?\/[A-Za-z0-9]+\.[A-Za-z]+\?v\=[0-9]+)\'\)",
            RegexOptions.Compiled);

    public async Task<PiuGameGetAccountDataResult> GetAccountData(MixEnum mix, HttpClient client,
        CancellationToken cancellationToken)
    {
        var response = await GetWithRetries($"{_urls.BaseUrlFor(mix)}/my_page/title.php",
            cancellationToken, client);


        var document = new HtmlDocument();
        document.LoadHtml(response);
        var lis = document.DocumentNode.SelectNodes(".//ul[contains(@class,'data_titleList2')]/li");
        if (lis == null)
            return new PiuGameGetAccountDataResult
            {
                AccountName = "INVALID",
                ImageUrl = new Uri("/notset", UriKind.Relative),
                RequiresLogin =
                    document.DocumentNode.SelectSingleNode(".//div[contains(@class,'login_wrap')]") != null,
                OffersLogOut =
                    document.DocumentNode.SelectSingleNode(".//a[contains(@href,'logout.php')]") != null
            };

        var titles = (from li in document.DocumentNode.SelectNodes(".//ul[contains(@class,'data_titleList2')]/li")
            let has = li.GetAttributeValue("class", "") == "have"
            let col = li.SelectSingleNode(".//p").GetAttributeValue("class", "")
                .Split(" ")
                .FirstOrDefault(c => c.StartsWith("col")) ?? ""
            let name = li.GetAttributeValue("data-name", "")
            select new PiuGameGetAccountDataResult.TitleEntry { ColClass = col, Have = has, Name = name }).ToArray();

        var accountName = document.DocumentNode
            .SelectSingleNode(".//div[contains(@class,'name_w')]/p[contains(@class,'t2')]")?.InnerText ?? "INVALID";
        var imageString = document
                              .DocumentNode.SelectSingleNode(".//div[contains(@class,'profile_img')]/div/div")
                              .GetAttributeValue("style", "")
                          ?? "";

        var imagePath = ImageRegex.Match(imageString).Groups[1].Value;
        return new PiuGameGetAccountDataResult
        {
            AccountName = accountName,
            ImageUrl = new Uri(imagePath, UriKind.Absolute),
            TitleEntries = titles
        };
    }

    public async Task<PiuGameGetUcsResult?> GetUcs(int ucsId, CancellationToken cancellationToken)
    {
        var response = await GetWithRetries($"{_urls.UcsBaseUrl}/bbs/board.php?bo_table=ucs_share&wr_id={ucsId}",
            cancellationToken);

        var document = new HtmlDocument();
        document.LoadHtml(response);
        var chartBox = document.DocumentNode.SelectSingleNode(".//div[contains(@class,'box1')]");
        if (chartBox == null) return null;

        var stepBall = chartBox.SelectSingleNode(".//div[contains(@class,'stepBall_in')]");
        if (stepBall == null) return null;

        var songName = chartBox
            .SelectSingleNode(
                ".//div[contains(@class,'con_in')]/div[contains(@class,'ti_wrap')]/p[contains(@class,'t1')]")
            ?.InnerText.Trim();
        if (songName == null) return null;


        var typeMatch = ShortTypeRegex.Match(stepBall.GetAttributeValue("style", ""));
        var chartType = typeMatch.Success
            ? typeMatch.Groups[1].Value.ToLower() switch
            {
                "c" => ChartType.CoOp,
                "s" => ChartType.Single,
                "d" => ChartType.Double,
                "sp" => ChartType.SinglePerformance,
                "dp" => ChartType.DoublePerformance,
                _ => ChartType.SinglePerformance
            }
            : ChartType.SinglePerformance;

        var difficultyLevelUrls = chartBox
            .SelectNodes(@".//div[contains(@class,'numw')]//img")
            .Select(i => i.GetAttributeValue("src", "Unknown")).ToArray();
        var level = 0;
        foreach (var url in difficultyLevelUrls)
        {
            level *= 10;
            var match = ShortLevelRegex.Match(url);
            if (!match.Success || !int.TryParse(match.Groups[1].Value, out var parsedLevel)) continue;

            level += parsedLevel;
        }

        var uploader = chartBox.SelectSingleNode(".//div[contains(@class,'stepPeople_in')]//i[contains(@class,'tt')]")
            ?.InnerText.Replace(" ", "").Trim();
        if (uploader == null) return null;

        var description = chartBox.SelectSingleNode(".//div[contains(@class,'page_con')]")?.InnerText ?? "";
        return new PiuGameGetUcsResult
        {
            ChartType = chartType,
            Description = description,
            Level = level,
            SongName = songName,
            Uploader = uploader
        };
    }

    public async Task<IEnumerable<GameCardRecord>> GetCards(MixEnum mix, HttpClient client,
        CancellationToken cancellationToken)
    {
        var html = await GetWithRetries($"{_urls.BaseUrlFor(mix)}/my_page/game_id_information.php",
            cancellationToken, client);
        var document = new HtmlDocument();
        document.LoadHtml(html);
        var profileBoxes = document.DocumentNode.SelectNodes(
            ".//div[contains(@id,'profile_modal')]//div[contains(@class,'in_profile')]");
        if (profileBoxes == null) return Array.Empty<GameCardRecord>();

        if (profileBoxes.Count == 0) return Array.Empty<GameCardRecord>();

        var mainId = document.DocumentNode
            .SelectSingleNode(
                ".//div[contains(@class,'subProfile_wrap')]//div[contains(@class,'name_w')]/p[contains(@class,'t2')]")
            ?.InnerText ?? "";
        if (string.IsNullOrWhiteSpace(mainId)) return Array.Empty<GameCardRecord>();

        return (from card in profileBoxes
            let tag = card.SelectSingleNode(".//div[contains(@class,'name_w')]/p[contains(@class,'t2')]")
                ?.InnerText ?? ""
            let id = card.SelectSingleNode(".//input[contains(@name,'sub_profile')]")
                ?.GetAttributeValue("value", "") ?? ""
            where !string.IsNullOrWhiteSpace(tag) && !string.IsNullOrWhiteSpace(id)
            select new GameCardRecord(tag, id, tag == mainId)).ToList();
    }

    public async Task SetCard(MixEnum mix, HttpClient client, string id, CancellationToken cancellationToken)
    {
        var result = await PostForMessageWithRetries($"{_urls.BaseUrlFor(mix)}/ajax/sub_profile.php",
            new Dictionary<string, string>
            {
                { "no", id }
            }, cancellationToken, client);
        result.EnsureSuccessStatusCode();
    }

    public async Task SetLanguage(MixEnum mix, HttpClient client, string language,
        CancellationToken cancellationToken)
    {
        await PostWithRetries($"{_urls.BaseUrlFor(mix)}/ajax/language_update.php",
            new Dictionary<string, string>
            {
                { "lang", language }
            }, cancellationToken, client);
    }

    public async Task<PiuGameGetSongPageResult> GetSongPage(MixEnum mix, HttpClient client, string songId,
        CancellationToken cancellationToken)
    {
        var html = await GetWithRetries($"{_urls.BaseUrlFor(mix)}/leaderboard/over_ranking_view.php?no={songId}",
            cancellationToken, client);
        var document = new HtmlDocument();
        document.LoadHtml(html);
        return new PiuGameGetSongPageResult
        {
            Language = LanguageOf(document),
            SongName = HttpUtility.HtmlDecode(document.DocumentNode
                .SelectSingleNode("//div[contains(@class,'rangking_level_w')]//div[contains(@class,'songName_w')]/p")
                ?.InnerText ?? "").Trim()
        };
    }

    public HttpClient ClientForAVisitor(MixEnum mix)
    {
        return SessionClient(_urls.BaseUrlFor(mix), new CookieContainer());
    }

    public async Task<IReadOnlyList<(int Id, string Title)>> GetUpdateNotices(MixEnum mix, HttpClient client,
        CancellationToken cancellationToken)
    {
        var html = await GetWithRetries($"{_urls.BaseUrlFor(mix)}{UpdateNotices}", cancellationToken, client);
        var document = new HtmlDocument();
        document.LoadHtml(html);
        return (document.DocumentNode.SelectNodes("//td[contains(@class,'w_tit')]//a") ?? Enumerable.Empty<HtmlNode>())
            .Select(link => (Id: NoticeIdRegex.Match(HttpUtility.HtmlDecode(link.GetAttributeValue("href", ""))), Title: OneLine(link.InnerText)))
            .Where(link => link.Id.Success)
            .Select(link => (int.Parse(link.Id.Groups[1].Value, CultureInfo.InvariantCulture), link.Title)).ToArray();
    }

    public async Task<IReadOnlyList<string>> GetUpdateNotice(MixEnum mix, HttpClient client, int id,
        CancellationToken cancellationToken)
    {
        var html = await GetWithRetries($"{_urls.BaseUrlFor(mix)}{UpdateNotices}&wr_id={id}", cancellationToken, client);
        var document = new HtmlDocument();
        document.LoadHtml(html);
        return (document.DocumentNode.SelectNodes("//div[contains(@class,'board_view_top') or contains(@class,'board_view_middle')]") ?? Enumerable.Empty<HtmlNode>())
            .SelectMany(part => TagRegex.Replace(LineEndRegex.Replace(ScriptRegex.Replace(part.InnerHtml, " "), "\n"), " ").Split('\n'))
            .Select(OneLine).Where(line => line.Length > 0).ToArray();
    }

    private static string LanguageOf(HtmlDocument document)
    {
        return document.DocumentNode.SelectSingleNode("//html")?.GetAttributeValue("lang", "") ?? "";
    }

    private static string OneLine(string html)
    {
        return string.Join(' ', HttpUtility.HtmlDecode(html).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }
}
