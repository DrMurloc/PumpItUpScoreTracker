using System.Collections.Immutable;
using ScoreTracker.Randomizer.Contracts;

namespace ScoreTracker.Web.Components.Randomizer;

public sealed record OwnMatch(string? Name = null, string? WhosPlaying = null)
{
    public ImmutableDictionary<Guid, DrawCardState> Marks { get; init; } = ImmutableDictionary<Guid, DrawCardState>.Empty;

    public MarkSteps Steps { get; } = new();

    public static OwnMatch? Of(DrawDto draw)
    {
        var marks = draw.Cards.Where(card => card.State != DrawCardState.None).ToImmutableDictionary(card => card.PullId, card => card.State);
        return draw is { Name: null, WhosPlaying: null } && marks.IsEmpty ? null : new OwnMatch(draw.Name, draw.WhosPlaying) { Marks = marks };
    }

    public OwnMatch With(IReadOnlyDictionary<Guid, DrawCardState> marks)
    {
        return this with { Marks = Marks.SetItems(marks) };
    }
}
