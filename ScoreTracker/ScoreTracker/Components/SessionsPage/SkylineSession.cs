using ScoreTracker.ScoreLedger.Contracts;

namespace ScoreTracker.Web.Components.SessionsPage;

public sealed record SkylineSession(int At, int? Number, SessionHistory.Session Told)
{
    private static readonly TimeSpan BetweenEvenings = TimeSpan.FromHours(6);

    public Guid? Id => Told.Group.SessionId;

    public IReadOnlyList<Guid> StoredIds => Told.Group.SessionIds;

    public int New { get; } = Told.Group.Rows.Count(play => play.Classification == ScoreEventClassification.NewPass);

    public int Better { get; } = Told.Group.Rows.Count(play => play.Classification == ScoreEventClassification.Upscore);

    public int Plays => Told.Group.Rows.Count;

    public int PassedSoFar { get; init; }

    public IReadOnlyList<Evening> Evenings { get; } = EveningsOf(Told.Group.Rows.Select(play => play.OccurredAt).Order());

    private static List<Evening> EveningsOf(IEnumerable<DateTimeOffset> moments)
    {
        var evenings = new List<Evening>();
        foreach (var moment in moments)
            if (evenings.Count > 0 && moment - evenings[^1].End <= BetweenEvenings) evenings[^1] = evenings[^1] with { End = moment };
            else evenings.Add(new Evening(moment, moment));
        return evenings;
    }
}

public sealed record Evening(DateTimeOffset Start, DateTimeOffset End)
{
    public DateOnly FirstDay => DayOf(Start);

    public DateOnly LastDay => DayOf(End);

    private static DateOnly DayOf(DateTimeOffset moment) => DateOnly.FromDateTime(moment.ToLocalTime().DateTime);
}
