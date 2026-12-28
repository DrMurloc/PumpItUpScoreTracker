using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Randomizer.Domain
{
    internal static class OldSettingsFilter
    {
        public static string Of(RandomSettings settings, IReadOnlyList<FilterLevel> levels)
        {
            var songTypes = settings.SongTypeWeights.Where(type => type.Value > 0).Select(type => type.Key).Order().ToArray();
            var others = Enum.GetValues<SongType>().Except(songTypes).ToArray();
            string?[] conditions =
            [
                settings.UseScoringLevels ? ScoringLevels(levels) : Levels(levels),
                songTypes.Length == 0 || others.Length == 0 ? null
                    : others.Length == 1 ? $"songType <> {Quoted(NameOf(others[0]))}"
                    : OneOf("songType", songTypes.Select(NameOf)),
                OneOf("channel", settings.Channels.Order().Select(channel => channel.GetName())),
                OneOf("version", settings.Versions),
                settings.Debut is { } debut ? $"debut = {(debut ? "true" : "false")}" : null,
                settings.ClearStatus is { } passed ? $"passed = {(passed ? "true" : "false")}" : null,
                OneOf("grade", settings.LetterGrades.Order().Select(grade => grade.GetName()))
            ];
            return string.Join(" and ", conditions.OfType<string>());
        }

        private static string Levels(IReadOnlyList<FilterLevel> levels)
        {
            return Spans("level", levels.GroupBy(level => level.Side).OrderBy(side => side.Key).SelectMany(side =>
                Runs(side).Select(run => (LettersOf(side.Key) + run.First, LettersOf(side.Key) + run.Last))));
        }

        private static string ScoringLevels(IReadOnlyList<FilterLevel> levels)
        {
            var ways = levels.Where(level => level.Side != ChartTypeCategory.CoOp).GroupBy(level => level.Side)
                .OrderBy(side => side.Key)
                .GroupBy(side => Spans("scoringLevel", Runs(side).Select(run => ($"{run.First}", $"{run.Last}.9"))),
                    side => (LettersOf(side.Key), LettersOf(side.Key)))
                .Select(sides => $"{Spans("level", sides)} and {sides.Key}").ToList();
            var coOps = levels.Where(level => level.Side == ChartTypeCategory.CoOp).ToArray();
            if (coOps.Length > 0) ways.Add($"{Levels(coOps)} and scoringLevel <> none");
            return ways.Count == 1 ? ways[0] : $"({string.Join(" or ", ways.Select(way => $"({way})"))})";
        }

        private static string Spans(string field, IEnumerable<(string First, string Last)> spans)
        {
            var written = spans.Select(span => span.First == span.Last ? span.First : $"{span.First}-{span.Last}").ToArray();
            return written.Length > 1 ? $"{field} in ({string.Join(", ", written)})"
                : written[0].Contains('-') ? $"{field} between {written[0]}"
                : $"{field} = {written[0]}";
        }

        private static IEnumerable<(int First, int Last)> Runs(IEnumerable<FilterLevel> levels)
        {
            return levels.Select(level => level.Number).Distinct().Order().Select((number, i) => (number, Run: number - i))
                .GroupBy(level => level.Run, level => level.number).Select(run => (run.First(), run.Last()));
        }

        private static string? OneOf(string field, IEnumerable<string> names)
        {
            var quoted = names.Select(Quoted).ToArray();
            return quoted.Length switch
            {
                0 => null,
                1 => $"{field} = {quoted[0]}",
                _ => $"{field} in ({string.Join(", ", quoted)})"
            };
        }

        private static string Quoted(string name)
        {
            return $"'{name.Replace("'", "''")}'";
        }

        private static string LettersOf(ChartTypeCategory side)
        {
            return side switch
            {
                ChartTypeCategory.Single => "S",
                ChartTypeCategory.Double => "D",
                _ => "CoOp"
            };
        }

        private static string NameOf(SongType type)
        {
            return type switch
            {
                SongType.ShortCut => "Short Cut",
                SongType.FullSong => "Full Song",
                _ => type.ToString()
            };
        }
    }
}
