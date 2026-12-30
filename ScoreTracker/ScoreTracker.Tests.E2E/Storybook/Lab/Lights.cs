using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using ScoreTracker.Components;
using ScoreTracker.Storybook;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class Lights : LabPart
{
    private readonly List<string> _days = [];

    private int _putOff;
    private int _session = SampleSessions.Forty.Last;
    private int _more;
    private bool _asks = true;
    private SampleStat _stat;
    private int? _ago;
    private string _picked = SampleLights.Crowd[0].Player.Name;

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddContent(0, Draw.Box("div style=height:12rem;overflow:hidden", Draw.All(Drawn, Holds("stats", _stat), Holds("days", _ago?.ToString() ?? "now"), Holds("heard", string.Join(" ", _days)), Holds("faces", _picked), Holds("asks", _putOff), Holds("session", _session))));
        builder.AddContent(1, Press("more", "Bigger numbers", () => _more = 100_000));
        builder.AddContent(2, Press("back", "Back to today", () => _ago = 0));
        builder.AddContent(3, Draw.Part<StatPicks<SampleStat>>(("id", "stats"), ("Label", "stats"), ("Items", Numbers), ("Value", _stat), ("ValueChanged", Hears<SampleStat>(stat => _stat = stat))));
        builder.AddContent(4, Draw.Part<DayBars>(("id", "days"), ("Days", SampleLights.Days()), ("Today", SampleLights.Today), ("Value", _ago), ("ValueChanged", Hears<int?>(Hear))));
        builder.AddContent(5, Draw.Part<StatPicks<SampleStat>>(("id", "own-stats"), ("Label", "own stats"), ("Items", SampleLights.Week)));
        builder.AddContent(6, Draw.Part<DayBars>(("id", "own-days"), ("Days", SampleLights.Days()), ("Today", SampleLights.Today)));
        builder.AddContent(9, Draw.Part<SessionStrip>(("id", "strip"), ("Bars", SampleSessions.Forty.Bars), ("Value", _session), ("Label", "Which session is shown"), ("ValueChanged", Hears<int>(at => _session = at))));
        if (_asks)
            builder.AddContent(7, Draw.Part<AskBar>(("id", "ask"), ("Title", "Where in the United States?"), ("CanWait", true), ("ChildContent", Draw.Words("Pick your state, and your light goes on there.")),
                ("Action", Draw.Part<Button>(("Kind", Kind.Primary), ("Size", Size.Small), ("ChildContent", Draw.Words("Set your state")))), ("OnNotNow", EventCallback.Factory.Create(this, PutOff))));
        builder.AddContent(8, Draw.Part<FaceField<SampleMember>>(("id", "faces"), ("Players", SampleLights.CrowdOn(_stat, _ago, SampleLights.Crowd.First(member => member.Player.Name == _picked))), ("Earned", SampleLights.Many(_stat)), ("OnPick", Hears<SampleMember>(member => _picked = member.Player.Name))));
    }

    private Choice<SampleStat>[] Numbers => SampleLights.Week.Select(item => item with { Figure = _more == 0 ? item.Figure : $"+{_more:N0}" }).ToArray();

    private static RenderFragment Holds(string id, object holds) => Draw.Box($"p id={id}-holds style=margin:0", Draw.Words(holds));

    private RenderFragment Press(string id, string words, Action press) => Draw.Part<Button>(("OnClick", EventCallback.Factory.Create(this, press)), ("id", id), ("ChildContent", Draw.Words(words)));

    private EventCallback<T> Hears<T>(Action<T> hear) => EventCallback.Factory.Create(this, hear);

    private void Hear(int? ago)
    {
        _ago = ago;
        _days.Add(ago?.ToString() ?? "now");
    }

    private void PutOff()
    {
        _putOff++;
        _asks = false;
    }
}
