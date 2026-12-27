using Microsoft.AspNetCore.Components;

namespace ScoreTracker.Components;

internal sealed record DrawnKey(string Look, string Words, string? Color)
{
    private const int Wide = 20;
    private const int Slim = 12;
    private const string ALine = """<path class="line" d="M1 6h18"/>""";

    private static readonly IReadOnlyDictionary<string, string> Pictures = new Dictionary<string, string>
    {
        ["line"] = ALine,
        ["dashed"] = ALine,
        ["step"] = """<path class="line" d="M1 9.5h6v-3.5h6v-3.5h6"/>""",
        ["area"] = """<path class="area" d="M1 11V6l6-2 6 1 6-4v10z"/><path class="line" d="M1 6l6-2 6 1 6-4"/>""",
        ["band"] = """<path class="band" d="M1 11V6l9-3 9-2v5l-9 3z"/>""",
        ["bar"] = """<rect x="0" y="1" width="11" height="10" rx="2"/>""",
        ["thin"] = """<rect x="0" y="4" width="11" height="4" rx="1.5"/>""",
        ["split"] = """<rect x="0" y="1" width="4.75" height="10" rx="1.5"/><rect x="6.25" y="1" width="4.75" height="10" rx="1.5"/>""",
        ["cap"] = """<rect x="0" y="1" width="11" height="3" rx="1.25"/><rect x="0" y="5.5" width="11" height="5.5" rx="1"/>""",
        ["rails"] = """<rect x="0" y="1" width="11" height="4.25" rx="1.25"/><rect x="0" y="6.75" width="11" height="4.25" rx="1.25"/>""",
        ["you"] = """<path class="diamond" d="M6 1l5 5-5 5-5-5z"/>""",
        ["faint"] = """<rect opacity=".2" x="0" y="1" width="11" height="10" rx="2"/>""",
        ["open"] = """<path class="open" d="M0 2h9v8H0z"/><path class="end" d="M10.5 2.75H19v6.5h-8.5"/>"""
    };

    private static readonly IReadOnlySet<string> AreSlim = new HashSet<string> { "bar", "thin", "split", "cap", "rails", "you", "faint" };

    public int Dash { get; init; }

    public int? Series { get; init; }

    public bool? On { get; init; }

    public bool IsSlim => AreSlim.Contains(Look);

    public RenderFragment Picture => builder =>
    {
        builder.OpenElement(0, "svg");
        builder.AddAttribute(1, "class", "mark");
        builder.AddAttribute(2, "viewBox", $"0 0 {(IsSlim ? Slim : Wide)} {Slim}");
        builder.AddAttribute(3, "aria-hidden", "true");
        builder.AddAttribute(4, "data-look", Look);
        builder.AddAttribute(5, "data-dash", Dash > 0 ? Dash : null);
        builder.AddAttribute(6, "style", $"--c:{InCss.Color(Color ?? "mix-primary")}");
        builder.AddMarkupContent(7, Pictures[Look]);
        builder.CloseElement();
    };
}
