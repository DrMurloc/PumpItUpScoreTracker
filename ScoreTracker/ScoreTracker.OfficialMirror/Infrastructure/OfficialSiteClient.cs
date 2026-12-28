using ScoreTracker.OfficialMirror.Domain;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Security.Authentication;
using ScoreTracker.Domain.Exceptions;
using System.Text.RegularExpressions;
using System.Web;
using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ScoreTracker.OfficialMirror.Infrastructure.Apis.Contracts;
using ScoreTracker.OfficialMirror.Infrastructure.Apis.Dtos;
using ScoreTracker.OfficialMirror.Wiring;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Commands;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.OfficialMirror.Infrastructure;

internal sealed class OfficialSiteClient : IOfficialSiteClient
{
    private readonly IPiuGameApi _piuGame;
    private readonly IChartRepository _charts;
    private readonly ILogger _logger;
    private readonly IMediator _mediator;
    private readonly IBus _bus;
    private readonly ICurrentUserAccessor _currentUser;
    private readonly IScoreReader _phoenixRecords;
    private readonly IFileUploadClient _fileUpload;
    private readonly IDateTimeOffsetAccessor _dateTime;
    private readonly IDailyStepReader _dailyStep;
    private readonly PiuGameConfiguration _configuration;

    public OfficialSiteClient(IPiuGameApi piuGame, IChartRepository charts, ILogger<OfficialSiteClient> logger,
        IMediator mediator,
        ICurrentUserAccessor currentUser,
        IScoreReader phoenixRecords, IFileUploadClient fileUpload,
        IBus bus,
        IDateTimeOffsetAccessor dateTime,
        IDailyStepReader dailyStep,
        IOptions<PiuGameConfiguration> configuration)
    {
        _piuGame = piuGame;
        _charts = charts;
        _logger = logger;
        _mediator = mediator;
        _currentUser = currentUser;
        _phoenixRecords = phoenixRecords;
        _fileUpload = fileUpload;
        _bus = bus;
        _dateTime = dateTime;
        _dailyStep = dailyStep;
        _configuration = configuration.Value;
    }

    private async Task<HttpClient> GetServiceClient(MixEnum mix, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_configuration.ServiceUsername) ||
            string.IsNullOrWhiteSpace(_configuration.ServicePassword))
            throw new InvalidOperationException(
                "The Phoenix 2 leaderboards are login-gated: configure PiuGame:ServiceUsername and " +
                "PiuGame:ServicePassword (a dedicated service account) to run this import.");

        var (client, _) = await _piuGame.GetSessionId(mix, _configuration.ServiceUsername,
            _configuration.ServicePassword, cancellationToken);
        return client;
    }

    public async IAsyncEnumerable<OfficialChartBoardResult> GetOfficialChartBoards(MixEnum mix,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var listClient = mix == MixEnum.Phoenix2 ? await GetServiceClient(mix, cancellationToken) : null;
        var songs = new List<PiuGameGetSongsResult.SongDto>();
        var page = 1;
        while (true)
        {
            var nextPage = await _piuGame.Get20AboveSongs(mix, page, cancellationToken, listClient);
            songs.AddRange(nextPage.Results);
            if (nextPage.IsEnd) break;

            page++;
            await SweepDelay(cancellationToken);
        }

        var avatarCache = new Dictionary<string, Uri?>();
        var total = songs.Count;
        var index = 0;
        foreach (var song in songs)
        {
            index++;
            if (!DifficultyLevel.IsValid(song.Difficulty))
            {
                yield return new OfficialChartBoardResult(index, total, null,
                    $"unparsable level: {song.Name} {song.Type} {song.Difficulty}",
                    Array.Empty<OfficialChartLeaderboardEntry>(),
                    new MissingChartSighting(song.Name, song.Type, song.Difficulty));
                continue;
            }

            var chartType = Enum.Parse<ChartType>(song.Type);
            var chart = (await _charts.GetChartsForSong(mix, song.Name, cancellationToken))
                .FirstOrDefault(c => c.Type == chartType && c.Level == song.Difficulty);
            if (chart == null)
            {
                yield return new OfficialChartBoardResult(index, total, null,
                    $"no catalog chart: {song.Name} {song.Type} {song.Difficulty}",
                    Array.Empty<OfficialChartLeaderboardEntry>(),
                    new MissingChartSighting(song.Name, song.Type, song.Difficulty));
                continue;
            }

            _logger.LogInformation("Board {Index}/{Total}: {Song}", index, total, song.Name);
            var entries = new List<OfficialChartLeaderboardEntry>();
            string? failure = null;
            try
            {
                var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                for (var boardPage = 1;; boardPage++)
                {
                    var scores = await _piuGame.GetSongLeaderboard(mix, song.Id, boardPage, cancellationToken,
                        listClient);
                    var added = 0;
                    foreach (var score in scores.Results)
                    {
                        if (!seen.Add(score.ProfileName)) continue;

                        entries.Add(new OfficialChartLeaderboardEntry(score.ProfileName, chart, score.Score,
                            await MirrorAvatar(score.AvatarUrl, avatarCache, cancellationToken)));
                        added++;
                    }

                    if (scores.IsEnd || added == 0) break;

                    await SweepDelay(cancellationToken);
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception e)
            {
                _logger.LogWarning(e, "Board fetch failed for {Song} {Type} {Level}", song.Name, song.Type,
                    song.Difficulty);
                failure = $"fetch failed: {e.Message}";
            }

            yield return failure == null
                ? new OfficialChartBoardResult(index, total, chart, null, entries)
                : new OfficialChartBoardResult(index, total, chart, failure,
                    Array.Empty<OfficialChartLeaderboardEntry>());

            await SweepDelay(cancellationToken);
        }
    }

    public async Task<IEnumerable<RatingBoardEntry>> GetRatingBoards(MixEnum mix,
        CancellationToken cancellationToken)
    {
        var result = new List<RatingBoardEntry>(await GetPumbilityRatingBoards(mix, cancellationToken));
        if (mix == MixEnum.Phoenix2) return result;

        var leaderboardList = await _piuGame.GetLeaderboards(mix, cancellationToken);
        foreach (var leaderboard in leaderboardList.Entries)
        {
            var entries = await _piuGame.GetLeaderboard(mix, leaderboard.Id, cancellationToken);
            result.AddRange(entries.Entries.Select(e =>
                new RatingBoardEntry(leaderboard.Name, e.ProfileName, e.Rating)));
            await SweepDelay(cancellationToken);
        }

        return result;
    }

    private async Task<IEnumerable<RatingBoardEntry>> GetPumbilityRatingBoards(MixEnum mix,
        CancellationToken cancellationToken)
    {
        var client = mix == MixEnum.Phoenix2 ? await GetServiceClient(mix, cancellationToken) : null;
        var result = new List<RatingBoardEntry>();
        var boards = mix == MixEnum.Phoenix2
            ? new (ChartType?, string)[]
            {
                (null, "PUMBILITY"),
                (ChartType.Single, "PUMBILITY Singles"),
                (ChartType.Double, "PUMBILITY Doubles")
            }
            : new (ChartType?, string)[] { (null, "PUMBILITY") };
        var avatarCache = new Dictionary<string, Uri?>();
        foreach (var (chartType, boardName) in boards)
        {
            var seen = new HashSet<string>();
            var count = 0;
            for (var page = 1;; page++)
            {
                var board = await _piuGame.GetPumbilityRankings(mix, chartType, page, client, cancellationToken);
                var added = 0;
                foreach (var entry in board.Entries)
                {
                    if (!seen.Add(entry.ProfileName)) continue;

                    result.Add(new RatingBoardEntry(boardName, entry.ProfileName, (decimal)entry.Pumbility,
                        entry.AvatarUrl == null
                            ? null
                            : await MirrorAvatar(entry.AvatarUrl, avatarCache, cancellationToken)));
                    added++;
                    count++;
                }

                if (board.IsEnd || added == 0) break;

                await SweepDelay(cancellationToken);
            }

            _logger.LogInformation("{Board}: {Count} ranked players", boardName, count);
        }

        return result;
    }

    private async Task<Uri?> MirrorAvatar(Uri avatar, IDictionary<string, Uri?> cache,
        CancellationToken cancellationToken)
    {
        var key = avatar.ToString();
        if (cache.TryGetValue(key, out var mirrored)) return mirrored;

        mirrored = await ConvertPiuGameAvatarToPiuScoresAvatar(avatar, cancellationToken);
        cache[key] = mirrored;
        return mirrored;
    }

    private Task SweepDelay(CancellationToken cancellationToken)
    {
        return _configuration.SweepRequestDelayMilliseconds <= 0
            ? Task.CompletedTask
            : Task.Delay(_configuration.SweepRequestDelayMilliseconds, cancellationToken);
    }

    public async Task<string> SignIn(MixEnum mix, string username, string password,
        CancellationToken cancellationToken)
    {
        return (await _piuGame.GetSessionId(mix, username, password, cancellationToken)).sid;
    }

    public async Task<int> GetScorePageCount(MixEnum mix, string sid, CancellationToken cancellationToken)
    {
        var sessionId = _piuGame.ClientForSid(mix, sid);
        var response = await _piuGame.GetBestScores(mix, sessionId, 0, cancellationToken);
        return response.MaxPage;
    }

    public async Task<AccountCensus> GetOfficialCensus(MixEnum mix, Guid userId, string sid,
        CancellationToken cancellationToken)
    {
        var client = _piuGame.ClientForSid(mix, sid);
        await Status(userId, mix, "Reading your play data", cancellationToken);

        var landing = await _piuGame.GetPlayData(mix, client, CensusBuckets.All, cancellationToken);
        var buckets = new Dictionary<string, CensusBucket>(StringComparer.Ordinal);
        var offered = CensusBuckets.Partitioning(landing.Buckets);
        if (offered.Count > 0)
            await Status(userId, mix, "Reading your play data", cancellationToken,
                ImportStep.Counting(1, offered.Count));

        var read = 0;
        foreach (var bucket in offered)
        {
            var page = await _piuGame.GetPlayData(mix, client, bucket, cancellationToken);
            buckets[bucket] = new CensusBucket(bucket, page.Passes, page.GradeCounts, page.PlateCounts,
                page.CatalogTotal);
            await Status(userId, mix, $"Reading your play data ({++read} of {offered.Count})", cancellationToken,
                ImportStep.Counting(Math.Min(read + 1, offered.Count), offered.Count));
        }

        await AddSubTenResidual(mix, client, landing, buckets, cancellationToken);

        var pumbility = await _piuGame.GetPumbility(mix, client, cancellationToken);
        await MirrorPumbilityBadge(mix, pumbility, cancellationToken);
        return new AccountCensus(mix, buckets, pumbility.Total);
    }

    private async Task MirrorPumbilityBadge(MixEnum mix, PiuGameGetPumbilityResult pumbility,
        CancellationToken cancellationToken)
    {
        if (mix != MixEnum.Phoenix2 || pumbility.BadgeIndex is not { } index ||
            pumbility.BadgeImageUrl == null) return;

        try
        {
            _logger.LogInformation("PumbilityBadgeObservation Index={BadgeIndex} Pool={Pool}", index,
                pumbility.Total);

            var path = $"/pumbility/p2/pumbility_{index:00}.png";
            if (await _fileUpload.DoesFileExist(path, out _, cancellationToken)) return;

            await _fileUpload.CopyFromSource(pumbility.BadgeImageUrl, path, cancellationToken);
            _logger.LogInformation("Mirrored pumbility badge {BadgeIndex} from {Source}", index,
                pumbility.BadgeImageUrl);
        }
        catch (Exception e) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogError(e, "Pumbility badge mirror failed; the read continues");
        }
    }

    private const int MaxRepairPagesPerBucket = 400;

    public async Task<IReadOnlyList<OfficialRecordedScore>> GetBestScoresIn(MixEnum mix, Guid userId, string sid,
        IReadOnlyCollection<string> buckets, bool includeBroken, CancellationToken cancellationToken)
    {
        if (buckets.Count == 0) return Array.Empty<OfficialRecordedScore>();

        var client = _piuGame.ClientForSid(mix, sid);
        var cards = new List<PiuGameGetBestScoresResult.ScoreDto>();
        var pagesRead = 0;

        foreach (var bucket in buckets)
        {
            var seen = new HashSet<(string, ChartType, int, int, DateTimeOffset?)>();
            for (var page = 1; page <= MaxRepairPagesPerBucket; page++)
            {
                pagesRead++;
                await Status(userId, mix, PageStatus(bucket, page), cancellationToken,
                    bucket == CensusBuckets.All
                        ? ImportStep.ReadingEveryPage(pagesRead)
                        : ImportStep.Reading(pagesRead));
                var result = await _piuGame.GetBestScores(mix, client, page, cancellationToken, bucket);
                var added = 0;
                foreach (var card in result.Scores)
                {
                    if (!seen.Add((card.SongName.ToString(), card.ChartType, (int)card.Level, (int)card.Score,
                            card.RecordedAt))) continue;
                    cards.Add(card);
                    added++;
                }

                if (added == 0 || result.Scores.Length == 0) break;
            }
        }

        return (await MapBestList(mix, cards, includeBroken, cancellationToken)).Bests.Values.ToArray();
    }

    private static string PageStatus(string bucket, int page)
    {
        return bucket == CensusBuckets.All
            ? $"Reading every page of your best scores (page {page})"
            : $"Re-reading level {bucket} (page {page})";
    }

    private async Task AddSubTenResidual(MixEnum mix, HttpClient client, PiuGameGetPlayDataResult landing,
        IDictionary<string, CensusBucket> buckets, CancellationToken cancellationToken)
    {
        var lowest = landing.Buckets
            .Where(b => int.TryParse(b, NumberStyles.Integer, CultureInfo.InvariantCulture, out _))
            .Select(b => int.Parse(b, CultureInfo.InvariantCulture))
            .DefaultIfEmpty(1)
            .Min();
        if (lowest <= 1) return;

        var best = await _piuGame.GetBestScores(mix, client, 1, cancellationToken);
        if (best.TotalCharts == null) return;

        var residual = best.TotalCharts.Value - buckets.Values.Sum(b => b.Passes);
        if (residual <= 0) return;

        buckets[CensusBuckets.SubTen] = CensusBucket.Empty(CensusBuckets.SubTen) with { Passes = residual };
    }

    private Task Status(Guid userId, MixEnum mix, string status, CancellationToken cancellationToken,
        ImportStep? step = null)
    {
        return _mediator.Publish(
            new ImportStatusUpdatedEvent(userId, status, Array.Empty<RecordedPhoenixScore>(), mix, step),
            cancellationToken);
    }

    private async Task<Uri?> ConvertPiuGameAvatarToPiuScoresAvatar(Uri avatar, CancellationToken cancellationToken)
    {
        var match = ImageRegex.Match(avatar.ToString());
        var file = match.Groups["file"].Value;
        if (!match.Success || string.IsNullOrWhiteSpace(file)) return null;

        var folder = match.Groups["p2"].Success ? "avatars/p2" : "avatars";
        var path = $"/{folder}/{HttpUtility.UrlEncode(file)}";
        if (!await _fileUpload.DoesFileExist(path, out var imagePath, cancellationToken))
            imagePath = await _fileUpload.CopyFromSource(avatar, path, cancellationToken);

        return imagePath;
    }

    public async Task<ScrapedScores> GetRecordedScores(MixEnum mix, Guid userId,
        string sid, string? id,
        bool includeBroken,
        int? maxPages, CancellationToken cancellationToken)
    {
        await _mediator.Publish(
            new ImportStatusUpdatedEvent(userId, "Logging In",
                Array.Empty<RecordedPhoenixScore>(), mix), cancellationToken);
        var sessionId = _piuGame.ClientForSid(mix, sid);

        var gameCards = await _piuGame.GetCards(mix, sessionId, cancellationToken);
        var activeCard = gameCards.FirstOrDefault(c => c.IsActive);
        if (!string.IsNullOrWhiteSpace(id) && activeCard != null && activeCard.Id != id)
            await _piuGame.SetCard(mix, sessionId, id, cancellationToken);

        var accountInfo = await _piuGame.GetAccountData(mix, sessionId, cancellationToken);

        var firstPage = await _piuGame.GetBestScores(mix, sessionId, 1, cancellationToken);
        var responses = firstPage.Scores.Any(s => s.RecordedAt != null)
            ? await WalkDatedBestScores(mix, userId, sessionId, firstPage, cancellationToken)
            : await WalkClassicBestScores(mix, userId, sessionId, firstPage, maxPages, cancellationToken);

        var (results, listStageBreaks) = await MapBestList(mix, responses, includeBroken, cancellationToken);
        var recentPlays = await ResolveRecentPlays(mix, sessionId, cancellationToken);

        await LearnNoteCounts(mix, recentPlays, cancellationToken);
        await ObserveScoring(mix, sessionId, recentPlays, cancellationToken);
        await AnnounceDailySteps(mix, userId, recentPlays, cancellationToken);
        EnrichBestsFromRecentPlays(recentPlays, results, includeBroken);

        var entries = recentPlays
            .Select(p => (p.Chart, Best: BestOf(p.Plays)))
            .Where(x => x.Best != null)
            .Select(x => new ScoreImportCompletedEvent.ImportedScore(x.Chart.Id, x.Best!.Score!.Value,
                x.Best.Plate?.ToString(), x.Best.IsBroken))
            .ToArray();
        var observed = recentPlays
            .SelectMany(p => p.Plays.Where(s => s.RecordedAt != null)
                .Select(s => new RecordObservedPlaysCommand.ObservedPlay(p.Chart.Id, s.Score, s.Plate,
                    s.IsBroken, s.RecordedAt!.Value, JudgementsOf(s), s.IsStageBroken)))
            .Concat(listStageBreaks)
            .ToArray();

        await _bus.Publish(ScoreImportCompletedEvent.Create(_dateTime.Now,
                ScoreImportCompletedEvent.OfficialImportSource, userId, mix, entries.ToArray()),
            cancellationToken);
        return new ScrapedScores(results.Values.ToArray(), observed);
    }

    private static JudgementCounts JudgementsOf(PiuGameGetRecentScoresResult play)
    {
        return new JudgementCounts(play.Perfects, play.Greats, play.Goods, play.Bads, play.Misses);
    }

    private sealed record ChartPlays(Chart Chart, PiuGameGetRecentScoresResult[] Plays);

    private static PiuGameGetRecentScoresResult? BestOf(IEnumerable<PiuGameGetRecentScoresResult> plays)
    {
        PiuGameGetRecentScoresResult? winner = null;
        foreach (var next in plays.Where(p => BestAttemptPolicy.CanBeRecord(p.IsStageBroken)))
            if (winner == null || BestAttemptPolicy.Beats(winner.Score, winner.Plate, winner.IsBroken,
                    next.Score, next.Plate, next.IsBroken))
                winner = next;

        return winner;
    }

    private sealed record MappedBestList(Dictionary<Guid, OfficialRecordedScore> Bests,
        IReadOnlyList<RecordObservedPlaysCommand.ObservedPlay> StageBreaks);

    private async Task<MappedBestList> MapBestList(MixEnum mix,
        IEnumerable<PiuGameGetBestScoresResult.ScoreDto> responses, bool includeBroken,
        CancellationToken cancellationToken)
    {
        var results = new Dictionary<Guid, OfficialRecordedScore>();
        var stageBreaks = new List<RecordObservedPlaysCommand.ObservedPlay>();
        foreach (var response in responses)
        {
            var song = await GetMappedName(response.SongName, cancellationToken);
            var chart = (await _charts.GetChartsForSong(mix, song, cancellationToken))
                .FirstOrDefault(c => c.Type == response.ChartType && c.Level == response.Level);
            if (chart == null) continue;

            if (BestAttemptPolicy.IsWalkOff(response.IsBroken, response.Score, null)) continue;

            if (!BestAttemptPolicy.CanBeRecord(response.IsStageBroken))
            {
                if (response.RecordedAt is { } playedAt)
                    stageBreaks.Add(new RecordObservedPlaysCommand.ObservedPlay(chart.Id, null, null, true,
                        playedAt, null, IsStageBroken: true));
                continue;
            }

            if (response.IsBroken && !includeBroken) continue;

            if (results.TryGetValue(chart.Id, out var alreadyMapped) &&
                alreadyMapped.RecordedAt >= response.RecordedAt) continue;

            results[chart.Id] = new OfficialRecordedScore(chart, response.Score,
                BestAttemptPolicy.PlateFor(response.IsBroken, response.Plate),
                response.IsBroken, response.RecordedAt);
        }

        return new MappedBestList(results, stageBreaks);
    }

    private async Task<IReadOnlyList<ChartPlays>> ResolveRecentPlays(MixEnum mix, HttpClient sessionId,
        CancellationToken cancellationToken)
    {
        var recent = (await _piuGame.GetRecentScores(mix, sessionId, cancellationToken)).ToArray();
        var resolved = new List<ChartPlays>();
        foreach (var songGroup in recent.GroupBy(s => s.SongName))
        {
            var songName = await GetMappedName(songGroup.Key, cancellationToken);
            var chartDict = (await _charts.GetChartsForSong(mix, songName, cancellationToken)).ToArray();
            foreach (var chartGroup in songGroup.GroupBy(g => (g.Level, g.ChartType)))
            {
                var chart = chartDict.FirstOrDefault(c =>
                    c.Level == chartGroup.Key.Level && c.Type == chartGroup.Key.ChartType);
                if (chart == null) continue;

                var plays = chartGroup
                    .Where(s => !BestAttemptPolicy.IsWalkOff(s.IsBroken, s.Score, JudgementsOf(s)))
                    .ToArray();
                if (plays.Length == 0) continue;

                resolved.Add(new ChartPlays(chart, plays));
            }
        }

        return resolved;
    }

    private async Task LearnNoteCounts(MixEnum mix, IReadOnlyList<ChartPlays> recentPlays,
        CancellationToken cancellationToken)
    {
        foreach (var (chart, plays) in recentPlays)
        {
            if (chart.NoteCount != null) continue;

            var passed = plays.FirstOrDefault(s => !s.IsBroken);
            if (passed == null) continue;

            await _charts.UpdateNoteCount(mix, chart.Id, passed.NoteCount, cancellationToken);
        }
    }

    private async Task ObserveScoring(MixEnum mix, HttpClient sessionId,
        IReadOnlyList<ChartPlays> recentPlays, CancellationToken cancellationToken)
    {
        if (mix != MixEnum.Phoenix2) return;

        try
        {
            ScoringObservations.ObserveGrades(_logger, mix, recentPlays.SelectMany(p => p.Plays));

            var pumbility = await _piuGame.GetPumbility(mix, sessionId, cancellationToken);
            ScoringObservations.ObservePumbility(_logger, mix, pumbility.Entries);
            await MirrorPumbilityBadge(mix, pumbility, cancellationToken);
        }
        catch (Exception e) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogError(e, "Scoring observation failed; the import continues");
        }
    }

    private async Task AnnounceDailySteps(MixEnum mix, Guid userId, IReadOnlyList<ChartPlays> recentPlays,
        CancellationToken cancellationToken)
    {
        var dailyChartIds = (await _dailyStep.GetCurrentChartIds(mix, cancellationToken)).ToHashSet();
        foreach (var (chart, plays) in recentPlays.Where(p => dailyChartIds.Contains(p.Chart.Id)))
        {
            var best = BestOf(plays);
            if (best == null) continue;

            var lowestPass = plays.Where(s => !s.IsBroken).OrderBy(s => (int)s.Score!.Value).FirstOrDefault();
            await _bus.Publish(new DailyStepScoreObservedEvent(userId, mix, chart.Id,
                (int)best.Score!.Value, best.Plate?.ToString(), best.IsBroken,
                lowestPass == null ? (int?)null : (int)lowestPass.Score!.Value,
                lowestPass?.Plate?.ToString()), cancellationToken);
        }
    }

    private static void EnrichBestsFromRecentPlays(IReadOnlyList<ChartPlays> recentPlays,
        IDictionary<Guid, OfficialRecordedScore> results, bool includeBroken)
    {
        foreach (var (chart, plays) in recentPlays)
        {
            var best = BestOf(plays);
            if (best != null)
            {
                if (!results.ContainsKey(chart.Id))
                {
                    if (includeBroken)
                        results[chart.Id] = new OfficialRecordedScore(chart, best.Score!.Value, best.Plate, best.IsBroken);
                }
                else if (results[chart.Id] is { IsBroken: true } card && BestAttemptPolicy.Beats(card.Score, card.Plate,
                             card.IsBroken, best.Score, best.Plate, best.IsBroken))
                {
                    results[chart.Id] = new OfficialRecordedScore(chart, best.Score!.Value, best.Plate, best.IsBroken);
                }
            }

            if (!results.TryGetValue(chart.Id, out var saved)) continue;

            var producing = plays
                .Where(s => s.Score == saved.Score && s.IsBroken == saved.IsBroken)
                .OrderByDescending(s => s.RecordedAt ?? DateTimeOffset.MinValue)
                .FirstOrDefault();
            if (producing == null) continue;

            results[chart.Id] = saved with
            {
                Judgements = JudgementsOf(producing),
                RecordedAt = producing.RecordedAt ?? saved.RecordedAt
            };
        }
    }

    private const int MaxDatedPagesWithoutNewBest = 5;

    private async Task<List<PiuGameGetBestScoresResult.ScoreDto>> WalkDatedBestScores(MixEnum mix, Guid userId,
        HttpClient sessionId, PiuGameGetBestScoresResult firstPage,
        CancellationToken cancellationToken)
    {
        var responses = new List<PiuGameGetBestScoresResult.ScoreDto>();
        var seen = new HashSet<(string, ChartType, int, int, DateTimeOffset?)>();
        var storedBests = (await _phoenixRecords.GetBestScores(mix, userId, cancellationToken))
            .ToDictionary(r => r.ChartId);
        var pagesWithoutNewBest = 0;
        var page = firstPage;
        for (var pageNumber = 1; pageNumber <= 1000; pageNumber++)
        {
            await _mediator.Publish(
                new ImportStatusUpdatedEvent(userId, $"Reading page {pageNumber} (Best Scores)",
                    Array.Empty<RecordedPhoenixScore>(), mix, ImportStep.Reading(pageNumber)),
                cancellationToken);
            var added = 0;
            var newBests = 0;
            foreach (var score in page.Scores)
            {
                if (!seen.Add((score.SongName.ToString(), score.ChartType, (int)score.Level, (int)score.Score,
                        score.RecordedAt))) continue;

                responses.Add(score);
                added++;
                if (await IsNewOrImprovedBest(mix, score, storedBests, cancellationToken)) newBests++;
            }

            if (added == 0 || page.Scores.Length == 0) break;

            pagesWithoutNewBest = newBests == 0 ? pagesWithoutNewBest + 1 : 0;
            if (pagesWithoutNewBest >= MaxDatedPagesWithoutNewBest) break;

            page = await _piuGame.GetBestScores(mix, sessionId, pageNumber + 1, cancellationToken);
        }

        return responses;
    }

    private async Task<bool> IsNewOrImprovedBest(MixEnum mix, PiuGameGetBestScoresResult.ScoreDto card,
        IReadOnlyDictionary<Guid, RecordedPhoenixScore> storedBests, CancellationToken cancellationToken)
    {
        var song = await GetMappedName(card.SongName, cancellationToken);
        var chart = (await _charts.GetChartsForSong(mix, song, cancellationToken))
            .FirstOrDefault(c => c.Type == card.ChartType && c.Level == card.Level);
        if (chart == null) return false;
        if (BestAttemptPolicy.IsWalkOff(card.IsBroken, card.Score, null)) return false;
        if (!BestAttemptPolicy.CanBeRecord(card.IsStageBroken)) return false;

        return BestAttemptPolicy.Beats(storedBests.GetValueOrDefault(chart.Id), card.Score,
            BestAttemptPolicy.PlateFor(card.IsBroken, card.Plate), card.IsBroken);
    }

    private async Task<List<PiuGameGetBestScoresResult.ScoreDto>> WalkClassicBestScores(MixEnum mix, Guid userId,
        HttpClient sessionId, PiuGameGetBestScoresResult firstPage, int? maxPages,
        CancellationToken cancellationToken)
    {
        var finalPage = firstPage.MaxPage;
        maxPages ??= finalPage;
        var responses = new List<PiuGameGetBestScoresResult.ScoreDto>();
        var currentPage = 1;
        var page = firstPage;
        while (currentPage <= maxPages.Value)
        {
            await _mediator.Publish(
                new ImportStatusUpdatedEvent(userId, $"Reading page {currentPage} of {maxPages} (New Passes)",
                    Array.Empty<RecordedPhoenixScore>(), mix, ImportStep.Reading(currentPage)),
                cancellationToken);
            if (currentPage > 1) page = await _piuGame.GetBestScores(mix, sessionId, currentPage, cancellationToken);
            responses.AddRange(page.Scores);
            currentPage++;
            _logger.LogInformation($"Page {currentPage}");
        }

        var pagesWithNoUpscore = 0;
        var bestScores =
            (await _phoenixRecords.GetBestScores(mix, userId, cancellationToken))
            .ToDictionary(r =>
                r.ChartId);
        while (pagesWithNoUpscore <= 3 && currentPage <= finalPage)
        {
            pagesWithNoUpscore++;
            var nextPage = await _piuGame.GetBestScores(mix, sessionId, currentPage, cancellationToken);
            await _mediator.Publish(
                new ImportStatusUpdatedEvent(userId, $"Reading page {currentPage} (Up-scores)",
                    Array.Empty<RecordedPhoenixScore>(), mix, ImportStep.Reading(currentPage)),
                cancellationToken);

            foreach (var score in nextPage.Scores)
            {
                var song = await GetMappedName(score.SongName, cancellationToken);

                var chart = (await _charts.GetChartsForSong(mix, song, cancellationToken))
                    .FirstOrDefault(c => c.Type == score.ChartType && c.Level == score.Level);
                if (chart == null) continue;
                if (bestScores.ContainsKey(chart.Id) && score.Score <= (bestScores[chart.Id].Score ?? 0)) continue;

                responses.Add(score);
                pagesWithNoUpscore = 0;
            }

            currentPage++;
        }

        return responses;
    }

    private readonly Regex ImageRegex =
        new(@"avatar_img(?<p2>2)?\/(?<file>[A-Za-z0-9_\-]+\.[A-Za-z]{3,4})", RegexOptions.Compiled);

    public async Task<PiuGameAccountDataImport> GetAccountData(MixEnum mix, string sid, string? id,
        CancellationToken cancellationToken)
    {
        var client = _piuGame.ClientForSid(mix, sid);

        if (!string.IsNullOrWhiteSpace(id)) await _piuGame.SetCard(mix, client, id, cancellationToken);

        var importedData = await _piuGame.GetAccountData(mix, client, cancellationToken);
        ThrowIfAccountInvalid(importedData);
        var imagePath = await ConvertPiuGameAvatarToPiuScoresAvatar(importedData.ImageUrl, cancellationToken);
        var titles = importedData.TitleEntries.Where(t => t.Have).Select(t =>
            t.Name + (t.Name.ToString().Contains("GAMER") || t.Name == "LOVERS"
                ? t.ColClass switch
                {
                    "col1" => " (Platinum)",
                    "col2" => " (Gold)",
                    "col3" => " (Silver)",
                    "col4" => " (Bronze)",
                    _ => ""
                }
                : "")).Select(Name.From).ToArray();
        return new PiuGameAccountDataImport(imagePath, importedData.AccountName, titles, sid);
    }

    public async Task<IEnumerable<GameCardRecord>> GetGameCards(MixEnum mix, string sid,
        CancellationToken cancellationToken)
    {
        var session = _piuGame.ClientForSid(mix, sid);
        var account = await _piuGame.GetAccountData(mix, session, cancellationToken);
        ThrowIfAccountInvalid(account);
        return await _piuGame.GetCards(mix, session, cancellationToken);
    }

    public async Task<Contracts.PiuGameAccountIdentity> GetAccountIdentity(MixEnum mix, string username,
        string password,
        CancellationToken cancellationToken)
    {
        var session = (await _piuGame.GetSessionId(mix, username, password, cancellationToken)).client;
        var account = await _piuGame.GetAccountData(mix, session, cancellationToken);
        ThrowIfAccountInvalid(account);
        var cards = (await _piuGame.GetCards(mix, session, cancellationToken)).ToArray();
        var imagePath = await ConvertPiuGameAvatarToPiuScoresAvatar(account.ImageUrl, cancellationToken);
        return new Contracts.PiuGameAccountIdentity(username, account.AccountName, imagePath, cards);
    }

    private static void ThrowIfAccountInvalid(PiuGameGetAccountDataResult account)
    {
        if (account.AccountName != "INVALID") return;
        if (account.RequiresLogin)
            throw new InvalidCredentialException("Invalid username or password",
                account.OffersLogOut ? new NoGameAccountAssociatedException() : null);
        throw new NoGameAccountAssociatedException();
    }

    private async Task<string> GetMappedName(string songName, CancellationToken cancellationToken)
    {
        songName = songName.Trim();
        var cultureMapping = await _charts.GetEnglishLookup("ko-KR", cancellationToken);
        if (ManualMappings.TryGetValue(songName, out var mapping)) songName = mapping;

        if (cultureMapping.TryGetValue(songName, out var value)) songName = value;

        return songName;
    }

    private static readonly IDictionary<string, string> ManualMappings =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "Kasou Shinja仮装信者", "Kasou Shinja" },
            { "Re：End of a Dream", "Re:End of a Dream" },
            { "CROSS RAY (feat. 月下Lia)", "Cross Ray" },
            { "ヨロピク ピクヨロ！", "Yoropiku Pikuyoro !" },
            { "甘い誘惑デインジャラス", "Amai Yuuwaku Dangerous" },
            { "甘い誘惑デインジャラス\nAmai Yuuwaku Dangerous", "Amai Yuuwaku Dangerous" },
            { "ヨロピク ピクヨロ！\nYoropiku Pikuyoro !", "Yoropiku Pikuyoro !" },
            { "Dual Racing", "Dual Racing <RED vs BLUE>" },
            { "듀얼 레이싱", "Dual Racing <RED vs BLUE>" }
        };

    public async Task<(IReadOnlyList<ChartPopularityLeaderboardEntry> Entries,
        IReadOnlyList<MissingChartSighting> Missing)> GetOfficialChartLeaderboardEntries(MixEnum mix,
        CancellationToken cancellationToken)
    {
        var client = mix == MixEnum.Phoenix2 ? await GetServiceClient(mix, cancellationToken) : null;
        var missingCharts = new List<PiuGameGetChartPopularityLeaderboardResult.Entry>();
        var page = 0;
        var rawRows = 0;
        var apiResults = new List<PiuGameGetChartPopularityLeaderboardResult.Entry>();
        while (true)
        {
            _logger.LogInformation($"Pulling page {page}");
            var nextResult = await _piuGame.GetChartPopularityLeaderboard(mix, page, _dateTime.Now,
                cancellationToken, client);
            apiResults.AddRange(nextResult.Entries);
            rawRows += nextResult.RawRowCount;
            if (nextResult.RawRowCount < 50) break;

            page += 50;
            await SweepDelay(cancellationToken);
        }

        _logger.LogInformation(
            "Popularity walk {Mix}: {Pages} pages, {Raw} raw tiles, {Parsed} parsed",
            mix, page / 50 + 1, rawRows, apiResults.Count);

        var result = new List<ChartPopularityLeaderboardEntry>();
        foreach (var apiResult in apiResults)
        {
            var song = await GetMappedName(apiResult.SongName, cancellationToken);

            var charts = (await _charts.GetChartsForSong(mix, song, cancellationToken)).ToArray();
            var chart = charts
                .FirstOrDefault(c => c.Level == apiResult.ChartLevel && c.Type == apiResult.ChartType);

            if (chart == null)
            {
                missingCharts.Add(apiResult);
                continue;
            }

            result.Add(new ChartPopularityLeaderboardEntry(chart, apiResult.Place,
                new Uri(apiResult.SongImage, UriKind.Absolute)));
        }

        _logger.LogInformation("Popularity {Mix}: {Mapped} charts ranked, {Unmapped} unmapped",
            mix, result.Count, missingCharts.Count);
        return (result, missingCharts
            .Select(m => new MissingChartSighting(m.SongName.ToString(), m.ChartType.ToString(),
                (int)m.ChartLevel))
            .ToArray());
    }

    public async Task<PiuGameUcsEntry?> GetUcs(int id, CancellationToken cancellationToken)
    {
        var entry = await _piuGame.GetUcs(id, cancellationToken);
        if (entry == null) return null;

        var songName = await GetMappedName(entry.SongName, cancellationToken);
        var song = (await _charts.GetChartsForSong(MixEnum.Phoenix, songName, cancellationToken))
            .FirstOrDefault()?.Song;
        if (song == null) return null;

        return new PiuGameUcsEntry(id,
            new Chart(new Guid(), MixEnum.Phoenix, song, entry.ChartType, entry.Level, MixEnum.Phoenix, entry.Uploader,
                null), entry.Description);
    }
}
