using System.Collections.Concurrent;
using System.Globalization;
using System.Text;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Domain.Services;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Web.Services;

public static class ChartExport
{
    public sealed record ExportContext(string BaseUrl,
        IReadOnlyDictionary<Guid, int>? PlayCounts = null,
        IReadOnlyDictionary<Guid, IReadOnlyDictionary<string, decimal>>? Metrics = null);

    public sealed record Bundle(string Key, Func<string, bool> Matches)
    {
        public const string HeaderPrefix = "pc:";

        public IReadOnlyList<string> Expand(IReadOnlyList<string> catalogNames)
        {
            return catalogNames.Where(Matches).OrderBy(n => n, StringComparer.Ordinal).ToArray();
        }
    }

    private static readonly HashSet<string> NeverExported =
        new(new[] { "data_version", "nps" }, StringComparer.Ordinal);

    public static readonly IReadOnlyList<Bundle> Bundles = new[]
    {
        new Bundle("ChartAnalysis", n => n is "difficulty_prediction" or "sustain_time"
            or "time_under_tension" or "last_segment_is_peak"),
        new Bundle("SkillEmphasis", n => n.StartsWith("badge_fraction:", StringComparison.Ordinal)),
        new Bundle("TopSkills", n => n.StartsWith("top3:", StringComparison.Ordinal)),
        new Bundle("PracticeRanks", n => n.StartsWith("practice_rank:", StringComparison.Ordinal)),
        new Bundle("ChartEnding", n => n.StartsWith("last_segment_badge:", StringComparison.Ordinal)),
        new Bundle("RarePatterns", n => n.StartsWith("rare:", StringComparison.Ordinal))
    };

    public static IReadOnlyList<string> ExportableMetricNames(IEnumerable<string>? catalogNames)
    {
        return catalogNames?.Where(n => !NeverExported.Contains(n)).ToArray() ?? Array.Empty<string>();
    }

    public enum Scope
    {
        Always,
        PhoenixFamily,
        LegacyFamily,

        Phoenix2Only,

        Pumbility
    }

    public sealed record Column(string Key, bool RequiresUser,
        Func<ChartSearchResult, ExportContext, string> Value, Scope Scope = Scope.Always, bool CountsScores = false)
    {
        public bool IsCarriedBy(MixEnum mix)
        {
            return Scope switch
            {
                Scope.PhoenixFamily => !mix.UsesLegacyScoring(),
                Scope.LegacyFamily => mix.UsesLegacyScoring(),
                Scope.Phoenix2Only => mix == MixEnum.Phoenix2,
                Scope.Pumbility => mix.HasPumbility(),
                _ => true
            };
        }
    }

    public static IReadOnlyList<Column> ColumnsFor(params IReadOnlyCollection<MixEnum> mixes)
    {
        return Columns.Where(column => mixes.Any(column.IsCarriedBy)).ToArray();
    }

    private static string Num<T>(T? value, string format = "0.##") where T : struct, IFormattable
    {
        return value?.ToString(format, CultureInfo.InvariantCulture) ?? string.Empty;
    }

    private static readonly ConcurrentDictionary<MixEnum, ScoringConfiguration> PumbilityConfigs = new();

    private static ScoringConfiguration PumbilityFor(MixEnum mix)
    {
        return PumbilityConfigs.GetOrAdd(mix, m => ScoringConfiguration.PumbilityScoring(m, true));
    }

    public static readonly IReadOnlyList<Column> Columns = new List<Column>
    {
        new("ChartId", false, (r, _) => r.Chart.Id.ToString()),
        new("Song", false, (r, _) => r.Chart.Song.Name.ToString()),
        new("ChartUrl", false, (r, c) => c.BaseUrl + r.Chart.CanonicalPath()),
        new("Artist", false, (r, _) => r.Chart.Song.Artist.ToString()),
        new("StepArtist", false, (r, _) => r.Chart.StepArtist?.ToString() ?? string.Empty),
        new("Type", false, (r, _) => r.Chart.Type.GetShortHand()),
        new("PlayerCount", false, (r, _) => r.Chart.PlayerCount.ToString(CultureInfo.InvariantCulture)),
        new("Level", false, (r, _) => ((int)r.Chart.Level).ToString(CultureInfo.InvariantCulture)),
        new("Mix", false, (r, _) => r.Chart.Mix.GetName()),
        new("DebutMix", false, (r, _) => r.DebutMix.GetName()),
        new("AddedInVersion", false, (r, _) => r.Chart.AddedIn?.Version ?? string.Empty),
        new("AddedOn", false,
            (r, _) => r.Chart.AddedIn?.ReleaseDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? string.Empty),
        new("DebutVersion", false, (r, _) => r.Chart.Debut?.Version ?? string.Empty),
        new("DebutedOn", false,
            (r, _) => r.Chart.Debut?.ReleaseDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? string.Empty),
        new("Debut", false, (r, _) => r.Chart.IsDebut ? "true" : "false"),
        new("LegacyDifficulty", false, (r, _) => r.Chart.Slot?.GetName() ?? string.Empty),
        new("SongType", false, (r, _) => r.Chart.Song.Type.ToString()),
        new("Channel", false, (r, _) => r.Chart.Song.Channel?.GetName() ?? string.Empty),
        new("BPM", false, (r, _) => r.Chart.Song.Bpm?.ToString() ?? string.Empty),
        new("DurationSeconds", false,
            (r, _) => ((int)r.Chart.Song.Duration.TotalSeconds).ToString(CultureInfo.InvariantCulture)),
        new("NoteCount", false, (r, _) => Num(r.Chart.NoteCount, "0")),
        new("NPS", false, (r, _) => Num(r.Nps)),
        new("Badges", false, (r, _) => string.Join("; ", r.Badges.Select(b => b.DisplayName))),
        new("PassDifficulty", false, (r, _) => r.PassDifficulty?.ToString() ?? string.Empty),
        new("ScoreDifficulty", false, (r, _) => r.ScoreDifficulty?.ToString() ?? string.Empty),
        new("CommunityVote", false, (r, _) => r.CommunityVote?.ToString() ?? string.Empty),
        new("ScoringLevel", false, (r, _) => Num(r.ScoringLevel)),
        new("CommunityVoteRating", false, (r, _) => Num(r.CommunityVoteRating)),
        new("ScoreCount", false, (r, _) => r.ScoreCount.ToString(CultureInfo.InvariantCulture), CountsScores: true),
        new("PgCount", false, (r, _) => r.PgCount.ToString(CultureInfo.InvariantCulture), CountsScores: true),
        new("Pumbility", true, (r, _) => Mine(r, m => m.PhoenixScore == null
            ? string.Empty
            : PumbilityFor(r.Chart.Mix)
                .GetScore(r.Chart, m.PhoenixScore.Value, m.PhoenixPlate ?? PhoenixPlate.RoughGame, m.IsBroken)
                .ToString("0.00", CultureInfo.InvariantCulture)), Scope.Pumbility),
        new("MyPhoenixScore", true, (r, _) => Mine(r, m => Num(m.PhoenixScore, "0")), Scope.PhoenixFamily),
        new("MyPhoenixGrade", true, (r, _) => Mine(r, m => m.PhoenixGrade?.GetName() ?? string.Empty),
            Scope.PhoenixFamily),
        new("MyPhoenixPlate", true, (r, _) => Mine(r, m => m.PhoenixPlate?.GetShorthand() ?? string.Empty),
            Scope.PhoenixFamily),
        new("MyLegacyGrade", true, (r, _) => Mine(r, m => m.LegacyGrade?.ToString() ?? string.Empty),
            Scope.LegacyFamily),
        new("MyLegacyScore", true, (r, _) => Mine(r, m => Num(m.LegacyScore, "0")), Scope.LegacyFamily),
        new("MyPerfects", true, (r, _) => Mine(r, m => Num(m.Judgements?.Perfects, "0")), Scope.PhoenixFamily),
        new("MyGreats", true, (r, _) => Mine(r, m => Num(m.Judgements?.Greats, "0")), Scope.PhoenixFamily),
        new("MyGoods", true, (r, _) => Mine(r, m => Num(m.Judgements?.Goods, "0")), Scope.PhoenixFamily),
        new("MyBads", true, (r, _) => Mine(r, m => Num(m.Judgements?.Bads, "0")), Scope.PhoenixFamily),
        new("MyMisses", true, (r, _) => Mine(r, m => Num(m.Judgements?.Misses, "0")), Scope.PhoenixFamily),
        new("MyMaxCombo", true, (r, _) => Mine(r, m => Num(m.Judgements?.MaxCombo, "0")), Scope.PhoenixFamily),
        new("MyPlayCount", true, (r, c) => c.PlayCounts == null
            ? string.Empty
            : (c.PlayCounts.TryGetValue(r.Chart.Id, out var plays) ? plays : 0)
            .ToString(CultureInfo.InvariantCulture), Scope.Phoenix2Only),
        new("MyBroken", true, (r, _) => Mine(r, m => m.IsBroken ? "true" : "false")),
        new("MyRecordedOn", true,
            (r, _) => Mine(r, m => m.RecordedOn?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? string.Empty))
    };

    public static readonly IReadOnlyList<string> DefaultColumns = new[]
        { "Song", "Type", "Level", "NPS", "Badges", "PassDifficulty" };

    private static string Mine(ChartSearchResult result, Func<ChartSearchMyState, string> value)
    {
        return result.My == null ? string.Empty : value(result.My);
    }

    public static string Write(IEnumerable<ChartSearchResult> results, IReadOnlyList<Column> columns,
        ExportContext context, IReadOnlyList<string>? metricNames = null)
    {
        var builder = new StringBuilder();
        var metrics = metricNames ?? Array.Empty<string>();
        builder.AppendLine(string.Join(',', columns.Select(c => Escape(c.Key))
            .Concat(metrics.Select(n => Escape(Bundle.HeaderPrefix + n)))));

        foreach (var result in results)
        {
            var banked = context.Metrics != null && context.Metrics.TryGetValue(result.Chart.Id, out var m)
                ? m
                : null;
            builder.AppendLine(string.Join(',', columns
                .Select(c => c.IsCarriedBy(result.Chart.Mix) ? Escape(c.Value(result, context)) : string.Empty)
                .Concat(metrics.Select(n => banked != null && banked.TryGetValue(n, out var v)
                    ? Escape(v.ToString("0.####", CultureInfo.InvariantCulture))
                    : string.Empty))));
        }

        return builder.ToString();
    }

    internal static string Escape(string value)
    {
        if (value.Length == 0) return value;
        if (value[0] is '=' or '+' or '-' or '@') value = "'" + value;
        return value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r')
            ? "\"" + value.Replace("\"", "\"\"") + "\""
            : value;
    }
}
