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
        var chartsOn = new Dictionary<MixEnum, IReadOnlyDictionary<Guid, Chart>>();
        foreach (var mix in edition.Mixes)
            chartsOn[mix] = (await charts.GetCharts(mix, cancellationToken: cancellationToken))
                .ToDictionary(c => c.Id);

        var (onRecord, countries) = await ReadScores(edition, chartsOn, cancellationToken);
        var secondAccounts = SecondAccounts.Among(onRecord);
        return new Everybody(edition,
            await ReadPlayers(edition, onRecord, countries, secondAccounts, cancellationToken),
            chartsOn,
            edition.Mixes.ToDictionary(mix => mix, mix => new BestPasses(onRecord
                .Where(p => !secondAccounts.ContainsKey(p.Key))
                .Select(p => p.Value.Mixes.GetValueOrDefault(mix)).OfType<PlayerOnMix>())),
            await communities.GetPlayerMadeCommunities(cancellationToken: cancellationToken),
            await officialBoards.GetAveragePopularity(MixEnum.Phoenix2, cancellationToken),
            (await hardmode.GetQualifyingCharts(MixEnum.Phoenix2, cancellationToken)).Select(c => c.ChartId).ToHashSet(),
            (await challenges.GetWeeklyCharts(MixEnum.Phoenix2, cancellationToken)).ToHashSet(),
            await skills.GetBracketShares(cancellationToken));
    }

    private async Task<(IReadOnlyDictionary<Guid, PlayerScores> Scores, IReadOnlyDictionary<Guid, Name?> Countries)>
        ReadScores(RecapEdition edition, IReadOnlyDictionary<MixEnum, IReadOnlyDictionary<Guid, Chart>> chartsOn,
            CancellationToken cancellationToken)
    {
        var book = new ScoreBook(edition, chartsOn);
        await foreach (var play in scores.GetPlays(edition.Mixes, edition.From, edition.Until,
                           cancellationToken: cancellationToken))
            book.Add(play);
        await foreach (var record in scores.GetRecords(cancellationToken: cancellationToken))
            book.Add(record);
        await foreach (var pass in scores.GetPassesBefore(MixEnum.Phoenix, edition.From,
                           cancellationToken: cancellationToken))
            book.Add(pass);

        var onRecord = book.Read();
        var countries = (await users.GetUsers(onRecord.Keys.ToArray(), cancellationToken))
            .ToDictionary(u => u.Id, u => u.Country);
        return (onRecord.Where(player => countries.ContainsKey(player.Key) && !purged.Contains(player.Key))
            .ToDictionary(), countries);
    }

    private async Task<IReadOnlyList<RecapPlayer>> ReadPlayers(RecapEdition edition,
        IReadOnlyDictionary<Guid, PlayerScores> onRecord, IReadOnlyDictionary<Guid, Name?> countries,
        IReadOnlyDictionary<Guid, Guid> secondAccounts, CancellationToken cancellationToken)
    {
        var players = onRecord.Where(p => p.Value.HasARecap).ToArray();
        var ids = players.Select(p => p.Key).ToArray();

        var lastPhoenixPlays = (await scores.GetLastDatedPlaysBefore(MixEnum.Phoenix, edition.From,
            cancellationToken: cancellationToken)).ToDictionary(p => p.UserId);
        var imports = (await scores.GetOfficialImports(MixEnum.Phoenix2, cancellationToken: cancellationToken))
            .ToLookup(i => i.UserId, i => i.StartedAt);
        var dailySteps = (await challenges.GetDailyEntries(MixEnum.Phoenix2, ids, cancellationToken))
            .ToLookup(e => e.UserId);
        var rated = (await ratings.GetEveryonesStats(MixEnum.Phoenix2, cancellationToken))
            .ToDictionary(r => r.Ratings.UserId, r => r.Ratings);
        var titlesHeld = (await titles.GetUsersWithTitles(MixEnum.Phoenix2,
                Phoenix2TitleList.BuildList().Select(title => title.Name), cancellationToken))
            .ToLookup(held => held.UserId, held => held.Title);
        var hardmodeSwitches = await users.GetUiSetting(HardmodeOptIn.SettingKey, cancellationToken: cancellationToken);
        var worldPlaces = new Dictionary<MixEnum, ILookup<Guid, AccountPlacement>>();
        foreach (var mix in edition.Mixes.Where(m => m.HasOfficialBoards()))
            worldPlaces[mix] = (await officialBoards.GetAccountPlacements(mix, edition.From, edition.Until,
                NamesOnAWorldBoard, cancellationToken: cancellationToken)).ToLookup(p => p.UserId);

        var onWorldBoards = (await officialBoards.GetAccountsOnChartBoards(MixEnum.Phoenix2, edition.From, edition.Until,
            cancellationToken)).ToLookup(tag => tag.UserId);
        var firstSeen = await ratingHistory.GetFirstSeen(null, cancellationToken);
        var onPhoenix = (await ratingHistory.GetHistory(MixEnum.Phoenix,
                players.Where(player => TellsItsYearOnPhoenix(player.Value)).Select(player => player.Key), cancellationToken))
            .ToLookup(rated => rated.UserId);

        return players.Select(player => new RecapPlayer(player.Key,
                secondAccounts.TryGetValue(player.Key, out var first) ? first : null, player.Value,
                lastPhoenixPlays.GetValueOrDefault(player.Key),
                imports[player.Key].Order().ToArray(),
                worldPlaces.ToDictionary(mix => mix.Key,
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
                WorldBoards = onWorldBoards[player.Key].Where(board => board.IsStillThere).Select(board => board.ChartId).ToHashSet(),
                WorldBoardsOfTheTime = onWorldBoards[player.Key].Count()
            })
            .ToArray();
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
