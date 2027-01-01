using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.WebUtilities;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.E2E.Storybook.Lab;
using ScoreTracker.Web.Components.ChartList;

namespace ScoreTracker.Tests.E2E.Storybook.Site;

public sealed class FilterDrawers : SitePart
{
    private const string Drawer = "filters";

    private static readonly Guid Player = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private FilterDrawer _drawer = null!;
    private FilterAsOptions _page = null!;
    private MixEnum _mix = MixEnum.Phoenix2;
    private Guid? _player = Player;
    private int _heard;

    protected override void OnInitialized()
    {
        var asked = QueryHelpers.ParseQuery(Site.ToAbsoluteUri(Site.Uri).Query);
        if (asked.TryGetValue("Mix", out var mix)) _mix = Enum.Parse<MixEnum>($"{mix}");
        if (asked.ContainsKey("visitor")) _player = null;
        Show(asked.TryGetValue("Filter", out var filter) ? $"{filter}" : "");
    }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddContent(0, All(HidesAsTheSiteDoes, Draw.Part<FilterDrawerStyles>(), Draw.Box("p style=margin:0", Drawn), Draw.Box("b id=count", Draw.Words(_page.Count)), Draw.Box("code id=filter", Draw.Words(_page.Filter)), Draw.Box("i id=heard", Draw.Words(_heard)),
            Draw.Part<Button>(("id", "open"), ("Icon", IconName.Settings), ("Opens", Drawer), ("Count", _page.Conditions.Count), ("ChildContent", Draw.Words("Filters"))),
            Draw.Part<FilterDrawerSaid>(("Conditions", _page.Conditions), ("Mixes", new[] { _mix }), ("Opens", Drawer), ("OnOpen", Hears<FilterPart?>(part => { if (part == null) _ = _drawer.TurnToPqlAsync(); })),
                ("OnTakeOut", Hears<PqlHelpCondition>(condition => Show(condition.Without))), ("OnClear", Does(() => Show(""))))));
        builder.OpenComponent<FilterDrawer>(1);
        foreach (var (setting, value) in new (string, object?)[] { ("Id", Drawer), ("Mixes", new[] { _mix }), ("UserId", _player), ("Filter", _page.Filter), ("FilterChanged", Hears<string>(Hear)) }) builder.AddComponentParameter(2, setting, value);
        builder.AddComponentReferenceCapture(3, drawer => _drawer = (FilterDrawer)drawer);
        builder.CloseComponent();
        builder.AddMarkupContent(4, """<div style="height:3000px"></div>""");
    }

    private void Hear(string filter)
    {
        _heard++;
        Show(filter);
    }

    private void Show(string filter) => _page = FilteredSongs.Answer(new GetFilterOptionsQuery(_mix, _player, filter) { Open = [] });
}
