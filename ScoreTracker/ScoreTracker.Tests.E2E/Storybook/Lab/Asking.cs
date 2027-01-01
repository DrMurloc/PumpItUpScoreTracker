using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using ScoreTracker.Components;
using ScoreTracker.Storybook;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class Asking : LabPart
{
    private readonly List<string> _typed = [];

    private string _text = "";
    private string? _on;

    private int Count => SampleSongs.All.Count(song => $"{song.Name} {song.Artist}".Contains(_text, StringComparison.OrdinalIgnoreCase));

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddContent(0, Draw.Box("div style=height:6rem;overflow:hidden", Draw.All(Drawn, Draw.Box("p id=typed style=margin:0", Draw.Words(string.Join(" | ", _typed))), Draw.Box("p id=on style=margin:0", Draw.Words(_on ?? "none")))));
        builder.AddContent(1, Draw.Part<SearchLine>(("id", "line"), ("Of", ListOf.Songs), ("Count", Count), ("Value", _text), ("Where", "NX to Fiesta 2"), ("Meant", _text == "odim" ? "Odin" : null), ("ValueChanged", EventCallback.Factory.Create<string>(this, TypeAsync))));
        builder.AddContent(2, Draw.Part<QuickFilters>(("id", "quick"), ("ChildContent", Draw.All([.. SampleQuick.Five.Select(Quick), Quick(new SampleQuick("Nothing", 0, 0))]))));
    }

    private RenderFragment Quick(SampleQuick quick) => Draw.Part<QuickFilter>(("Label", quick.Words), ("Charts", quick.Charts), ("Songs", quick.Songs), ("On", _on == quick.Words), ("OnChanged", EventCallback.Factory.Create<bool>(this, on => _on = on ? quick.Words : null)));

    private async Task TypeAsync(string text)
    {
        _typed.Add(text.Length == 0 ? "nothing" : text);
        _text = text;
        await AnswerAsync();
    }
}

public sealed class QuickInNineLanguages : LabPart
{
    private static readonly int[] Charts = [1090, 1300, 1040, 7080, 3120];

    private static readonly IReadOnlyDictionary<string, string[]> Words = new Dictionary<string, string[]>
    {
        ["en-US"] = ["New in v1.03.0", "Uprated from Phoenix", "Downrated from Phoenix", "Not passed", "Passed"],
        ["en-ZW"] = ["Grgl mrp v1.03.0", "Morglmr romurg Phoenix", "Glublmr romurg Phoenix", "Murm rglplgl", "Rglplgl"],
        ["es-ES"] = ["Nuevos en v1.03.0", "Suben desde Phoenix", "Bajan desde Phoenix", "No pasado", "Pasado"],
        ["es-MX"] = ["Nuevos en v1.03.0", "Subieron vs. Phoenix", "Bajaron vs. Phoenix", "No pasado", "Pasado"],
        ["fr-FR"] = ["Nouveautés v1.03.0", "Montés vs Phoenix", "Descendus vs Phoenix", "Non passé", "Passé"],
        ["it-IT"] = ["Nuovo in v1.03.0", "Salito da Phoenix", "Sceso da Phoenix", "Non passato", "Passato"],
        ["ja-JP"] = ["v1.03.0で追\u2060加", "Phoenixか\u2060ら\u2060昇\u2060格", "Phoenixか\u2060ら\u2060降\u2060格", "未クリア", "クリア済み"],
        ["ko-KR"] = ["v1.03.0 신규", "Phoenix 대비 상향", "Phoenix 대비 하향", "미클리어", "클리어"],
        ["pt-BR"] = ["Novos na v1.03.0", "Subiram do Phoenix", "Desceram do Phoenix", "Sem pass", "Com pass"]
    };

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        foreach (var (language, words) in Words)
            builder.AddContent(0, Draw.Box($"div lang={language} style=margin-bottom:1rem", Draw.Part<QuickFilters>(("ChildContent", Draw.All(words.Zip(Charts, (asks, charts) => Draw.Part<QuickFilter>(("Label", asks), ("Charts", charts))).ToArray())))));
    }
}
