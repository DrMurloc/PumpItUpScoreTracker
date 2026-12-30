using Microsoft.AspNetCore.Components.Rendering;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.E2E.Storybook.Lab;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Services.PumbilityCalculator;

namespace ScoreTracker.Tests.E2E.Storybook.Site;

public sealed class Calculators : SitePart
{
    private const int HighestLevel = 25;

    private static readonly PumbilityCalculatorModel Model = PumbilityCalculatorModel.For(MixEnum.Phoenix2,
        new Dictionary<(ChartType, int), int> { [(ChartType.Single, HighestLevel)] = 1, [(ChartType.Double, HighestLevel)] = 1 });

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddContent(0, Draw.Box("div data-pc-page", All([
            Draw.Html("""<link rel="stylesheet" href="css/site.css" /><button type="button" data-pc-type-button="Single" aria-pressed="true">Singles</button> <button type="button" data-pc-type-button="Double" aria-pressed="false">Doubles</button>"""),
            .. Model.Types.Select(type => Element("div", Draw.Part<PumbilityValueTable>(("Model", Model), ("Type", type)), null, ("data-pc-type", type.Type), ("hidden", type.Type != ChartType.Single)))
        ])));
        builder.AddMarkupContent(1, """<script src="js/pumbility-calculator.js"></script>""");
    }
}
