using ScoreTracker.Domain.Models.Titles.Phoenix;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Domain.Models.Titles
{
    public static class TitleHelpers
    {
        private sealed record OrderedTitle(TitleProgress t, int i)
        {
        }

        public static void LinkLadder<TTitle, TKey>(IEnumerable<TTitle> titles, Func<TTitle, TKey> ladderKey)
            where TTitle : Title
        {
            foreach (var ladder in titles.Where(t => t.CompletionRequired > 0).GroupBy(ladderKey))
            {
                var floor = 0;
                foreach (var title in ladder.OrderBy(t => t.CompletionRequired))
                {
                    title.FloorAt(floor);
                    floor = title.CompletionRequired;
                }
            }
        }

        public static void Rail<TTitle>(IEnumerable<TTitle> titles, Func<TTitle, Name?> railKey)
            where TTitle : Title
        {
            Rail(titles, railKey, _ => 0);
        }

        public static void Rail<TTitle, TOrder>(IEnumerable<TTitle> titles, Func<TTitle, Name?> railKey,
            Func<TTitle, TOrder> rungOrder)
            where TTitle : Title
        {
            foreach (var rail in titles.Select(t => (title: t, key: railKey(t)))
                         .Where(x => x.key != null)
                         .GroupBy(x => x.key!.Value))
            {
                var rung = 1;
                foreach (var entry in rail.OrderBy(x => rungOrder(x.title)))
                    entry.title.OnRail(rail.Key, rung++);
            }
        }

        public static PhoenixDifficultyTitle? HighestDifficultyTitle(this IEnumerable<Title> titles)
        {
            return titles.OfType<PhoenixDifficultyTitle>()
                .OrderByDescending(d => (int)d.Level)
                .ThenByDescending(d => d.RequiredRating)
                .FirstOrDefault();
        }

        public static TitleProgress GetPushingTitle(this IEnumerable<TitleProgress> allTitles)
        {
            var titles = allTitles
                .Where(title => title.Title is PhoenixDifficultyTitle)
                .OrderBy(title => (title.Title as PhoenixDifficultyTitle)!.Level)
                .ThenBy(title => title.Title.CompletionRequired)
                .ToArray();

            var firstAchieved = titles.Count() - (titles.Reverse().Select((t, i) => new OrderedTitle(t, i))
                .FirstOrDefault(t => t.t.CompletionCount >= t.t.Title.CompletionRequired)?.i ?? titles.Count());

            return titles[firstAchieved];
        }
    }
}
