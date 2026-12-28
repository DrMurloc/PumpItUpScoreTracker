using System.Text.Json;
using System.Text.Json.Serialization;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Components;

internal sealed record AnswerInScript(int Answer, int Put, int Number, int At, string Inks, string Ahead, IReadOnlyList<int[]> Wrong)
{
    private static readonly JsonSerializerOptions AsTheScriptReadsIt = new(JsonSerializerDefaults.Web) { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

    public int? From { get; init; }

    public int? Cut { get; init; }

    public string? Letters { get; init; }

    public int? Caret { get; init; }

    public string? Lit { get; init; }

    public bool? Ran { get; init; }

    public bool? GoesOn { get; init; }

    public string Write() => JsonSerializer.Serialize(this, AsTheScriptReadsIt);

    public static string InksOf(IEnumerable<FilterPiece> pieces) => string.Join(' ', pieces.Select(piece => $"{CodeOf(piece)}{piece.Text.Length}"));

    private static char CodeOf(FilterPiece piece) => piece.Ink switch
    {
        FilterInk.Space => '_',
        FilterInk.Field => 'f',
        FilterInk.Sign => 'g',
        FilterInk.Value => 'v',
        FilterInk.Joiner => 'j',
        FilterInk.Bracket => 'b',
        FilterInk.Unknown => 'u',
        FilterInk.Level => piece.Side switch
        {
            ChartTypeCategory.Single => 's',
            ChartTypeCategory.Double => 'd',
            ChartTypeCategory.CoOp => 'c',
            _ => 'l'
        },
        _ => 'w'
    };
}
