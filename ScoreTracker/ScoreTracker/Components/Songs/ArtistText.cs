using Microsoft.Extensions.Localization;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.Services;

namespace ScoreTracker.Web.Components.Songs;

public sealed class SongArtistText(IStringLocalizer<App> L, SongArtistPage page, MixEnum mix)
{
    private const int TheFirstOnes = 12;
    private const int FewSongsOfAMix = 3;

    public bool HasManySongs => page.Songs > 7;

    public string Title => L["{0}: {1} songs and every chart", page.Name, page.Songs.ToString("N0")];

    public string Description
    {
        get
        {
            var (first, last) = (page.Came[0], page.Came[^1]);
            return L["{0} From {1} on {2} ({3}) to {4} on {5} ({6}).", Sentence, first.Songs[0].Song.Name, first.Mix.GetName(), YearOf(first.Mix), last.Songs[^1].Song.Name, last.Mix.GetName(), YearOf(last.Mix)];
        }
    }

    public string Sentence => SongText.OneAfterTheOther(HowManyHaveMore, WhatCameWithTheMostOfThem, page.AlwaysWith is { } other ? L["Always together with {0}.", other] : null, WhatTheMixHas);

    public string YearOf(MixEnum on)
    {
        return page.Known.Years.GetValueOrDefault(on)?.ToString() ?? "";
    }

    private string? HowManyHaveMore => page.HaveMadeMore switch
    {
        0 => L["Nobody has more songs in the catalog."],
        1 => L["Only {0} name has more songs in the catalog.", 1],
        < TheFirstOnes => L["Only {0} names have more songs in the catalog.", page.HaveMadeMore],
        _ => null
    };

    private string? WhatCameWithTheMostOfThem
    {
        get
        {
            var most = page.Came.MaxBy(came => came.Songs.Count)!;
            return HasManySongs && most.Songs.Count > FewSongsOfAMix ? L["{0} of them came with {1} in {2}.", most.Songs.Count, most.Mix.GetName(), YearOf(most.Mix)] : null;
        }
    }

    private string WhatTheMixHas => page.SongsOnTheMix switch
    {
        0 => L["None is on {0}. The last was on {1}.", mix.GetName(), page.LastOn.GetName()],
        var all when all == page.Songs => all == 2 ? L["Both are on {0}.", mix.GetName()] : L["All of them are on {0}.", mix.GetName()],
        1 => L["{0} of {1} is on {2}.", 1, page.Songs, mix.GetName()],
        var some => L["{0} of {1} are on {2}.", some, page.Songs, mix.GetName()]
    };
}

public sealed class StepArtistText(IStringLocalizer<App> L, StepArtistPage page)
{
    private const int TheFirstOnes = 6;

    public string Title => L["{0}, step artist: {1} charts", page.Name, page.Charts.ToString("N0")];

    public string Description => page.Hardest.Type == ChartType.CoOp ? Sentence : L["{0} The hardest is {1}.", Sentence, $"{page.Hardest.Song.Name} {page.Hardest.DifficultyDisplay}"];

    public string Sentence => (WhatTheyAskForMost ?? HowManyHaveMore) == null
        ? L[page.Songs == 1 ? "{0} charts of {1} song." : "{0} charts of {1} songs.", page.Charts.ToString("N0"), page.Songs.ToString("N0")]
        : SongText.OneAfterTheOther(WhatTheyAskForMost, HowManyHaveMore);

    public static int In100(double share)
    {
        return (int)Math.Round(share * 100, MidpointRounding.AwayFromZero);
    }

    private string? WhatTheyAskForMost => page.Skills.FirstOrDefault(skill => !skill.IsLess) is { } most
        ? L["{0} in {1} of 100 charts, where everybody together has them in {2}.", L[most.Badge.DisplayName], In100(most.Share), In100(most.Everybodys)]
        : null;

    private string? HowManyHaveMore => page.HaveMadeMore switch
    {
        0 => L["Nobody has more charts."],
        1 => L["Only {0} name has more charts.", 1],
        < TheFirstOnes => L["Only {0} names have more charts.", page.HaveMadeMore],
        _ => null
    };
}
