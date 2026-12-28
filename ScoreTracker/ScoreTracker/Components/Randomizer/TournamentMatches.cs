using ScoreTracker.Randomizer.Contracts;

namespace ScoreTracker.Web.Components.Randomizer;

public sealed record LastMark(Guid ChartId, DrawCardState Is);

public sealed class TournamentMatches
{
    private static readonly TimeSpan IsNewFor = TimeSpan.FromMinutes(3);
    private static readonly TimeSpan IsQuietAfter = TimeSpan.FromHours(1);

    private readonly Dictionary<Guid, DrawDto> _all = [];
    private readonly Dictionary<Guid, LastMark> _marks = [];

    public DateTimeOffset Now { get; set; }

    public IReadOnlyCollection<DrawDto> All => _all.Values;

    public IEnumerable<string?> Names => _all.Values.Select(match => match.Name);

    public IReadOnlyList<DrawDto> Active => _all.Values.Where(IsOn).OrderBy(match => Now - match.UpdatedAt >= IsQuietAfter)
        .ThenByDescending(match => match.CreatedAt).ToArray();

    public IReadOnlyList<DrawDto> Done => _all.Values.Where(match => !IsOn(match)).OrderByDescending(match => match.EndedAt(Now)).ToArray();

    public DrawDto? Find(Guid? slug) => slug is { } id ? _all.GetValueOrDefault(id) : null;

    public bool IsOn(DrawDto match) => match.EndedAt(Now) == null;

    public bool IsNew(DrawDto match) => IsOn(match) && Now - match.UpdatedAt < IsNewFor;

    public LastMark? LastMarkOf(DrawDto match) => IsNew(match) ? _marks.GetValueOrDefault(match.Slug) : null;

    public void Take(DrawDto match)
    {
        if (_all.TryGetValue(match.Slug, out var before)) SeeWhatChanged(before, match);
        _all[match.Slug] = match;
    }

    public void Remove(Guid slug)
    {
        _all.Remove(slug);
        _marks.Remove(slug);
    }

    private void SeeWhatChanged(DrawDto before, DrawDto match)
    {
        var were = before.Cards.ToDictionary(card => card.PullId, card => card.State);
        var marked = match.Cards.Where(card => card.State is DrawCardState.Protected or DrawCardState.Vetoed &&
            were.TryGetValue(card.PullId, out var was) && was != card.State && was != DrawCardState.Cleared).MaxBy(card => card.Order);
        if (marked != null) _marks[match.Slug] = new LastMark(marked.ChartId, marked.State);
        else if (before.EndedAt(Now) != match.EndedAt(Now) || !LiesOf(before).SequenceEqual(LiesOf(match))) _marks.Remove(match.Slug);
    }

    private static IEnumerable<(Guid, int, DrawCardState)> LiesOf(DrawDto match) => match.Cards.Select(card => (card.PullId, card.Order, card.State));
}
