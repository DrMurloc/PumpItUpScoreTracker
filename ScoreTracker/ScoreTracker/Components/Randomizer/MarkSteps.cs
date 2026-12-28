using System.Collections.Immutable;
using ScoreTracker.Randomizer.Contracts;

namespace ScoreTracker.Web.Components.Randomizer;

public sealed class MarkSteps
{
    private readonly List<Step> _past = [];

    private ImmutableDictionary<Guid, DrawCardState> _under = ImmutableDictionary<Guid, DrawCardState>.Empty;

    public DrawCardState Mode { get; set; } = DrawCardState.Protected;

    public IReadOnlyDictionary<Guid, DrawCardState> Press(MatchCard card)
    {
        if (card.State != Mode) return Take([(card, Mode)], card.State == DrawCardState.None ? _under.Remove(card.Id) : _under.SetItem(card.Id, card.State));
        var under = _under.GetValueOrDefault(card.Id);
        return Take([(card, under == Mode ? DrawCardState.None : under)], _under.Remove(card.Id));
    }

    public IReadOnlyDictionary<Guid, DrawCardState> Clear(IEnumerable<MatchCard> cards)
    {
        return Take(cards.Where(card => card.State == DrawCardState.Vetoed).Select(card => (card, DrawCardState.Cleared)), _under);
    }

    public IReadOnlyDictionary<Guid, DrawCardState> Restore(MatchCard card)
    {
        return Take([(card, _under.GetValueOrDefault(card.Id))], _under.Remove(card.Id));
    }

    public bool CanGoBack(IReadOnlyCollection<MatchCard> cards)
    {
        return _past.Any(step => step.Back(cards).Count > 0);
    }

    public IReadOnlyDictionary<Guid, DrawCardState> GoBack(IReadOnlyCollection<MatchCard> cards)
    {
        while (_past.Count > 0)
        {
            var step = _past[^1];
            _past.RemoveAt(_past.Count - 1);
            _under = step.Under;
            if (step.Back(cards) is { Count: > 0 } marks) return marks;
        }

        return new Dictionary<Guid, DrawCardState>();
    }

    private IReadOnlyDictionary<Guid, DrawCardState> Take(IEnumerable<(MatchCard Card, DrawCardState Is)> marks, ImmutableDictionary<Guid, DrawCardState> under)
    {
        var step = new Step(marks.ToDictionary(mark => mark.Card.Id, mark => (mark.Card.State, mark.Is)), _under);
        _past.Add(step);
        _under = under;
        return step.Cards.ToDictionary(card => card.Key, card => card.Value.Is);
    }

    private sealed record Step(IReadOnlyDictionary<Guid, (DrawCardState Was, DrawCardState Is)> Cards, ImmutableDictionary<Guid, DrawCardState> Under)
    {
        public IReadOnlyDictionary<Guid, DrawCardState> Back(IEnumerable<MatchCard> cards)
        {
            return cards.Where(card => Cards.TryGetValue(card.Id, out var mark) && mark.Is == card.State).ToDictionary(card => card.Id, card => Cards[card.Id].Was);
        }
    }
}
