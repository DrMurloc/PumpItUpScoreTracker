using Microsoft.Extensions.Localization;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.Accessors;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Services.Navigation;

namespace ScoreTracker.Web.Services.Search;

public sealed class SearchDestinationsBuilder(IStringLocalizer<App> l, MixEnum mix, string language)
{
    private const string Level = "{0}";

    private bool IsEnglish => language == SupportedCultures.Default;

    public SearchDestinations Build(IEnumerable<Destination> offered, bool isSignedIn, IEnumerable<Chart> charts,
        IEnumerable<string> communities)
    {
        return new SearchDestinations(language,
            offered.Select(d => PageOf(d, isSignedIn)).ToArray(),
            mix.UsesLegacyScoring()
                ? Array.Empty<SearchFolders>()
                : charts.GroupBy(c => c.Type.Category()).OrderBy(side => side.Key).Select(FoldersOf).ToArray(),
            InBoth(() => l["Search words: tierlist"]),
            Enum.GetValues<MixEnum>().Where(m => m.IsPrimary() && m != mix).OrderByDescending(m => m.DisplayOrder())
                .Select(m => new SearchMix(m.ToString(), m.GetName(), InBoth(() => WordsFor(m)))).ToArray(),
            communities.Order(StringComparer.OrdinalIgnoreCase).ToArray());
    }

    public SearchPage PageOf(Destination destination, bool isSignedIn)
    {
        var own = Own(() => destination.Texts(l, mix));
        var english = English(() => destination.Texts(l, mix));
        var oldNames = new[] { own.OldLabel, english.OldLabel }.OfType<string>().Distinct().ToArray();
        return new SearchPage(destination.Id, destination.Address, destination.Icon, own.Label, own.Line,
            Words(own.SearchWords), Own(() => ParentOf(destination) ?? GroupOf(destination.Group)),
            English(() => SectionOf(destination.Section) ?? ParentOf(destination)), destination.MenuOrder != null,
            destination.NeedsAccount && !isSignedIn,
            IsEnglish ? null : new SearchTexts(english.Label, english.Line, Words(english.SearchWords)),
            oldNames.Length == 0 ? null : oldNames);
    }

    private SearchFolders FoldersOf(IGrouping<ChartTypeCategory, Chart> side)
    {
        var usual = Own(() => NameOf(side.Key));
        var name = side.Key.TypeOn(mix) == side.Key.HeadType()
            ? usual
            : Own(() => $"{FolderLabels.For(l, side.Key, mix)} {Level}");
        var words = IsEnglish ? Array.Empty<string>() : Words(Own(() => WordsFor(side.Key)));
        return new SearchFolders(SearchFolders.LetterOf(side.Key), $"/TierLists/{side.Key}/{Level}",
            side.Select(c => (int)c.Level).Distinct().Order().ToArray(), name,
            name == usual ? words : words.Append(usual.Replace(Level, "").Trim()).ToArray(),
            new SearchTexts(English(() => NameOf(side.Key)), null, Words(English(() => WordsFor(side.Key)))));
    }

    private string? ParentOf(Destination destination)
    {
        return destination switch
        {
            { Section: DestinationSection.PiuScoresLeaderboards } => l["PIU Scores"],
            { Section: DestinationSection.OfficialLeaderboards } => l["Leaderboards: Official"],
            { Section: DestinationSection.YourData } => l["Your Data"],
            { Under: { } parent } => Destinations.All.Single(d => d.Id == parent).Texts(l, mix).Label,
            _ => null
        };
    }

    private static string? SectionOf(DestinationSection? section)
    {
        return section switch
        {
            DestinationSection.PiuScoresLeaderboards => "PIU Scores Leaderboards",
            DestinationSection.OfficialLeaderboards => "Official Leaderboards",
            _ => null
        };
    }

    private string? GroupOf(DestinationGroup group)
    {
        return group switch
        {
            DestinationGroup.SongsAndCharts => l["Songs & Charts"],
            DestinationGroup.Calculators => l["Calculators"],
            DestinationGroup.MyProgress => l["My Progress"],
            DestinationGroup.Compete => l["Compete"],
            DestinationGroup.Leaderboards => l["Leaderboards"],
            DestinationGroup.Community => l["Menu: Community"],
            DestinationGroup.Account => l["Account"],
            _ => null
        };
    }

    private string NameOf(ChartTypeCategory side)
    {
        return side switch
        {
            ChartTypeCategory.Single => l["Singles {0}", Level],
            ChartTypeCategory.Double => l["Doubles {0}", Level],
            _ => l["CO-OP {0}", Level]
        };
    }

    private string WordsFor(ChartTypeCategory side)
    {
        return side switch
        {
            ChartTypeCategory.Single => l["Search words: singles"],
            ChartTypeCategory.Double => l["Search words: doubles"],
            _ => l["Search words: coop"]
        };
    }

    private string WordsFor(MixEnum other)
    {
        return other switch
        {
            MixEnum.Phoenix2 => l["Search words: phoenix2"],
            MixEnum.Phoenix => l["Search words: phoenix"],
            MixEnum.XX => l["Search words: xx"],
            MixEnum.Rise => l["Search words: rise"],
            MixEnum.RiseArcade => l["Search words: risearcade"],
            _ => string.Empty
        };
    }

    private string[] InBoth(Func<string> words)
    {
        return Words(English(words)).Union(Words(Own(words))).ToArray();
    }

    private T Own<T>(Func<T> read)
    {
        return ResxLocalizedTextAccessor.WithCulture(language, read);
    }

    private static T English<T>(Func<T> read)
    {
        return ResxLocalizedTextAccessor.WithCulture(SupportedCultures.Default, read);
    }

    private static string[] Words(string words)
    {
        return words.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }
}
