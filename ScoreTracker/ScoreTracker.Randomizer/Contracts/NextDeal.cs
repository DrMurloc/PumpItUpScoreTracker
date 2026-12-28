using ScoreTracker.Catalog.Contracts;

namespace ScoreTracker.Randomizer.Contracts
{
    [ExcludeFromCodeCoverage]
    public sealed record NextDeal(IReadOnlyList<NextOfBucket> Buckets, bool IsTheWholeDraw,
        IReadOnlyList<FaceDownCard> FaceDown)
    {
        public int Comes => Buckets.Sum(bucket => bucket.Comes);

        public bool StepsBack(Guid cardId)
        {
            return Buckets.Any(bucket => bucket.StepsBack.Contains(cardId));
        }

        public bool IsOnTop(Guid cardId)
        {
            return Buckets.Any(bucket => bucket.OnTop.Contains(cardId));
        }
    }

    [ExcludeFromCodeCoverage]
    public sealed record NextOfBucket(int Bucket, int Charts, int Comes, int Missing)
    {
        public FilterMistake? Mistake { get; init; }

        public IReadOnlyList<FilterLevel> Levels { get; init; } = [];

        public IReadOnlyList<FilterLevel> LevelsWithNoneLeft { get; init; } = [];

        public IReadOnlyList<FilterLevel> LevelsWithoutAChart { get; init; } = [];

        public IReadOnlyList<Guid> StepsBack { get; init; } = [];

        public IReadOnlyList<Guid> OnTop { get; init; } = [];

        public IReadOnlyList<HelpfulChange> WouldHelp { get; init; } = [];

        public bool OneIsEnough { get; init; }

        public int? CardsThatWouldDo { get; init; }
    }

    public enum HelpfulChangeKind
    {
        WithoutACondition,
        WithoutLevels,
        WithMoreLevels
    }

    [ExcludeFromCodeCoverage]
    public sealed record HelpfulChange(HelpfulChangeKind Kind, string Filter, int Charts,
        IReadOnlyList<FilterLevel> Levels, PqlHelpCondition? Condition = null);
}
