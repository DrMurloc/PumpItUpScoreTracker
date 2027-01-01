using MediatR;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Randomizer.Contracts;
using ScoreTracker.Randomizer.Contracts.Queries;
using ScoreTracker.Randomizer.Domain;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Randomizer.Application
{
    internal sealed class DealSaga(IMediator mediator, ICurrentUserAccessor currentUser, IRandomNumberGenerator random,
        IChartScoringLevelRepository scoringLevels) :
        IRequestHandler<DealDrawQuery, OpenDraw>,
        IRequestHandler<DealCardQuery, DealtCard?>,
        IRequestHandler<GetNextDealQuery, NextDeal>,
        IRequestHandler<LayInOrderQuery, OpenDraw>,
        IRequestHandler<GetPlanFromSettingsQuery, DrawPlan>,
        IRequestHandler<GetDrawWithPlanQuery, DrawDto>,
        IRequestHandler<GetPlanOfAMatchQuery, DrawDto>
    {
        private const int MostBucketsHelped = 3;
        private const int MostConditionsTried = 8;
        private const int MostFiltersCompared = 8;

        private readonly Dealer _dealer = new(random);

        private Guid? Player => currentUser.IsLoggedIn ? currentUser.User.Id : null;

        public async Task<OpenDraw> Handle(DealDrawQuery request, CancellationToken cancellationToken)
        {
            var found = await Find(request.Draw, cancellationToken);
            return CanBeRead(found)
                ? _dealer.Deal(await Lay(request.Draw, found, SensesOf(request.Draw), cancellationToken))
                : request.Draw;
        }

        public async Task<DealtCard?> Handle(DealCardQuery request, CancellationToken cancellationToken)
        {
            var found = await Find(request.Draw, cancellationToken);
            return CanBeRead(found)
                ? _dealer.DealOne(await Lay(request.Draw, found, SensesOf(request.Draw), cancellationToken),
                    request.Bucket, request.Place, request.InPlaceOf)
                : null;
        }

        public async Task<NextDeal> Handle(GetNextDealQuery request, CancellationToken cancellationToken)
        {
            var found = await Find(request.Draw, cancellationToken);
            if (!CanBeRead(found))
                return new NextDeal(request.Draw.Plan.Buckets.Zip(found, (bucket, charts) =>
                    new NextOfBucket(bucket.Number, charts.Charts?.Count ?? 0, 0, 0)
                    {
                        Mistake = charts.Mistake, Levels = charts.Levels ?? []
                    }).ToArray(), false, []);

            var senses = SensesOf(request.Draw);
            var table = await Lay(request.Draw, found, senses, cancellationToken);
            var survey = table.Look();
            var comes = survey.Comes.ToDictionary(part => part.Number, part => part.Can);
            var helped = survey.Parts.Where(part => part.Due > part.Can).Take(MostBucketsHelped).ToArray();
            var buckets = new List<NextOfBucket>();
            foreach (var part in survey.Parts)
                buckets.Add(await Say(table, part, comes.GetValueOrDefault(part.Number), helped.Contains(part), senses,
                    cancellationToken));
            return new NextDeal(buckets, survey.IsTheWholeDraw, _dealer.FaceDown(table, survey));
        }

        public async Task<OpenDraw> Handle(LayInOrderQuery request, CancellationToken cancellationToken)
        {
            var found = await Find(request.Draw, cancellationToken);
            return _dealer.LayInOrder(await Lay(request.Draw, found, SensesOf(request.Draw), cancellationToken));
        }

        public Task<DrawPlan> Handle(GetPlanFromSettingsQuery request, CancellationToken cancellationToken)
        {
            return Task.FromResult(OldSettings.ToPlan(request.Settings));
        }

        public async Task<DrawDto> Handle(GetDrawWithPlanQuery request, CancellationToken cancellationToken)
        {
            var plan = OldSettings.ToPlan(request.Remembered ?? new RandomSettings());
            var found = await Find(new OpenDraw(request.Draw.Mix, plan, []), cancellationToken);
            var piles = plan.Buckets.Zip(found, PileOf).ToArray();
            return DrawWithPlan.Of(request.Draw, plan.Of(piles.Select(pile => pile.Bucket)), piles);
        }

        public async Task<DrawDto> Handle(GetPlanOfAMatchQuery request, CancellationToken cancellationToken)
        {
            var match = request.Match;
            var charts = (await Find(match.Mix, "", cancellationToken)).Charts!.ToDictionary(chart => chart.Id);
            var (buckets, dealt) = (new List<DrawBucket>(), new Dictionary<Guid, int>());
            foreach (var cards in match.Cards.OrderBy(card => card.Order).Where(card => charts.ContainsKey(card.ChartId))
                         .Chunk(DrawBucket.MostCards))
            {
                var levels = cards.Select(card => Pile.LevelOf(charts[card.ChartId])).Distinct().ToArray();
                var asked = await mediator.Send(new GetPqlHelpQuery(match.Mix, Player, "") { Levels = levels },
                    cancellationToken);
                buckets.Add(DrawBucket.From(buckets.Count + 1, cards.Length, asked.Text));
                foreach (var card in cards) dealt[card.PullId] = buckets.Count;
            }

            if (buckets.Count == 0) buckets.Add(DrawBucket.From(1, 1, ""));
            return match with
            {
                Plan = DrawPlan.From(buckets), Cards = match.Cards.Select(card => card with
                {
                    Bucket = dealt.TryGetValue(card.PullId, out var bucket) ? bucket : null
                }).ToArray()
            };
        }

        private static bool CanBeRead(IEnumerable<FoundCharts> found)
        {
            return found.All(charts => charts.Charts != null);
        }

        private static Pile PileOf(DrawBucket bucket, FoundCharts found)
        {
            return found.Charts == null
                ? new Pile(bucket, [], [])
                : new Pile(bucket.Asking(found.Filter!, found.Levels!), found.Charts, found.Levels!);
        }

        private async Task<FoundCharts> Find(MixEnum mix, string filter, CancellationToken cancellationToken)
        {
            return await mediator.Send(new FindChartsQuery(mix, filter, Player) { NeedsThePlayer = true },
                cancellationToken);
        }

        private async Task<IReadOnlyList<FoundCharts>> Find(OpenDraw draw, CancellationToken cancellationToken)
        {
            var found = new List<FoundCharts>();
            foreach (var bucket in draw.Plan.Buckets) found.Add(await Find(draw.Mix, bucket.Filter, cancellationToken));
            return found;
        }

        private Senses SensesOf(OpenDraw draw)
        {
            return new Senses(mediator, draw.Mix, Player);
        }

        private async Task<DrawTable> Lay(OpenDraw draw, IReadOnlyList<FoundCharts> found, Senses senses,
            CancellationToken cancellationToken)
        {
            var piles = draw.Plan.Buckets.Zip(found, PileOf).ToArray();
            var charts = (await Find(draw.Mix, "", cancellationToken)).Charts!.ToDictionary(chart => chart.Id);
            var fromSomethingElse = new HashSet<Guid>();
            foreach (var pile in piles)
                fromSomethingElse.UnionWith(await DealtFromSomethingElse(draw, pile.Bucket, senses, cancellationToken));
            var hasItsCoOpsInOrder = draw.Plan.Order != DrawOrder.Shuffled &&
                                     piles.Any(pile => pile.Charts.Any(chart => chart.Type == ChartType.CoOp));
            return new DrawTable(draw, charts, piles, fromSomethingElse, hasItsCoOpsInOrder
                ? await scoringLevels.GetScoringLevels(draw.Mix, cancellationToken)
                : new Dictionary<Guid, double>());
        }

        private static async Task<IReadOnlyCollection<Guid>> DealtFromSomethingElse(OpenDraw draw, DrawBucket bucket,
            Senses senses, CancellationToken cancellationToken)
        {
            var other = new List<Guid>();
            foreach (var dealt in draw.Cards.Where(card => card.Bucket == bucket.Number)
                         .GroupBy(card => (card.From!.Filter, HasTheseOdds: card.From.HasTheOddsOf(bucket))))
                if (!dealt.Key.HasTheseOdds ||
                    !await senses.AreTheSame(dealt.Key.Filter, bucket.Filter, cancellationToken))
                    other.AddRange(dealt.Select(card => card.Id));
            return other;
        }

        private async Task<NextOfBucket> Say(DrawTable table, PartOfTheDraw part, int comes, bool isHelped,
            Senses senses, CancellationToken cancellationToken)
        {
            var (bucket, pile) = (part.Pile.Bucket, part.Pile);
            var missing = part.Due - part.Can;
            var noneLeft = part.Open?.Except(part.Ready).ToArray() ?? [];
            var next = new NextOfBucket(part.Number, pile.Charts.Count, comes, missing)
            {
                Levels = pile.Levels,
                LevelsWithNoneLeft = noneLeft,
                LevelsWithoutAChart = noneLeft.Where(level => !pile.At(level).Any()).ToArray(),
                StepsBack = part.Back.Select(card => card.Id).ToArray(),
                OnTop = part.OnTop.Select(card => card.Id).ToArray()
            };
            if (missing == 0) return next;

            var ways = new List<(HelpfulChange Change, int Missing)>();
            foreach (var way in isHelped ? await WaysOut(table.Draw.Mix, pile, noneLeft, cancellationToken) : [])
            {
                var found = await Find(table.Draw.Mix, way.Filter, cancellationToken);
                if (found.Charts is not { Count: > 0 } charts) continue;
                var other = PileOf(bucket, found);
                var then = table.With(other, await DealtFromSomethingElse(table.Draw, other.Bucket, senses,
                    cancellationToken)).PartOf(part.Number);
                ways.Add((way with { Charts = charts.Count, Levels = found.Levels! }, then.Due - then.Can));
            }

            var enough = ways.Where(way => way.Missing == 0).ToArray();
            var wouldDo = bucket.Cards - missing;
            return next with
            {
                WouldHelp = (enough.Length > 0 ? enough : ways.Where(way => way.Missing < missing))
                .Select(way => way.Change).ToArray(),
                OneIsEnough = enough.Length > 0,
                CardsThatWouldDo = !bucket.OneEach && pile.Charts.Count > 0 && wouldDo > 0 ? wouldDo : null
            };
        }

        private async Task<IReadOnlyList<HelpfulChange>> WaysOut(MixEnum mix, Pile pile,
            IReadOnlyList<FilterLevel> noneLeft, CancellationToken cancellationToken)
        {
            var filter = pile.Bucket.Filter;
            var help = await mediator.Send(new GetPqlHelpQuery(mix, Player, filter) { NeedsThePlayer = true },
                cancellationToken);
            var ways = help.Conditions
                .Where(condition => pile.Levels.Count == 0 || !condition.Means.IsAboutLevels).Take(MostConditionsTried)
                .Select(condition => new HelpfulChange(HelpfulChangeKind.WithoutACondition, condition.Without, 0, [],
                    condition)).ToList();
            if (noneLeft.Count > 0 && noneLeft.Count < pile.Levels.Count)
                ways.Add(await WithLevels(HelpfulChangeKind.WithoutLevels, pile.Levels.Except(noneLeft).ToArray()));
            if (pile.Levels.Count > 0 && !pile.Bucket.OneEach)
                ways.Add(await WithLevels(HelpfulChangeKind.WithMoreLevels,
                    OneMoreAtEachEnd(help.Levels.Select(level => level.Level).ToArray(), pile.Levels)));
            return ways;

            async Task<HelpfulChange> WithLevels(HelpfulChangeKind kind, IReadOnlyList<FilterLevel> levels)
            {
                var changed = await mediator.Send(new GetPqlHelpQuery(mix, Player, filter) { Levels = levels, NeedsThePlayer = true },
                    cancellationToken);
                return new HelpfulChange(kind, changed.Text, 0, levels);
            }
        }

        private static IReadOnlyList<FilterLevel> OneMoreAtEachEnd(IReadOnlyList<FilterLevel> all,
            IReadOnlyList<FilterLevel> levels)
        {
            return all.Where((level, i) => levels.Contains(level) || IsNextTo(i, i - 1) || IsNextTo(i, i + 1)).ToArray();

            bool IsNextTo(int one, int other)
            {
                return other >= 0 && other < all.Count && all[one].Side == all[other].Side && levels.Contains(all[other]);
            }
        }

        private sealed class Senses(IMediator mediator, MixEnum mix, Guid? player)
        {
            private readonly HashSet<string> _compared = [];
            private readonly Dictionary<string, string> _known = [];

            public async Task<bool> AreTheSame(string dealtFrom, string now, CancellationToken cancellationToken)
            {
                if (dealtFrom == now) return true;
                if (!_compared.Contains(dealtFrom) && _compared.Count == MostFiltersCompared) return false;
                _compared.Add(dealtFrom);
                return await Of(dealtFrom, cancellationToken) == await Of(now, cancellationToken);
            }

            private async Task<string> Of(string filter, CancellationToken cancellationToken)
            {
                return _known.TryGetValue(filter, out var sense)
                    ? sense
                    : _known[filter] = FilterSense.Of(await mediator.Send(
                        new GetPqlHelpQuery(mix, player, filter) { NeedsThePlayer = true }, cancellationToken));
            }
        }
    }
}
