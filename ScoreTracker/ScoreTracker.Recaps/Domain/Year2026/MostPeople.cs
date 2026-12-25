using ScoreTracker.Recaps.Contracts;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal sealed class MostPeople(IReadOnlyCollection<IReadOnlyDictionary<Badge2026, Share>> people)
{
    private const int EnoughToCompare = 30;

    public static readonly IReadOnlyDictionary<Badge2026, Func<PlayersYear, Share>> Compared =
        new Dictionary<Badge2026, Func<PlayersYear, Share>>
        {
            [Badge2026.NewSongSmell] = WhatTheyPick.NewSongs,
            [Badge2026.BanYaRaisedYouRight] = WhatTheyPick.SongsFromBeforeFiesta,
            [Badge2026.WillDanceForTitles] = WhatTheyPick.TitleCharts,
            [Badge2026.MainDancer] = WhatTheyPick.KPop,
            [Badge2026.PlacesToBe] = WhatTheyPick.ShortCuts,
            [Badge2026.AreWeThereYet] = WhatTheyPick.LongSongs,
            [Badge2026.BeforeItWasCool] = WhatTheyPick.ChartsTheWorldPlaysLeast,
            [Badge2026.EasyModeIsRightThere] = WhatTheyPick.HardmodeCharts,
            [Badge2026.BestTwoOutOfThree] = WhatTheyPlayNext.SameChartAfterALostRun,
            [Badge2026.ThatOneDidntCount] = WhatTheyPlayNext.SameChartAfterAPass
        };

    private readonly IReadOnlyDictionary<Badge2026, double> _inTheMiddle = Compared.Keys.ToDictionary(badge => badge,
        badge => people.Select(person => person[badge]).Where(share => share.All >= EnoughToCompare)
            .Select(share => share.Value).ToArray() is { Length: > 0 } shares
            ? Middle.Of(shares)
            : 0);

    public double On(Badge2026 badge)
    {
        return _inTheMiddle[badge];
    }

    public static IReadOnlyDictionary<Badge2026, Share> SharesOf(PlayersYear year)
    {
        return Compared.ToDictionary(badge => badge.Key, badge => badge.Value(year));
    }
}
