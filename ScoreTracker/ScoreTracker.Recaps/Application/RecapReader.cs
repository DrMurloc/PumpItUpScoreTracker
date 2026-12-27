using ScoreTracker.Domain.Models.Titles.Phoenix;
using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Domain;
using ScoreTracker.Recaps.Domain.Year2026;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Recaps.Application;

internal sealed class RecapReader(
    IStoredScoreReader scores,
    IChartRepository charts,
    IOfficialPlacementReader officialBoards,
    IChallengeEntryReader challenges,
    ICommunityReader communities,
    IHardmodeChartReader hardmode,
    IPlayerStatsReader ratings,
    IPlayerHistoryRepository ratingHistory,
    ITitleRepository titles,
    IChartSkillReader skills,
    IUserReader users,
    PurgedAccounts purged)
{
    private const int NamesOnAWorldBoard = 100;
    private const int MostPlaysOfAPlayer = 20_000;

    public async Task<PlayersRead> Read(RecapEdition edition, IReadOnlyCollection<Guid> players, CancellationToken cancellationToken)
    {
        var userIds = await WithoutThoseWithMorePlaysThanAnybodyMakes(players, cancellationToken);
        var there = await ReadWhatThereWas(edition, cancellationToken);
        var arrivals = await ReadArrivals(userIds, cancellationToken);
        var onRecord = await ReadScores(edition, there.Charts, arrivals, userIds, cancellationToken);
        return new PlayersRead(there, onRecord.ToDictionary(player => player.Key, player => player.Value.Scores),
            await ReadPlayers(edition, onRecord.Where(player => player.Value.Scores.HasARecap).ToDictionary(), arrivals, cancellationToken));
    }

    public async Task<PlayerScores?> ReadScoresOf(RecapEdition edition, Guid userId, CancellationToken cancellationToken)
    {
        if ((await WithoutThoseWithMorePlaysThanAnybodyMakes([userId], cancellationToken)).Count == 0) return null;

        var onRecord = await ReadScores(edition, await ReadCharts(edition.Mixes, cancellationToken),
            await ReadArrivals([userId], cancellationToken), [userId], cancellationToken);
        return onRecord.TryGetValue(userId, out var player) ? player.Scores : null;
    }

    public async Task<bool> HasBeenRated(Guid userId, CancellationToken cancellationToken)
    {
        return (await ratingHistory.GetFirstSeen(cancellationToken)).ContainsKey(userId);
    }

    private async Task<IReadOnlyCollection<Guid>> WithoutThoseWithMorePlaysThanAnybodyMakes(IReadOnlyCollection<Guid> players,
        CancellationToken cancellationToken)
    {
        var plays = await scores.CountPlays(players, cancellationToken);
        return players.Where(player => plays.GetValueOrDefault(player) <= MostPlaysOfAPlayer).ToArray();
    }

    private async Task<WhatThereWas> ReadWhatThereWas(RecapEdition edition, CancellationToken cancellationToken)
    {
        return new WhatThereWas(edition,
            await ReadCharts(edition.Mixes, cancellationToken),
            await communities.GetPlayerMadeCommunities(cancellationToken),
            await officialBoards.GetAveragePopularity(MixEnum.Phoenix2, cancellationToken),
            (await hardmode.GetQualifyingCharts(MixEnum.Phoenix2, cancellationToken)).Select(c => c.ChartId).ToHashSet(),
            (await challenges.GetWeeklyCharts(MixEnum.Phoenix2, cancellationToken)).ToHashSet(),
            await skills.GetBracketShares(cancellationToken));
    }

    private async Task<IReadOnlyDictionary<MixEnum, IReadOnlyDictionary<Guid, Chart>>> ReadCharts(IEnumerable<MixEnum> mixes,
        CancellationToken cancellationToken)
    {
        var chartsOn = new Dictionary<MixEnum, IReadOnlyDictionary<Guid, Chart>>();
        foreach (var mix in mixes)
            chartsOn[mix] = (await charts.GetCharts(mix, cancellationToken: cancellationToken))
                .ToDictionary(c => c.Id);
        return chartsOn;
    }

    private async Task<IReadOnlyDictionary<Guid, (PlayerScores Scores, Name? Country, ScoreJournalEntry? LastOnPhoenixBefore)>> ReadScores(
        RecapEdition edition, IReadOnlyDictionary<MixEnum, IReadOnlyDictionary<Guid, Chart>> chartsOn, Arrivals arrivals,
        IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken)
    {
        var book = new ScoreBook(edition, chartsOn, arrivals.IsNew);
        var lastOnPhoenixBefore = new Dictionary<Guid, ScoreJournalEntry>();
        await foreach (var play in scores.GetPlaysAndTheLastDatedOnesBefore(userIds, edition.Mixes, edition.From, edition.FinalFrom,
                           cancellationToken))
            if (play.OccurredAt >= edition.From) book.Add(play);
            else if (play.Mix == MixEnum.Phoenix) lastOnPhoenixBefore[play.UserId] = play;
        await foreach (var record in scores.GetRecords(userIds, cancellationToken))
            book.Add(record);
        await foreach (var pass in scores.GetPassesBefore(userIds, MixEnum.Phoenix, edition.From, cancellationToken))
            book.Add(pass);

        var onRecord = book.Read();
        return (await users.GetUsers(onRecord.Keys.ToArray(), cancellationToken)).Where(user => !purged.Contains(user.Id))
            .ToDictionary(user => user.Id, user => (onRecord[user.Id], user.Country, lastOnPhoenixBefore.GetValueOrDefault(user.Id)));
    }

    private async Task<Arrivals> ReadArrivals(IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken)
    {
        return new Arrivals(await ratingHistory.GetFirstSeen(cancellationToken),
            (await scores.GetOfficialImports(userIds, MixEnum.Phoenix2, cancellationToken)).ToLookup(i => i.UserId, i => i.StartedAt));
    }

    private async Task<IReadOnlyList<RecapPlayer>> ReadPlayers(RecapEdition edition,
        IReadOnlyDictionary<Guid, (PlayerScores Scores, Name? Country, ScoreJournalEntry? LastOnPhoenixBefore)> onRecord,
        Arrivals arrivals, CancellationToken cancellationToken)
    {
        if (onRecord.Count == 0) return [];

        var ids = onRecord.Keys.ToArray();
        var chartsOfOlderMixes = await ReadCharts(onRecord.Values.SelectMany(player => player.Scores.OnOlderMixesIn(edition))
            .Select(record => record.Mix).Distinct(), cancellationToken);
        var dailySteps = (await challenges.GetDailyEntries(MixEnum.Phoenix2, ids, cancellationToken)).ToLookup(e => e.UserId);
        var rated = (await ratings.GetStats(MixEnum.Phoenix2, ids, cancellationToken)).ToDictionary(r => r.UserId);
        var hardmodeSwitches = await users.GetUiSetting(HardmodeOptIn.SettingKey, ids, cancellationToken);
        var weeksOnWorldBoards = (await officialBoards.GetWeeksOnBoards(MixEnum.Phoenix2, ids.Where(arrivals.IsNew).ToArray(),
            edition.FinalFrom, cancellationToken)).ToLookup(week => week.UserId);
        var onPhoenix = (await ratingHistory.GetHistory(MixEnum.Phoenix,
                onRecord.Where(player => HasToTellThisYearOnPhoenixFromBefore(player.Value.Scores)).Select(player => player.Key), cancellationToken))
            .ToLookup(rating => rating.UserId);

        var players = new List<RecapPlayer>();
        foreach (var (id, (theirScores, country, lastOnPhoenixBefore)) in onRecord)
        {
            var names = await officialBoards.GetAccountsOnChartBoards(MixEnum.Phoenix2, edition.From, edition.Until, id, cancellationToken);
            players.Add(new RecapPlayer(id, null, theirScores, lastOnPhoenixBefore,
                arrivals.Imports[id].Order().ToArray(),
                await ReadWorldPlaces(edition, id, cancellationToken),
                dailySteps[id].ToArray(),
                rated.GetValueOrDefault(id),
                country,
                !string.IsNullOrWhiteSpace(hardmodeSwitches.GetValueOrDefault(id)),
                await ReadTitles(MixEnum.Phoenix2, Phoenix2TitleList.BuildList(), id, cancellationToken))
            {
                FirstSeen = arrivals.FirstSeenOf(id), SeenBefore = arrivals.SeenBefore(id),
                PhoenixRatings = RatingsOnPhoenix(edition, theirScores, onPhoenix[id]),
                WorldBoards = names.Where(name => name.IsStillThere).Select(name => name.ChartId).ToHashSet(),
                WorldBoardsOfTheTime = names.Count,
                WeeksOnWorldBoards = weeksOnWorldBoards[id].ToArray(),
                TitlesOnPhoenix = arrivals.IsNew(id) && !theirScores.Mixes.ContainsKey(MixEnum.Phoenix2)
                    ? (await ReadTitles(MixEnum.Phoenix, PhoenixTitleList.BuildList(), id, cancellationToken)).Count
                    : 0,
                OnOlderMixes = OnOlderMixes.Of(theirScores.OnOlderMixesIn(edition), chartsOfOlderMixes)
            });
        }

        return players;
    }

    private async Task<IReadOnlyDictionary<MixEnum, IReadOnlyList<AccountPlacement>>> ReadWorldPlaces(RecapEdition edition, Guid userId,
        CancellationToken cancellationToken)
    {
        var places = new Dictionary<MixEnum, IReadOnlyList<AccountPlacement>>();
        foreach (var mix in edition.Mixes.Where(m => m.HasOfficialBoards()))
            places[mix] = await officialBoards.GetAccountPlacements(mix, edition.From, edition.Until, NamesOnAWorldBoard, userId,
                cancellationToken);
        return places;
    }

    private async Task<IReadOnlyList<Name>> ReadTitles(MixEnum mix, IEnumerable<PhoenixTitle> ofTheMix, Guid userId,
        CancellationToken cancellationToken)
    {
        var thereAre = ofTheMix.Select(title => title.Name).ToHashSet();
        return (await titles.GetCompletedTitles(mix, userId, cancellationToken)).Select(title => title.Title)
            .Where(thereAre.Contains).ToArray();
    }

    private static bool HasToTellThisYearOnPhoenixFromBefore(PlayerScores player)
    {
        return player.Mixes.GetValueOrDefault(MixEnum.Phoenix)?.Plays is { Count: > 0 } onPhoenix
            && (onPhoenix.Any(play => !play.HasADate)
                || !(player.Mixes.GetValueOrDefault(MixEnum.Phoenix2)?.Plays.Count >= PlayersYear.EnoughPlays));
    }

    private static RatedOnPhoenix RatingsOnPhoenix(RecapEdition edition, PlayerScores player, IEnumerable<PlayerRatingRecord> history)
    {
        var inOrder = history.OrderBy(rated => rated.Date).ToArray();
        var lastPlay = player.Mixes.GetValueOrDefault(MixEnum.Phoenix)?.Plays.LastOrDefault()?.At;
        return new RatedOnPhoenix(Of(inOrder.LastOrDefault(rated => rated.Date < edition.From)),
            Of(inOrder.FirstOrDefault(rated => rated.Date >= lastPlay) ?? inOrder.LastOrDefault(rated => edition.Covers(rated.Date))));

        static Rated? Of(PlayerRatingRecord? rated)
        {
            return rated == null ? null : new Rated(DateOnly.FromDateTime(rated.Date.UtcDateTime), rated.CompetitiveLevel, rated.PassCount);
        }
    }
}
