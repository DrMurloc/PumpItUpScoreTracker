using ScoreTracker.Domain.Models;
using ScoreTracker.PlayerProgress.Contracts.Recap;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.PlayerProgress.Domain.Recap;

internal static class RecapBadges
{
    public static RecapBadge? CollectionBadge(int earnedTitles, int totalTitles)
    {
        if (totalTitles <= 0) return null;
        var share = earnedTitles / (double)totalTitles;
        if (share > .95) return RecapBadge.LeaveSomeTitlesForTheRestOfUs;
        if (share > .90) return RecapBadge.TitleMaster;
        if (share > .75) return RecapBadge.TitleCollector;
        if (share > .50) return RecapBadge.TitleHunter;
        return null;
    }

    public static int CountFoldersOver90(IEnumerable<RecapFolder> folders)
    {
        return folders.Count(f =>
            f.Size > 0 &&
            (f.Type == ChartType.Single || f.Type == ChartType.Double) &&
            f.Passed >= .9 * f.Size);
    }

    public static RecapBadge? CompletionistBadge(int foldersOver90)
    {
        if (foldersOver90 >= 40) return RecapBadge.YouKnowPumpItUpDoesntDoLamps;
        if (foldersOver90 >= 30) return RecapBadge.CompletionistUltra;
        if (foldersOver90 >= 20) return RecapBadge.CompletionistSupreme;
        if (foldersOver90 >= 10) return RecapBadge.CompletionistPlus;
        if (foldersOver90 >= 5) return RecapBadge.Completionist;
        return null;
    }

    public static RecapBadge? CoOpBadge(int totalX2Charts, int passedX2Charts)
    {
        if (totalX2Charts <= 0) return null;
        if (passedX2Charts >= totalX2Charts) return RecapBadge.IHopeYouHeldHandsOnCanonD;
        var share = passedX2Charts / (double)totalX2Charts;
        if (share > .90) return RecapBadge.FriendshipIsMagic;
        if (share > .75) return RecapBadge.ClearlyHasFriends;
        if (share > .50) return RecapBadge.Socialite;
        return null;
    }

    public static bool IsBanYaArtist(Name? artist)
    {
        if (artist is null) return false;
        var text = artist.Value.ToString();
        return text.Contains("banya", StringComparison.OrdinalIgnoreCase) ||
               text.Contains("yahpp", StringComparison.OrdinalIgnoreCase);
    }

    public static RecapBadge? BanYaBadge(int totalBanYaCharts, int passedBanYaCharts)
    {
        if (totalBanYaCharts <= 0) return null;
        return passedBanYaCharts / (double)totalBanYaCharts > .5 ? RecapBadge.BanYaLover : null;
    }

    public static bool EarnsBigFeet(RecordedPhoenixScore? uhHeungSingles22, MixEnum mix)
    {
        return uhHeungSingles22 is { IsBroken: false, Score: not null } &&
               (int)uhHeungSingles22.Score.Value >= (int)PhoenixLetterGrade.SSSPlus.GetMinimumScoreFor(mix);
    }

    public static bool EarnsGrandMashter(IEnumerable<RecordedPhoenixScore> singles24PlusRecords,
        int totalSingles24PlusCharts, MixEnum mix)
    {
        if (totalSingles24PlusCharts <= 0) return false;
        var mashCap = (int)PhoenixLetterGrade.AAPlus.GetMaximumScoreFor(mix);
        var mashPasses = singles24PlusRecords.Count(r =>
            r is { IsBroken: false, Score: not null } && (int)r.Score.Value <= mashCap);
        return mashPasses > .75 * totalSingles24PlusCharts;
    }

    public static bool EarnsNowYouCanPlayTheGame(IEnumerable<DifficultyLevel> passedDoublesLevels)
    {
        return passedDoublesLevels.Any(level => (int)level >= 28);
    }

    public static bool EarnsDove(string? gameTag)
    {
        return gameTag == "DULKI #2827";
    }

    public static SnowflakeTitle? Snowflake(IEnumerable<Name> earnedTitles,
        IReadOnlyDictionary<Name, int> holdersByTitle, int titledUserCount)
    {
        var rarest = RarestTitles(earnedTitles, holdersByTitle, titledUserCount, 1);
        return rarest.Count > 0 && rarest[0].HolderShare < .01 ? rarest[0] : null;
    }

    public static IReadOnlyList<SnowflakeTitle> RarestTitles(IEnumerable<Name> earnedTitles,
        IReadOnlyDictionary<Name, int> holdersByTitle, int titledUserCount, int count)
    {
        if (titledUserCount <= 0) return Array.Empty<SnowflakeTitle>();
        return earnedTitles
            .Where(holdersByTitle.ContainsKey)
            .Select(title => new SnowflakeTitle(title, holdersByTitle[title] / (double)titledUserCount))
            .OrderBy(s => s.HolderShare)
            .ThenBy(s => s.Title.ToString(), StringComparer.OrdinalIgnoreCase)
            .Take(count)
            .ToArray();
    }

    public static IReadOnlyDictionary<PhoenixPlate, int> PlateCabinet(IEnumerable<RecordedPhoenixScore> records)
    {
        return records
            .Where(r => r is { IsBroken: false, Plate: not null })
            .GroupBy(r => r.Plate!.Value)
            .ToDictionary(g => g.Key, g => g.Count());
    }
}
