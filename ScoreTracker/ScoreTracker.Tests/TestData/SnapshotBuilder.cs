using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using ScoreTracker.Catalog.Contracts;

namespace ScoreTracker.Tests.TestData;

internal sealed class SnapshotBuilder
{
    private readonly Dictionary<string, string> _files = new()
    {
        ["page-content/stepchart-skills.json"] = "[{}, {}]", ["page-content/tierlists.json"] = "{}"
    };

    private readonly List<string> _rows = [];
    private readonly HashSet<string> _without = [];

    public SnapshotBuilder(string number = "122526") => _files["version.txt"] = $"{number}\n";

    public static string PageOf(string badge = "drill", string more = "") =>
        $$"""[[[0, 0.5, "l"], [4, 1.0, "r"]], [], {"chart_skill_summary": ["{{badge}}"], "Segments": [[0.5, 1.0]], "Segment metadata": [{"level": 7.0, "Skill badges": ["{{badge}}"], "rare skills": []}], "nps_summary": 4.4, "STEPSTYPE": "pump-single", "METER": "7"{{more}}}]""";

    public SnapshotBuilder WithChart(string key, int level = 7, string? page = null, string sord = "singles")
    {
        _rows.Add($$"""{"name": "{{key}}", "sord": "{{sord}}", "level": {{level}}, "NPS": 4.4, "Sustain time": 5, "Total time under tension": 5}""");
        _files[$"{key}.json"] = page ?? PageOf();
        return this;
    }

    public SnapshotBuilder With(string file, string content)
    {
        _files[file] = content;
        return this;
    }

    public SnapshotBuilder Without(string file)
    {
        _without.Add(file);
        return this;
    }

    public byte[] Build()
    {
        _files.TryAdd("page-content/chart-table.json", $"[{string.Join(",", _rows)}]");
        using var memory = new MemoryStream();
        using (var archive = new ZipArchive(memory, ZipArchiveMode.Create, true))
            foreach (var (name, content) in _files.Where(file => !_without.Contains(file.Key)))
            {
                using var writer = new StreamWriter(archive.CreateEntry(name).Open());
                writer.Write(content);
            }

        return memory.ToArray();
    }

    public static StepChartRelease ReleaseOf(int number, DateTimeOffset publishedAt, byte[] zip) =>
        new(number, publishedAt, new Uri($"https://github.com/example/releases/{number:000000}.zip"), zip.Length) { Sha256 = Convert.ToHexString(SHA256.HashData(zip)) };
}
