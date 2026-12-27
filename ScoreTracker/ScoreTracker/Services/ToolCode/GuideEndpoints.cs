using System.Text.RegularExpressions;
using Microsoft.OpenApi;

namespace ScoreTracker.Web.Services.ToolCode;

public sealed class GuideEndpoints(OpenApiDocument site)
{
    private const string AboutAll = """
        All are `GET`. `mix` must be sent wherever it’s listed. `cursor` comes from `next`, never from you. A `?` marks a field that can be null.

        **The chart filters**, wherever a list below says so: `level`, `type` (`Single`, `Double`, `HalfDouble`, `CoOp`, `SinglePerformance`, `DoublePerformance`), `songType` (`Arcade`, `ShortCut`, `FullSong`, `Remix`), `channel` (a `name` from `/api/v2/channels`), and the version filters `addedInVersion`, `addedByVersion`, `addedAfterVersion`, `debutedInVersion` (each a `name` from `/api/v2/versions`), `addedAfter` (a date) and `debut` (`true`: new in this mix).
        """;

    private const string Charts = "/api/v2/charts";
    private const string Rankings = "/api/v2/official/rankings";
    private const string WhatItTakes = "/api/v2/official/what-it-takes";
    private const string RowsOfAPage = "data";
    private const string PlayerOnABoard = "OfficialPlayerDto";
    private const string GameTag = "gameTag";
    private const string Pools = "`All`, `Single`, `Double`, `CoOp`";

    private static readonly Regex SaysItCanBeMissing = new(@"\bnull\b|when known|when it has one", RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1));

    private static readonly string[] OnEveryPage = ["mix", "cursor", "limit"];

    private static readonly string[] VersionFilters = ["addedInVersion", "addedByVersion", "addedAfterVersion", "addedAfter", "debutedInVersion", "debut"];

    private static readonly string[] MissingWithoutAWord = ["judgments", "letterGrade", GameTag];

    private static readonly IReadOnlyDictionary<string, string> WordsForAParameter = new Dictionary<string, string>
    {
        ["chartIds"] = "up to 50 ids, comma-separated",
        ["isBroken"] = "`false`: passes only",
        ["recordedAfter"] = "played after this moment",
        ["since"] = "played at or after this moment",
        ["community"] = "a name as the site shows it; narrows, never adds",
        ["supplemented"] = "`true` adds verified scores of public PIU Scores accounts",
        ["trendSnapshots"] = "weeks of history, 1 to 52",
        ["bucket"] = "minimums, such as `S19:8` or `S21,S22:4`",
        ["count"] = "5 if left out",
        [$"{Rankings} type"] = Pools,
        [$"{WhatItTakes} type"] = Pools
    };

    private static readonly (string Title, (string Path, string Words)[] Endpoints)[] Groups =
    [
        ("Players and their scores",
        [
            ("/api/v2/players", "Every player this key can read. Start here: the others take a `userId` from it."),
            ("/api/v2/players/{playerId}", "One of them, the same row."),
            ("/api/v2/players/{playerId}/scores", "Their best on each chart of a mix, the newest first. The page also carries `mix` and `scoringModel`, and has no `total`."),
            ("/api/v2/players/{playerId}/journal", "Every play, not only the bests, the newest first. `total` is null."),
            ("/api/v2/players/{playerId}/sessions", "Their imports, grouped into sessions, the newest first. Empty when the profile is private. `total` is null."),
            ("/api/v2/players/{playerId}/stats", "Their PUMBILITY and levels on a mix. 404 on a mix without PUMBILITY."),
            ("/api/v2/players/stats", "The same for every player this key can read, the highest PUMBILITY first."),
            ("/api/v2/charts/{chartId}/scores", "Everybody’s best on one chart: passes first, then the highest score. The page also carries `mix` and `scoringModel`.")
        ]),
        ("Charts, songs and mixes",
        [
            ("/api/v2/mixes", "Every mix, the oldest first. `name` is what `mix` takes everywhere."),
            (Charts, "The charts of a mix."),
            ("/api/v2/charts/{chartId}", "One chart, as that mix has it."),
            ("/api/v2/charts/skills", "What PIU Center’s analysis says about their steps, with the same filters."),
            ("/api/v2/charts/{chartId}/skills", "The same for one chart. It’s the same on every mix."),
            ("/api/v2/charts/{chartId}/similar", "Charts that play like this one, the best match first. Below `matchFloor` it’s only a near miss. Not in pages: `chartsCompared`, `matchFloor`, `data`."),
            ("/api/v2/charts/random", "A random draw, as the site’s randomizer makes it."),
            ("/api/v2/songs", "The songs of a mix. A song has no id: its name is the key."),
            ("/api/v2/channels", "The channels of a mix, and the names `channel` takes."),
            ("/api/v2/versions", "The patches of a mix, the oldest first, and the names the version filters take. Order by `sortOrder`, never by name."),
            ("/api/v2/tier-lists/{listType}", "How hard each chart is for its level. `listType` is `score-difficulty`, `pass-difficulty` or `pg-difficulty`. Before Phoenix there is only `pass-difficulty`.")
        ]),
        ("The official leaderboards, as copied each week",
        [
            (Rankings, "The PUMBILITY ranking. Not in pages: `snapshotAt`, `ratingIsOfficial`, `data`."),
            ("/api/v2/official/players/{gameTag}", "One player on the boards. Write the `#` in a tag as `%23`."),
            ("/api/v2/official/charts/{chartId}/board", "One chart’s board. Not in pages: `asOf`, `data`."),
            ("/api/v2/official/popularity", "The most played charts."),
            (WhatItTakes, "The PUMBILITY each rank takes."),
            ("/api/v2/official/weekly-highlights", "What moved on the boards this week.")
        ]),
        ("Weekly Charts",
        [
            ("/api/v2/weekly-charts", "This week’s charts on a mix."),
            ("/api/v2/weekly-charts/scores", "Everybody’s entry on that board.")
        ])
    ];

    public static IEnumerable<string> WithWords => Groups.SelectMany(group => group.Endpoints).Select(endpoint => endpoint.Path);

    public string InWords()
    {
        var chartFilters = ParametersOf(Charts).Except(OnEveryPage).ToArray();
        var groups = Groups.Select(group => $"### {group.Title}\n\n{string.Join("\n\n", group.Endpoints.Select(endpoint => InWords(endpoint.Path, endpoint.Words, chartFilters)))}");
        return $"{AboutAll}\n\n{string.Join("\n\n", groups)}".ReplaceLineEndings("\n");
    }

    private string InWords(string path, string words, string[] chartFilters)
    {
        var takes = string.Join(", ", WhatItTakesOf(path, chartFilters));
        var answer = Named(Get(path).Responses!["200"].Content!["application/json"].Schema!)!;
        var isAPage = answer.Fields.TryGetValue(RowsOfAPage, out var rows) && IsA(rows, JsonSchemaType.Array);
        return $"**`{path}`** {words}\n{(takes.Length > 0 ? $"- Takes: {takes}\n" : "")}- {(isAPage ? "A row" : "Answers")}: {string.Join(", ", FieldsOf(isAPage ? Named(rows!)! : answer))}";
    }

    private IEnumerable<string> WhatItTakesOf(string path, string[] chartFilters)
    {
        var parameters = ParametersOf(path);
        if (parameters.Skip(1).Take(chartFilters.Length).SequenceEqual(chartFilters))
            return [$"`{parameters[0]}`", "the chart filters", .. parameters.Skip(1 + chartFilters.Length).Select(name => $"`{name}`")];

        var hasVersionFilters = VersionFilters.All(parameters.Contains);
        var named = parameters.Where(name => !hasVersionFilters || !VersionFilters.Contains(name)).Select(name => $"`{name}`{InBrackets(WordsForAParameter.GetValueOrDefault($"{path} {name}") ?? WordsForAParameter.GetValueOrDefault(name))}");
        return hasVersionFilters ? named.Append("the version filters") : named;
    }

    private string[] ParametersOf(string path) =>
        Get(path).Parameters?.Where(parameter => parameter.In == ParameterLocation.Query).Select(parameter => parameter.Name!).ToArray() ?? [];

    private OpenApiOperation Get(string path) => site.Paths[path].Operations![HttpMethod.Get];

    private IEnumerable<string> FieldsOf(Shape shape, bool isInside = false)
    {
        foreach (var (field, holds) in shape.Fields)
        {
            var inner = Named(holds);
            var fields = inner == null || isInside ? null : $"{(IsA(holds, JsonSchemaType.Array) ? "each " : "")}{string.Join(", ", FieldsOf(inner, true))}";
            yield return $"`{field}`{(CanBeMissing(field, holds, inner != null, shape.Name) ? "?" : "")}{InBrackets(fields)}";
        }
    }

    private static bool CanBeMissing(string field, IOpenApiSchema holds, bool hasFields, string owner)
    {
        var isPlainText = IsA(holds, JsonSchemaType.String) && holds.Format == null;
        return SaysItCanBeMissing.IsMatch(holds.Description ?? "")
               || (IsA(holds, JsonSchemaType.Null) && !isPlainText && !IsA(holds, JsonSchemaType.Array) && !hasFields)
               || (MissingWithoutAWord.Contains(field) && (field, owner) != (GameTag, PlayerOnABoard));
    }

    private Shape? Named(IOpenApiSchema schema) => schema switch
    {
        OpenApiSchemaReference { Reference.Id: { } name } => new Shape(name, site.Components!.Schemas![name].Properties!),
        { AllOf: [var only, ..] } => Named(only),
        { Items: { } item } => Named(item),
        _ => null
    };

    private static bool IsA(IOpenApiSchema schema, JsonSchemaType type) => schema.Type?.HasFlag(type) == true;

    private static string InBrackets(string? words) => words == null ? "" : $" ({words})";

    private sealed record Shape(string Name, IDictionary<string, IOpenApiSchema> Fields);
}
