namespace ScoreTracker.Recaps.Contracts;

public sealed record RecapSummary(bool IsSecondAccount)
{
    private static readonly IReadOnlyList<Achievement2026> WorthAskingAboutFirst = new[]
    {
        Achievement2026.AnyDayNow, Achievement2026.TenNotesFromHome, Achievement2026.RoundEleven,
        Achievement2026.TheLongWayToAMillion, Achievement2026.FirstThroughTheWall,
        Achievement2026.TechnicallyNumberOneInTheWorld, Achievement2026.WhatsEveryoneComplainingAbout,
        Achievement2026.NoArrowLeftBehind, Achievement2026.IllBeBack, Achievement2026.OkayNowICanGoHome,
        Achievement2026.AndStayDown, Achievement2026.TacoCat, Achievement2026.ACoolMillion,
        Achievement2026.OneSingleGreat, Achievement2026.TheWholeSongAndDance
    };

    public int Rules { get; init; }

    public PlayerType2026? Type { get; init; }

    public Badge2026? BehindTheType { get; init; }

    public KindOfYear2026? Year { get; init; }

    public IReadOnlyList<Badge2026> Badges { get; init; } = Array.Empty<Badge2026>();

    public IReadOnlyDictionary<Achievement2026, Achieved> Achievements { get; init; } =
        new Dictionary<Achievement2026, Achieved>();

    public IReadOnlyList<Proof> WhatNumbersDontTell { get; init; } = Array.Empty<Proof>();

    public RecapSummary ForSomebodyWhoMayRead(IReadOnlyCollection<Guid> communities)
    {
        return this with
        {
            Achievements = Achievements.Where(achieved => achieved.Value.InCommunities is not { } some || some.Any(communities.Contains))
                .ToDictionary(achieved => achieved.Key, achieved => achieved.Value.ForSomebodyWhoMayRead(communities))
        };
    }

    public IEnumerable<Story> Stories()
    {
        return WorthAskingAboutFirst.Where(Achievements.ContainsKey)
            .Select(achievement => (Achievement: achievement, What: Achievements[achievement]))
            .Where(told => told.What.ChartId != null)
            .Select(told => new Story(told.Achievement, told.What.ChartId!.Value, told.What));
    }
}

[ExcludeFromCodeCoverage]
public sealed record Story(Achievement2026 Achievement, Guid ChartId, Achieved What);
