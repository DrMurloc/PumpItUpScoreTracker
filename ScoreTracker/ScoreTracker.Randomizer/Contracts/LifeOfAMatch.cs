namespace ScoreTracker.Randomizer.Contracts
{
    public static class LifeOfAMatch
    {
        public static readonly TimeSpan MostWithoutAChange = TimeSpan.FromHours(24);

        public static DateTimeOffset? EndedAt(this DrawDto match, DateTimeOffset now)
        {
            return match.DoneAt ?? (now - match.UpdatedAt < MostWithoutAChange
                ? null
                : match.UpdatedAt + MostWithoutAChange);
        }
    }
}
