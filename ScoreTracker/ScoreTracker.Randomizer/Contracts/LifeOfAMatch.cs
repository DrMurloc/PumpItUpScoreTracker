namespace ScoreTracker.Randomizer.Contracts
{
    public static class LifeOfAMatch
    {
        public static readonly TimeSpan MostWithoutAChange = TimeSpan.FromHours(24);

        private static readonly TimeSpan CanBeTakenBack = TimeSpan.FromMinutes(1);

        public static DateTimeOffset? EndedAt(this DrawDto match, DateTimeOffset now)
        {
            return match.DoneAt ?? (now - match.UpdatedAt < MostWithoutAChange
                ? null
                : match.UpdatedAt + MostWithoutAChange);
        }

        public static bool HasJustBeenDrawn(this DrawDto match, DateTimeOffset now)
        {
            return match.UpdatedAt == match.CreatedAt && match.DoneAt == null && now - match.CreatedAt < CanBeTakenBack;
        }
    }
}
