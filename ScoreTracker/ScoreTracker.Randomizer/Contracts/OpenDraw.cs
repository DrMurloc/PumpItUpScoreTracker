using System.Collections.Immutable;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Randomizer.Contracts
{
    [ExcludeFromCodeCoverage]
    public sealed record OpenCard(Guid Id, Guid ChartId, DrawBucket? From = null, bool IsKept = false,
        DrawCardState State = DrawCardState.None)
    {
        public int? Bucket => From?.Number;

        public bool IsPicked => From == null;
    }

    [ExcludeFromCodeCoverage]
    public sealed record FaceDownCard(int Bucket, int Place);

    public sealed record OpenDraw(MixEnum Mix, DrawPlan Plan, IReadOnlyList<OpenCard> Cards)
    {
        private GoneForNow? _gone;

        public IReadOnlyList<FaceDownCard> FaceDown { get; init; } = [];

        public static OpenDraw From(DrawDto draw)
        {
            var plan = draw.Plan ?? throw new RandomizerException("This draw has no plan.");
            return new OpenDraw(draw.Mix, plan, draw.Cards.OrderBy(card => card.Order)
                .Select(card => new OpenCard(card.PullId, card.ChartId, plan.Find(card.Bucket), card.IsKept, card.State))
                .ToArray());
        }

        public OpenDraw Add(Guid chartId)
        {
            return Cards.Any(card => card.ChartId == chartId)
                ? this
                : After(Plan, Cards.Append(new OpenCard(Guid.NewGuid(), chartId)));
        }

        public OpenDraw TakeOut(Guid cardId, NextDeal now)
        {
            var card = Cards.First(one => one.Id == cardId);
            var left = Cards.Where(one => one.Id != cardId);
            if (Plan.Find(card.Bucket) is not { } bucket || now.IsOnTop(cardId)) return After(Plan, left);
            if (bucket.Cards > 1) return After(Plan.With(bucket.WithCards(bucket.Cards - 1)), left);
            return Plan.Buckets.Count == 1 ? this : After(Plan, left).WithoutBucket(bucket.Number, now);
        }

        public OpenDraw WithoutBucket(int bucket, NextDeal now)
        {
            return After(Plan.Without(bucket), Cards.Where(card => card.Bucket != bucket || now.IsOnTop(card.Id))
                .Select(card => card.Bucket == bucket ? card with { From = null, IsKept = false } : card));
        }

        public OpenDraw WithNumber(int bucket, int cards, NextDeal now)
        {
            var changed = Plan.Find(bucket)!.WithCards(cards);
            var line = Cards.ToList();
            var own = line.Where(card => card.Bucket == bucket && !now.IsOnTop(card.Id)).ToList();
            var gone = _gone?.Bucket == bucket ? _gone.Cards : ImmutableStack<(OpenCard Card, int Place)>.Empty;
            while (own.Count > cards)
            {
                var last = own.LastOrDefault(card => now.StepsBack(card.Id)) ?? own[^1];
                gone = gone.Push((last, line.IndexOf(last)));
                line.Remove(last);
                own.Remove(last);
            }

            while (own.Count < cards && !gone.IsEmpty && gone.Peek().Card.From!.AsksTheSameAs(changed))
            {
                gone = gone.Pop(out var last);
                line.Insert(Math.Min(last.Place, line.Count), last.Card);
                own.Add(last.Card);
            }

            var draw = After(Plan.With(changed), line);
            draw._gone = new GoneForNow(bucket, gone);
            return draw;
        }

        private OpenDraw After(DrawPlan plan, IEnumerable<OpenCard> cards)
        {
            return new OpenDraw(Mix, plan, cards.ToArray()) { FaceDown = FaceDown };
        }

        private sealed record GoneForNow(int Bucket, ImmutableStack<(OpenCard Card, int Place)> Cards);
    }
}
