using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Storybook;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class MixBars : LabPart
{
    private readonly List<string> _heard = [];

    private IReadOnlyList<MixEnum> _looked = [MixEnum.Phoenix2];
    private string _list = "";
    private int _stopped;
    private bool _isYou;
    private bool _isSearched;

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddContent(0, Draw.Box("div style=height:20rem;overflow:hidden", Draw.All(Drawn, Holds("heard", string.Join(" | ", _heard)), Holds("list", _list), Holds("stopped", _stopped), Holds("looked", Codes(_looked)), Holds("you", _isYou))));
        builder.AddContent(1, Draw.Part<MixBar>(("id", "bar"), ("Mix", MixEnum.Phoenix2), ("Counts", _isSearched ? SampleMixes.Found : SampleMixes.Charts), ("Passed", SampleMixes.Passed), ("Looked", _looked), ("You", _isYou), ("Since", 1999),
            ("MixHref", (Func<MixEnum, string>)(mix => $"#{mix}")), ("OnLook", EventCallback.Factory.Create<MixLook>(this, LookAsync)), ("YouChanged", EventCallback.Factory.Create<bool>(this, isYou => _isYou = isYou))));
        builder.AddContent(2, Press("search", "Search", () => _isSearched = true));
        builder.AddContent(3, Press("all", "All Mixes", () => _looked = Mixes.All));
        builder.AddMarkupContent(4, """<button id="after">After</button><div style="height:3000px"></div>""");
    }

    private async Task LookAsync(MixLook look)
    {
        _heard.Add($"{Codes(look.Mixes)}{(look.IsResting ? " rests" : "")}");
        if (look.Mixes.SequenceEqual(_looked)) return;
        _looked = look.Mixes;
        try
        {
            await AnswerAsync().WaitAsync(look.Until);
        }
        catch (OperationCanceledException)
        {
            _stopped++;
            throw;
        }

        _list = Codes(look.Mixes);
    }

    private static string Codes(IReadOnlyList<MixEnum> mixes) => mixes.Count == 1 ? $"{mixes[0]}" : $"{mixes[0]}-{mixes[^1]}";

    private static RenderFragment Holds(string id, object holds) => Draw.Box($"p id={id} style=margin:0", Draw.Words(holds));

    private RenderFragment Press(string id, string words, Action press) => Draw.Part<Button>(("OnClick", EventCallback.Factory.Create(this, press)), ("id", id), ("ChildContent", Draw.Words(words)));
}
