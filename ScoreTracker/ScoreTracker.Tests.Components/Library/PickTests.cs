using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Storybook;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class PickTests : ComponentTestBase
{
    private const string Away = "The database is away.";

    private static readonly Choice<string>[] Periods = [new("d", "Daily"), new("w", "Weekly")];

    public PickTests()
    {
        this.RenderInteractive();
    }

    public static TheoryData<string, bool> EveryPart
    {
        get
        {
            var data = new TheoryData<string, bool>();
            foreach (var part in new[] { "Segmented", "ChoiceChips", "All", "ChoiceCards", "Switch", "Checkbox", "Select", "MixPicker", "RangeSlider", "Tabs", "PicturePick", "RadioList", "LineBoard", "A pull", "StatPicks", "DayBars", "FaceField", "LightMap", "LightMapInside", "SessionStrip", "LevelMap", "Odds", "GradeGoals", "MixBar", "You", "QuickFilter" })
                foreach (var atOnce in new[] { true, false }) data.Add(part, atOnce);
            return data;
        }
    }

    [Theory]
    [Trait("Verifies", "LIB-016")]
    [MemberData(nameof(EveryPart))]
    public async Task ASaveThatBreaksIsHeardByThePage(string part, bool atOnce)
    {
        var page = RenderComponent<ErrorBoundary>(p => p.Add(b => b.ChildContent, One(part, atOnce)).Add(b => b.ErrorContent, error => builder => builder.AddContent(0, error.Message)));

        await PickAsync(page, part);

        page.WaitForAssertion(() => Assert.Equal(Away, page.Markup));
    }

    private static Task PickAsync(IRenderedFragment page, string part) => part switch
    {
        "Segmented" or "ChoiceCards" => page.FindAll("input")[1].ChangeAsync(new ChangeEventArgs { Value = "Weekly" }),
        "All" => page.Find(".all > button").ClickAsync(new MouseEventArgs()),
        "Select" => page.Find("select").ChangeAsync(new ChangeEventArgs { Value = "Weekly" }),
        "MixPicker" => page.Find("select").ChangeAsync(new ChangeEventArgs { Value = "XX" }),
        "RangeSlider" => page.Find("input").ChangeAsync(new ChangeEventArgs { Value = "65" }),
        "Tabs" => page.FindAll("[role=tab]")[1].ClickAsync(new MouseEventArgs()),
        "PicturePick" => page.FindAll("input")[1].ChangeAsync(new ChangeEventArgs { Value = "Fair Game" }),
        "GradeGoals" => page.FindAll("input")[1].ChangeAsync(new ChangeEventArgs { Value = "rival" }),
        "RadioList" => page.FindAll("input")[1].ChangeAsync(new ChangeEventArgs { Value = "1" }),
        "A pull" => page.Find(".ends").TriggerEventAsync("onswitched", new SwitchedEventArgs { Ids = ["d", "w"], On = false }),
        "LightMap" => page.Find("[data-hears]").TriggerEventAsync("onlightpicked", new LightPickedEventArgs { Number = 1, To = "ca" }),
        "LightMapInside" => page.Find("[data-hears]").TriggerEventAsync("onlightpicked", new LightPickedEventArgs { Number = 1, Inside = "europe" }),
        "LevelMap" => page.Find("[data-hears]").TriggerEventAsync("onlevelspicked", new LevelsPickedEventArgs { Number = 1, To = "s21" }),
        "MixBar" or "You" => page.Find("[data-hears]").TriggerEventAsync("onmixeslooked", new MixesLookedEventArgs { Number = 1, To = part == "You" ? "You XX" : "Nx" }),
        "Odds" => page.Find("[data-hears]").TriggerEventAsync("onoddspicked", new OddsPickedEventArgs { Folder = "s21", By = 1 }),
        "StatPicks" or "DayBars" or "FaceField" or "SessionStrip" => page.Find("[data-hears]").TriggerEventAsync("onlightpicked", new LightPickedEventArgs { Number = 1, To = part == "StatPicks" ? "w" : "0" }),
        _ => page.Find("input").ChangeAsync(new ChangeEventArgs { Value = true })
    };

    private RenderFragment One(string part, bool atOnce) => part switch
    {
        "Segmented" => Drawn<Segmented<string>>(("Items", Periods), ("Value", "d"), ("ValueChanged", Breaks<string>(atOnce))),
        "ChoiceChips" => Drawn<ChoiceChips<string>>(("Items", Periods), ("ValuesChanged", Breaks<IReadOnlySet<string>>(atOnce))),
        "All" => Drawn<ChoiceChips<string>>(("Items", Periods), ("All", "All 2"), ("ValuesChanged", Breaks<IReadOnlySet<string>>(atOnce))),
        "ChoiceCards" => Drawn<ChoiceCards<string>>(("Items", Periods), ("Value", "d"), ("ValueChanged", Breaks<string>(atOnce))),
        "Switch" => Drawn<Switch>(("ValueChanged", Breaks<bool>(atOnce))),
        "Checkbox" => Drawn<Checkbox>(("ValueChanged", Breaks<bool>(atOnce))),
        "Select" => Drawn<Select<string>>(("Items", Periods), ("Value", "d"), ("ValueChanged", Breaks<string>(atOnce))),
        "MixPicker" => Drawn<MixPicker>(("Mixes", Mixes.All), ("Value", MixEnum.Phoenix2), ("ValueChanged", Breaks<MixEnum?>(atOnce))),
        "RangeSlider" => Drawn<RangeSlider>(("Min", 0.0), ("Max", 100.0), ("Value", new NumberSpan(60)), ("ValueChanged", Breaks<NumberSpan>(atOnce))),
        "PicturePick" => Drawn<PicturePick>(("Art", ArtKind.Plate), ("Mix", MixEnum.Phoenix2), ("ValueChanged", Breaks<string?>(atOnce))),
        "GradeGoals" => Drawn<GradeGoals>(("Goals", SampleGoals.AfterAPass), ("Mix", MixEnum.Phoenix2), ("ValueChanged", Breaks<string>(atOnce))),
        "RadioList" => Drawn<RadioList<string>>(("Items", Periods), ("Value", "d"), ("ValueChanged", Breaks<string>(atOnce))),
        "LineBoard" or "A pull" => Drawn<LineBoard>(("ChildContent", (RenderFragment)Ends), ("OnSwitch", Breaks<SwitchedLines>(atOnce))),
        "StatPicks" => Drawn<StatPicks<string>>(("Items", Periods), ("Value", "d"), ("ValueChanged", Breaks<string>(atOnce))),
        "DayBars" => Drawn<DayBars>(("Days", SampleLights.Days()), ("ValueChanged", Breaks<int?>(atOnce))),
        "FaceField" => Drawn<FaceField<SampleMember>>(("Players", SampleLights.FourFriends), ("OnPick", Breaks<SampleMember>(atOnce))),
        "LevelMap" => Drawn<LevelMap>(("Mix", MixEnum.Phoenix2), ("Folders", SampleLevels.Of(MixEnum.Phoenix2)), ("LitChanged", Breaks<IReadOnlySet<Folder>>(atOnce))),
        "MixBar" => Drawn<MixBar>(("Mix", MixEnum.XX), ("Counts", SampleMixes.Charts), ("Looked", new[] { MixEnum.XX }), ("OnLook", Breaks<MixLook>(atOnce))),
        "You" => Drawn<MixBar>(("Mix", MixEnum.XX), ("Counts", SampleMixes.Charts), ("Passed", SampleMixes.Passed), ("Looked", new[] { MixEnum.XX }), ("YouChanged", Breaks<bool>(atOnce))),
        "QuickFilter" => Drawn<QuickFilter>(("Charts", 7), ("OnChanged", Breaks<bool>(atOnce))),
        "Odds" => Drawn<LevelMap>(("Mix", MixEnum.Phoenix2), ("Folders", SampleLevels.Of(MixEnum.Phoenix2)), ("Lit", SampleLevels.S(20, 22)), ("Spread", CardSpread.Odds), ("OddsChanged", Breaks<IReadOnlyDictionary<Folder, int>>(atOnce))),
        "SessionStrip" => Drawn<SessionStrip>(("Bars", SampleSessions.Forty.Bars), ("Value", 39), ("ValueChanged", Breaks<int>(atOnce))),
        "LightMap" => Drawn<LightMap>(("Places", SampleMap.Week), ("World", SampleMap.Everybody), ("Legend", SampleMap.Legend), ("ValueChanged", Breaks<string?>(atOnce))),
        "LightMapInside" => Drawn<LightMap>(("Places", SampleMap.Week), ("World", SampleMap.Everybody), ("Legend", SampleMap.Legend), ("InsideChanged", Breaks<string?>(atOnce))),
        _ => Drawn<Tabs>(("Items", new TabItem[] { new("Scores", "scores"), new("Comments", "comments") }), ("ChildContent", (RenderFragment<string>)(key => builder => builder.AddContent(0, key))), ("ValueChanged", Breaks<string>(atOnce)))
    };

    private static void Ends(RenderTreeBuilder builder)
    {
        foreach (var period in Periods)
        {
            builder.OpenComponent<LineEnd>(0);
            builder.AddComponentParameter(1, "Id", period.Value);
            builder.AddComponentParameter(2, "Label", period.Words);
            builder.AddComponentParameter(3, "Off", true);
            builder.CloseComponent();
        }
    }

    private static RenderFragment Drawn<T>(params (string Setting, object Value)[] settings) where T : IComponent => builder =>
    {
        builder.OpenComponent<T>(0);
        builder.AddComponentParameter(1, "Label", "Period");
        foreach (var (setting, value) in settings) builder.AddComponentParameter(2, setting, value);
        builder.CloseComponent();
    };

    private EventCallback<T> Breaks<T>(bool atOnce) => EventCallback.Factory.Create<T>(this, async _ =>
    {
        if (!atOnce) await Task.Delay(1);
        throw new InvalidOperationException(Away);
    });
}
