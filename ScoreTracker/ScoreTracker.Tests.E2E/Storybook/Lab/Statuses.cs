using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using ScoreTracker.Components;
using ScoreTracker.Storybook;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class Statuses : LabPart
{
    private static readonly DateTimeOffset Six = new(2026, 12, 24, 6, 0, 0, TimeSpan.Zero);

    private bool _isSlow;
    private bool _hasCrashed;
    private bool _isLater;
    private bool _isTurned;
    private DateTimeOffset _began;

    protected override void OnInitialized() => _began = DateTimeOffset.UtcNow;

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        var map = _isSlow ? SampleArcade.SlowDatabase : SampleArcade.Fine;
        builder.AddContent(0, Draw.Box("div style=height:6rem;overflow:hidden", Draw.All(Drawn, Press("slow", () => _isSlow = !_isSlow), Press("crash", () => _hasCrashed = true), Press("later", () => _isLater = true), Press("turn", () => _isTurned = true))));
        builder.AddContent(1, Draw.Box("div style=padding:1rem", Draw.Part<PartMap>(("id", "map"), ("Label", "How it’s doing"), ("Columns", map.Columns), ("Left", map.Left), ("Right", map.Right), ("Ground", map.Ground), ("Ties", map.Ties), ("Cause", map.Cause))));
        builder.AddContent(2, Draw.Box("div style=height:6rem;overflow:hidden", Draw.Part<WorkRun>(("id", "run"), ("State", _hasCrashed ? WorkState.Crashed : WorkState.Running), ("Started", _began), ("Usually", "10 to 25 min"), ("Took", TimeSpan.FromSeconds(30)), ("When", Draw.Words("9:57 AM")))));
        builder.AddContent(3, Draw.Part<HourTracks>(("id", "hours"), ("Label", "By the hour"), ("From", Six.AddHours(_isLater ? 1 : 0)), ("Hours", Enumerable.Range(_isLater ? 7 : 6, 4).Select(hour => new TrackHour($"{hour} to {hour + 1} AM", [$"{hour} timeouts{(_isLater ? " by now" : "")}", "restarted"])).ToArray()),
            ("Graphs", new HourGraph[] { new("Timeouts", Enumerable.Range(_isLater ? 7 : 6, 4).Select(hour => new AmountBar(hour)).ToArray()), new("Speed", Enumerable.Range(0, 4).Select(hour => hour == 1 ? null : new AmountBar(hour)).ToArray()) })));
        builder.AddContent(4, Draw.Box("ul class=piu-daylines", Lines(_isTurned ? ["token", "printer"] : ["printer", "token"])));
        builder.AddContent(5, Draw.Part<DayWall>(("id", "wall"), ("Label", "Every job"), ("Today", SampleArcade.Today), ("Groups", SampleArcade.EveryJob), ("Amounts", SampleArcade.WhatWentOn)));
    }

    private RenderFragment Press(string id, Action what) => Draw.Part<Button>(("id", id), ("OnClick", EventCallback.Factory.Create(this, what)), ("ChildContent", Draw.Words(id)));

    private RenderFragment Lines(string[] ids) => builder =>
    {
        foreach (var id in ids)
        {
            builder.OpenComponent<DayLine>(0);
            builder.SetKey(id);
            builder.AddComponentParameter(1, "id", id);
            builder.AddComponentParameter(2, "Title", $"Trouble with the {id}");
            builder.AddComponentParameter(3, "Days", new double[] { 0, 1, _isTurned ? 4 : 2 });
            builder.AddComponentParameter(4, "ChildContent", Draw.Words("What it means"));
            builder.CloseComponent();
        }
    };
}
