using System.Collections.Immutable;
using ScoreTracker.Randomizer.Contracts;

namespace ScoreTracker.Web.Components.Randomizer;

public sealed record LyingDraw(OpenDraw Draw, NextDeal Next, int OnBoard, int Deal)
{
    private ImmutableDictionary<int, (DrawBucket Bucket, int Cards)> _dealt =
        ImmutableDictionary<int, (DrawBucket, int)>.Empty;

    public int Whole { get; init; }

    public ImmutableHashSet<int> Suggested { get; init; } = [];

    public ImmutableDictionary<int, string> Written { get; init; } = ImmutableDictionary<int, string>.Empty;

    public ImmutableHashSet<int> Unfinished { get; init; } = [];

    public DrawBucket Board => Draw.Plan.Find(OnBoard) ?? Draw.Plan.Buckets[0];

    public bool IsSettled => Next.IsTheWholeDraw && Next.Buckets.All(bucket => bucket.StepsBack.Count == 0);

    public int? Stuck => Draw.Plan.Buckets.Select(bucket => (int?)bucket.Number)
        .FirstOrDefault(number => Unfinished.Contains(number!.Value) || NextOf(number.Value).Mistake != null);

    public NextOfBucket NextOf(int bucket)
    {
        return Next.Buckets.First(next => next.Bucket == bucket);
    }

    public string TextOf(DrawBucket bucket)
    {
        return Written.GetValueOrDefault(bucket.Number) ?? bucket.Filter;
    }

    public LyingDraw With(OpenDraw draw, NextDeal next)
    {
        var dealt = draw.Plan.Buckets.Zip(next.Buckets)
            .Where(one => one.Second is { Mistake: null, StepsBack.Count: 0 } && (next.IsTheWholeDraw || one.Second.Comes == 0))
            .Aggregate(_dealt, (all, one) => all.SetItem(one.First.Number, (one.First, CardsOf(draw, one.First))));
        return this with { Draw = draw with { FaceDown = next.FaceDown }, Next = next, _dealt = dealt };
    }

    public LyingDraw Writing(int bucket, string? text, bool isUnfinished = false)
    {
        return this with
        {
            Written = text == null ? Written.Remove(bucket) : Written.SetItem(bucket, text),
            Unfinished = isUnfinished ? Unfinished.Add(bucket) : Unfinished.Remove(bucket)
        };
    }

    public OpenDraw AsItWasDealt()
    {
        var plan = Draw.Plan.Buckets.Aggregate(Draw.Plan, (all, bucket) => all.With(AsItWasDealt(bucket)));
        return Draw with { Plan = plan, FaceDown = [] };
    }

    public bool LiesAs(LyingDraw other)
    {
        return Draw.Plan.Equals(other.Draw.Plan) && WithoutMarks(Draw).SequenceEqual(WithoutMarks(other.Draw));
    }

    public bool IsKeptAs(DrawDto match)
    {
        var dealt = AsItWasDealt();
        return dealt.Plan.Equals(match.Plan) && dealt.Cards.Select(card => (card.Id, card.IsKept))
            .SequenceEqual(match.Cards.OrderBy(card => card.Order).Select(card => (card.PullId, card.IsKept)));
    }

    public LyingDraw MarkedAs(DrawDto match)
    {
        return this with { Draw = Marked(Draw, match) };
    }

    public static OpenDraw Marked(OpenDraw draw, DrawDto match)
    {
        var marks = match.Cards.ToDictionary(card => card.PullId, card => card.State);
        return draw with { Cards = draw.Cards.Select(card => marks.TryGetValue(card.Id, out var state) ? card with { State = state } : card).ToArray() };
    }

    private static IEnumerable<OpenCard> WithoutMarks(OpenDraw draw)
    {
        return draw.Cards.Select(card => card with { State = DrawCardState.None });
    }

    private DrawBucket AsItWasDealt(DrawBucket bucket)
    {
        if (!_dealt.TryGetValue(bucket.Number, out var dealt) || bucket.Equals(dealt.Bucket)) return bucket;
        var cards = Math.Clamp(dealt.Bucket.Cards + CardsOf(Draw, bucket) - dealt.Cards, 1, DrawBucket.MostCards);
        return cards == dealt.Bucket.Cards ? dealt.Bucket : dealt.Bucket.WithCards(cards);
    }

    private static int CardsOf(OpenDraw draw, DrawBucket bucket)
    {
        return draw.Cards.Count(card => card.Bucket == bucket.Number);
    }
}
