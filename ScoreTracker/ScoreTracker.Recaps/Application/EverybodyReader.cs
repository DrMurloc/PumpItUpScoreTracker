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

internal sealed class EverybodyReader(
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

    public async Task<Everybody> Read(RecapEdition edition, CancellationToken cancellationToken)
    {
        var chartsOn = await ReadCharts(edition, cancellationToken);
        var (onRecord, countries) = await ReadScores(edition, chartsOn, null, cancellationToken);
        var secondAccounts = SecondAccounts.Among(onRecord);
        var onWorldBoards = await ReadWorldBoards(edition, null, OnWorldBoards.Nobody, cancellationToken);
        return new Everybody(edition,
            await ReadPlayers(edition, onRecord, countries, player => secondAccounts.TryGetValue(player, out var first) ? first : null,
                onWorldBoards, null, cancellationToken),
            chartsOn,
            edition.Mixes.ToDictionary(mix => mix, mix => new BestPasses(onRecord
                .Where(p => !secondAccounts.ContainsKey(p.Key) && p.Value.Mixes.ContainsKey(mix))
                .Select(p => (p.Key, p.Value.Mixes[mix])))),
            await communities.GetPlayerMadeCommunities(cancellationToken: cancellationToken),
            await officialBoards.GetAveragePopularity(MixEnum.Phoenix2, cancellationToken),
            (await hardmode.GetQualifyingCharts(MixEnum.Phoenix2, cancellationToken)).Select(c => c.ChartId).ToHashSet(),
            (await challenges.GetWeeklyCharts(MixEnum.Phoenix2, cancellationToken)).ToHashSet(),
            await skills.GetBracketShares(cancellationToken)) { OnWorldBoards = onWorldBoards };
    }

    public async Task<RecapPlayer?> ReadOne(Guid userId, Morning morning, CancellationToken cancellationToken)
    {
        var chartsOn = await ReadCharts(morning.Edition, cancellationToken);
        morning.UseTheChartsThereAreNow(chartsOn);
        var (onRecord, countries) = await ReadScores(morning.Edition, chartsOn, userId, cancellationToken);
        if (!onRecord.Values.Any(player => player.HasARecap)) return null;

        var theirCommunities = await communities.GetPlayerMadeCommunities(userId, cancellationToken);
        var players = await ReadPlayers(morning.Edition, onRecord, countries,
            player => SecondAccounts.FirstAccountOf(player, onRecord[player], morning.Compared.Others.Crowd.Together),
            await ReadWorldBoards(morning.Edition, userId, morning.OnWorldBoards, cancellationToken), userId, cancellationToken);
        return players.Single() with { CommunitiesNow = theirCommunities.Select(community => community.Id).ToHashSet() };
    }

    private async Task<IReadOnlyDictionary<MixEnum, IReadOnlyDictionary<Guid, Chart>>> ReadCharts(RecapEdition edition,
        CancellationToken cancellationToken)
    {
        var chartsOn = new Dictionary<MixEnum, IReadOnlyDictionary<Guid, Chart>>();
        foreach (var mix in edition.Mixes)
            chartsOn[mix] = (await charts.GetCharts(mix, cancellationToken: cancellationToken))
                .ToDictionary(c => c.Id);
        return chartsOn;
    }

    private async Task<(IReadOnlyDictionary<Guid, PlayerScores> Scores, IReadOnlyDictionary<Guid, Name?> Countries)>
        ReadScores(RecapEdition edition, IReadOnlyDictionary<MixEnum, IReadOnlyDictionary<Guid, Chart>> chartsOn,
            Guid? userId, CancellationToken cancellationToken)
    {
        var book = new ScoreBook(edition, chartsOn);
        await foreach (var play in scores.GetPlays(edition.Mixes, edition.From, edition.Until, userId, cancellationToken))
            book.Add(play);
        await foreach (var record in scores.GetRecords(userId, cancellationToken))
            book.Add(record);
        await foreach (var pass in scores.GetPassesBefore(MixEnum.Phoenix, edition.From, userId, cancellationToken))
            book.Add(pass);

        var onRecord = book.Read();
        var countries = (await users.GetUsers(onRecord.Keys.ToArray(), cancellationToken))
            .ToDictionary(u => u.Id, u => u.Country);
        return (onRecord.Where(player => countries.ContainsKey(player.Key) && !purged.Contains(player.Key))
            .ToDictionary(), countries);
    }

    private async Task<OnWorldBoards> ReadWorldBoards(RecapEdition edition, Guid? userId, OnWorldBoards kept,
        CancellationToken cancellationToken)
    {
        var places = new Dictionary<MixEnum, ILookup<Guid, AccountPlacement>>();
        foreach (var mix in edition.Mixes.Where(m => m.HasOfficialBoards()))
            places[mix] = userId is { } player && kept.Places.GetValueOrDefault(mix) is { } before && before.Contains(player)
                ? before
                : (await officialBoards.GetAccountPlacements(mix, edition.From, edition.Until, NamesOnAWorldBoard, userId,
                    cancellationToken)).ToLookup(p => p.UserId);
        return new OnWorldBoards(places, userId is { } one && kept.Names.Contains(one)
            ? kept.Names
            : (await officialBoards.GetAccountsOnChartBoards(MixEnum.Phoenix2, edition.From, edition.Until, userId, cancellationToken))
            .ToLookup(name => name.UserId));
    }

    private async Task<IReadOnlyList<RecapPlayer>> ReadPlayers(RecapEdition edition,
        IReadOnlyDictionary<Guid, PlayerScores> onRecord, IReadOnlyDictionary<Guid, Name?> countries,
        Func<Guid, Guid?> firstAccountOf, OnWorldBoards onWorldBoards, Guid? userId, CancellationToken cancellationToken)
    {
        var players = onRecord.Where(p => p.Value.HasARecap).ToArray();
        var ids = players.Select(p => p.Key).ToArray();

        var lastPhoenixPlays = (await scores.GetLastDatedPlaysBefore(MixEnum.Phoenix, edition.From, userId, cancellationToken))
            .ToDictionary(p => p.UserId);
        var imports = (await scores.GetOfficialImports(MixEnum.Phoenix2, userId, cancellationToken))
            .ToLookup(i => i.UserId, i => i.StartedAt);
        var dailySteps = (await challenges.GetDailyEntries(MixEnum.Phoenix2, ids, cancellationToken))
            .ToLookup(e => e.UserId);
        var rated = (await ratings.GetStats(MixEnum.Phoenix2, ids, cancellationToken)).ToDictionary(r => r.UserId);
        var titlesHeld = await ReadTitles(userId, cancellationToken);
        var hardmodeSwitches = await users.GetUiSetting(HardmodeOptIn.SettingKey, userId, cancellationToken);
        var firstSeen = await ratingHistory.GetFirstSeen(userId, cancellationToken);
        var onPhoenix = (await ratingHistory.GetHistory(MixEnum.Phoenix,
                players.Where(player => TellsItsYearOnPhoenix(player.Value)).Select(player => player.Key), cancellationToken))
            .ToLookup(rated => rated.UserId);

        return players.Select(player => new RecapPlayer(player.Key, firstAccountOf(player.Key), player.Value,
                lastPhoenixPlays.GetValueOrDefault(player.Key),
                imports[player.Key].Order().ToArray(),
                onWorldBoards.Places.ToDictionary(mix => mix.Key,
                    mix => (IReadOnlyList<AccountPlacement>)mix.Value[player.Key].ToArray()),
                dailySteps[player.Key].ToArray(),
                rated.GetValueOrDefault(player.Key),
                countries.GetValueOrDefault(player.Key),
                !string.IsNullOrWhiteSpace(hardmodeSwitches.GetValueOrDefault(player.Key)),
                titlesHeld[player.Key].ToArray())
            {
                FirstSeen = firstSeen.TryGetValue(player.Key, out var seen) ? seen : null,
                PhoenixRatings = new RatedOnPhoenix(LastOf(onPhoenix[player.Key].Where(rated => rated.Date < edition.From)),
                    LastOf(onPhoenix[player.Key].Where(rated => edition.Covers(rated.Date)))),
                WorldBoards = onWorldBoards.Names[player.Key].Where(name => name.IsStillThere).Select(name => name.ChartId).ToHashSet(),
                WorldBoardsOfTheTime = onWorldBoards.Names[player.Key].Count()
            })
            .ToArray();
    }

    private async Task<ILookup<Guid, Name>> ReadTitles(Guid? userId, CancellationToken cancellationToken)
    {
        var thereAre = Phoenix2TitleList.BuildList().Select(title => title.Name).ToHashSet();
        var held = userId is { } player
            ? (await titles.GetCompletedTitles(MixEnum.Phoenix2, player, cancellationToken)).Where(title => thereAre.Contains(title.Title))
            : await titles.GetUsersWithTitles(MixEnum.Phoenix2, thereAre, cancellationToken);
        return held.ToLookup(title => title.UserId, title => title.Title);
    }

    private static bool TellsItsYearOnPhoenix(PlayerScores player)
    {
        return player.Mixes.GetValueOrDefault(MixEnum.Phoenix)?.Plays.Count > 0
            && !(player.Mixes.GetValueOrDefault(MixEnum.Phoenix2)?.Plays.Count >= PlayersYear.EnoughPlays);
    }

    private static Rated? LastOf(IEnumerable<PlayerRatingRecord> history)
    {
        return history.MaxBy(rated => rated.Date) is { } last
            ? new Rated(DateOnly.FromDateTime(last.Date.UtcDateTime), last.CompetitiveLevel, last.PassCount)
            : null;
    }
}
