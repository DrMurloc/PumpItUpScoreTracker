using ScoreTracker.Catalog.Contracts;

namespace ScoreTracker.Randomizer.Domain
{
    internal static class FilterSense
    {
        public static string Of(PqlHelp help)
        {
            if (!help.IsWhole) return help.Text;
            var levels = help.Levels.Where(level => level.IsNamed).Select(level => $"{level.Level.Side}{level.Level.Number}")
                .ToArray();
            return string.Join(" & ", help.Conditions.Select(condition => condition.Means)
                .Where(means => levels.Length == 0 || !IsAboutLevels(means)).Select(Say).Order(StringComparer.Ordinal)
                .Append(string.Join(",", levels)));
        }

        public static bool IsAboutLevels(PqlMeaning means)
        {
            return means switch
            {
                PqlAsks asks => asks.Field == "level",
                PqlTurnedRound turned => IsAboutLevels(turned.Of),
                PqlJoined joined => joined.All.All(IsAboutLevels),
                _ => false
            };
        }

        private static string Say(PqlMeaning means)
        {
            return means switch
            {
                PqlAsks asks => $"{asks.Field} {asks.Sign} {string.Join(", ", asks.Values.Select(Say).Order(StringComparer.Ordinal))}",
                PqlTurnedRound turned => $"not ({Say(turned.Of)})",
                PqlJoined joined => $"({Say(joined)})",
                _ => ""
            };
        }

        private static string Say(PqlJoined joined)
        {
            var parts = joined.All.Select(Say);
            if (joined.WithAnd.Distinct().Count() == 1)
                return string.Join(joined.WithAnd[0] ? " and " : " or ", parts.Order(StringComparer.Ordinal));
            return string.Concat(parts.Select((part, i) => i == 0 ? part : joined.WithAnd[i - 1] ? $" and {part}" : $" or {part}"));
        }

        private static string Say(PqlAsked asked)
        {
            return $"{asked.First?.Text ?? "none"}-{asked.Last?.Text}";
        }
    }
}
