using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ScoreLedger.Domain;

internal static class SessionFold
{
    public static readonly TimeSpan QuietGap = TimeSpan.FromHours(8);

    public static IReadOnlyList<FoldedSession> Fold(IEnumerable<StoredSessionKey> keys)
    {
        var sessions = new List<FoldedSession>();
        foreach (var mix in keys.GroupBy(k => k.Mix))
        {
            sessions.AddRange(mix.Where(k => k.Imported == null).Select(k => Close(mix.Key, new[] { k })));

            var open = new List<StoredSessionKey>();
            var openEnd = DateTimeOffset.MinValue;
            foreach (var key in mix.Where(k => k.Imported != null)
                         .OrderBy(k => k.Imported!.StartedAt)
                         .ThenBy(k => k.Imported!.LastActivityAt))
            {
                var imported = key.Imported!;
                if (open.Count > 0 && imported.StartedAt - openEnd > QuietGap)
                {
                    sessions.Add(Close(mix.Key, open));
                    open = new List<StoredSessionKey>();
                }

                openEnd = open.Count == 0 || imported.LastActivityAt > openEnd ? imported.LastActivityAt : openEnd;
                open.Add(key);
            }

            if (open.Count > 0) sessions.Add(Close(mix.Key, open));
        }

        return sessions;
    }

    private static FoldedSession Close(MixEnum mix, IReadOnlyList<StoredSessionKey> members)
    {
        var stored = members.Where(m => m.SessionId != null).ToArray();
        var newest = stored
            .OrderBy(m => m.Imported?.LastActivityAt)
            .ThenBy(m => m.Imported?.StartedAt)
            .ThenBy(m => m.LastPlay)
            .ThenBy(m => m.SessionId)
            .LastOrDefault();
        return new FoldedSession(mix,
            members.Min(m => m.FirstPlay),
            members.Max(m => m.LastPlay),
            newest?.SessionId,
            stored.Select(m => m.SessionId!.Value).ToArray(),
            members.Where(m => m.Day != null).Select(m => m.Day!.Value).ToArray());
    }
}

internal sealed record ImportWindow(DateTimeOffset StartedAt, DateTimeOffset LastActivityAt);

internal sealed record StoredSessionKey(Guid? SessionId, DateOnly? Day, MixEnum Mix, DateTimeOffset FirstPlay,
    DateTimeOffset LastPlay, ImportWindow? Imported = null);

internal sealed record FoldedSession(
    MixEnum Mix,
    DateTimeOffset Start,
    DateTimeOffset End,
    Guid? SessionId,
    IReadOnlyList<Guid> SessionIds,
    IReadOnlyList<DateOnly> Days)
{
    public DateOnly? Day => SessionId == null && Days.Count > 0 ? Days.Max() : null;
}
