using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.Localization;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Components;

internal sealed class ChartBubble : ComponentBase
{
    private BubbleGlow _glow;

    [Inject]
    private IStringLocalizer L { get; set; } = null!;

    [CascadingParameter]
    private IBubbleGlows? Glows { get; set; }

    [Parameter]
    [EditorRequired]
    public Chart Chart { get; set; } = null!;

    [Parameter]
    [EditorRequired]
    public MixEnum Mix { get; set; }

    [Parameter]
    public bool Off { get; set; }

    [Parameter]
    public bool IsNamed { get; set; }

    [Parameter]
    public bool IsRead { get; set; }

    [Parameter]
    public string? Height { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
    public IReadOnlyDictionary<string, object>? More { get; set; }

    public static RenderFragment Of(Chart chart, MixEnum mix, bool isOff = false) => Of(chart, mix, isOff, false, null, null);

    public static RenderFragment Of(ChartItem item) => Of(item.Chart, item.Mix, item.Off, false, null, null, item.IsOneOfManyMixes);

    public static RenderFragment Of(Chart chart, MixEnum mix, bool isOff, bool isRead, string? height, IReadOnlyDictionary<string, object>? more, bool isNamed = false) => builder =>
    {
        builder.OpenComponent<ChartBubble>(0);
        builder.AddMultipleAttributes(1, more!);
        builder.AddComponentParameter(2, nameof(Chart), chart);
        builder.AddComponentParameter(3, nameof(Mix), mix);
        builder.AddComponentParameter(4, nameof(Off), isOff);
        builder.AddComponentParameter(5, nameof(IsRead), isRead);
        builder.AddComponentParameter(6, nameof(Height), height);
        builder.AddComponentParameter(7, nameof(IsNamed), isNamed);
        builder.CloseComponent();
    };

    protected override async Task OnParametersSetAsync() => _glow = await Glows.OfAsync(Chart, Mix);

    protected override void BuildRenderTree(RenderTreeBuilder builder) => builder.AddContent(0, (Bubble.Of(Chart, Mix, _glow) with
    {
        Says = IsRead ? Bubble.AloudOf(Chart, Mix, L) : "", IsOff = Off, IsNamed = IsNamed, Style = Height, More = _glow.Reason(L) is { } reason ? new Dictionary<string, object>(More ?? new Dictionary<string, object>()) { ["data-tip"] = reason } : More
    }).Drawn(L));
}
