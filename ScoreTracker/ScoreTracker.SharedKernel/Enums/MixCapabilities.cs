namespace ScoreTracker.SharedKernel.Enums;

public static class MixCapabilities
{
    private static readonly IReadOnlyList<MixEnum> MainLine = Enum.GetValues<MixEnum>()
        .Where(mix => !mix.IsBesideTheMainLine()).OrderBy(mix => mix.DisplayOrder()).ToArray();

    public static bool HasPumbility(this MixEnum mix)
    {
        return MixProfiles.For(mix).Pumbility != PumbilityRules.None;
    }

    public static bool UsesPhoenix2Pumbility(this MixEnum mix)
    {
        return MixProfiles.For(mix).Pumbility == PumbilityRules.Phoenix2;
    }

    public static bool HasRecap(this MixEnum mix)
    {
        return mix == MixEnum.Phoenix;
    }

    public static bool HasOfficialBoards(this MixEnum mix)
    {
        return MixProfiles.For(mix).Features.OfficialBoards;
    }

    public static bool HasWeeklyBoard(this MixEnum mix)
    {
        return MixProfiles.For(mix).Features.WeeklyBoard;
    }

    public static bool HasMarchOfMurlocs(this MixEnum mix)
    {
        return MixProfiles.For(mix).Features.MarchOfMurlocs;
    }

    public static bool HasPhoenixCalculators(this MixEnum mix)
    {
        return MixProfiles.For(mix).Features.PhoenixCalculators;
    }

    public static bool HasOfficialSite(this MixEnum mix)
    {
        return MixProfiles.For(mix).OfficialSite != null;
    }

    public static bool HasScoresWatcher(this MixEnum mix)
    {
        return MixProfiles.For(mix).Features.ScoresWatcher;
    }

    public static bool HasHardmode(this MixEnum mix)
    {
        return MixProfiles.For(mix).Features.Hardmode;
    }

    public static bool HasChabalaTierList(this MixEnum mix)
    {
        return MixProfiles.For(mix).Features.ChabalaTierList;
    }

    public static bool HasPhoenix1Carryover(this MixEnum mix)
    {
        return MixProfiles.For(mix).Features.Phoenix1Carryover;
    }

    public static bool HasRiseLink(this MixEnum mix)
    {
        return MixProfiles.For(mix).Features.RiseLink;
    }

    public static bool HasSeasons(this MixEnum mix)
    {
        return mix == MixEnum.Phoenix2;
    }

    public static bool HasTitles(this MixEnum mix)
    {
        return MixProfiles.For(mix).Features.Titles;
    }

    public static string GetShortName(this MixEnum mix)
    {
        return MixProfiles.For(mix).ShortName ?? mix.GetName();
    }

    public static string GetShorterName(this MixEnum mix)
    {
        return MixProfiles.For(mix).ShorterName ?? mix.GetName();
    }

    public static bool IsBesideTheMainLine(this MixEnum mix)
    {
        return MixProfiles.For(mix).IsBesideTheMainLine;
    }

    public static MixEnum? GetMixBefore(this MixEnum mix)
    {
        return MainLine.Cast<MixEnum?>()
            .LastOrDefault(other => other!.Value.DisplayOrder() < mix.DisplayOrder());
    }

    public static MixEnum? GetMixAfter(this MixEnum mix)
    {
        return MainLine.Cast<MixEnum?>().FirstOrDefault(other => other!.Value.DisplayOrder() > mix.DisplayOrder());
    }

    public static MixEnum GetMixToCompareWith(this MixEnum mix)
    {
        return (mix.GetMixBefore() ?? mix.GetMixAfter())!.Value;
    }

    public static bool HasTheOldScale(this MixEnum mix)
    {
        return MixProfiles.For(mix).HasTheOldScale;
    }
}
