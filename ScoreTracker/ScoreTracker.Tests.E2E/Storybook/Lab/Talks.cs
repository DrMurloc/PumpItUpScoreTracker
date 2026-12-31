using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using ScoreTracker.Components;
using ScoreTracker.Storybook;
using ScoreTracker.Web.Components.ChartDetails;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class Talks : LabPart
{
    private const int AtOnce = 6;

    private readonly SampleTalk _talk = new(new Dictionary<string, IReadOnlyList<CommentItem>>
    {
        [SampleComments.Public.Id] =
        [
            SampleComments.DrawnFeet, SampleComments.Shoes, SampleComments.TheLongest, SampleComments.By(SamplePlayers.Jonas, "Another: http://other.example.org/x", 2), .. SampleComments.AboutParadoxx.Take(5)
        ],
        [SampleComments.BayAreaPump.Id] = SampleComments.Reported, [SampleComments.Notes.Id] = SampleComments.YourNotes
    });

    private string _acts = "";
    private Audience _audience = SampleComments.Public;
    private CommentOrder _order = CommentOrder.Newest;
    private string? _readIn;
    private int _shown = AtOnce;
    private int _tries;
    private CommentNeeds _needs;
    private Guid? _cameFor;

    [Parameter]
    public CommentNeeds Needs { get; set; }

    [Parameter]
    public bool FromAReport { get; set; }

    [Parameter]
    public bool InChartDetails { get; set; }

    protected override void OnInitialized()
    {
        _needs = Needs;
        if (FromAReport) (_audience, _cameFor) = (SampleComments.BayAreaPump, SampleComments.HardPads.Id);
    }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddContent(0, Draw.Box("div style=height:4rem;overflow:hidden", Draw.All(Drawn, Draw.Box("p id=acts", Draw.Words(_acts)))));
        builder.AddContent(1, Draw.Part<Button>(("id", "come"), ("OnClick", EventCallback.Factory.Create(this, () => _cameFor = _cameFor == null ? SampleComments.HardPads.Id : null)), ("ChildContent", Draw.Words(_cameFor == null ? "Come for it" : "Move on"))));
        builder.AddContent(3, Draw.Part<Button>(("id", "open-chart"), ("Opens", "chart"), ("ChildContent", Draw.Words("Odin D23"))));
        builder.AddContent(4, Draw.Part<Dialog>(("Id", "chart"), ("Title", "Odin D23"), ("Closes", CloseRule.AskFirst), ("Ask", "Discard this comment?"), ("Flush", true), ("data-cd", InChartDetails ? "" : null), ("ChildContent", InItsPlace(Draw.Part<CommentThread>(
            ("Items", _talk.In(_audience, _order).Take(_shown).ToArray()), ("HasMore", _audience == SampleComments.Public && _shown == AtOnce), ("OnMore", EventCallback.Factory.Create(this, () => _shown += AtOnce)), ("You", SamplePlayers.Nightjar), ("Audiences", SampleComments.Yours), ("Audience", _audience),
            ("AudienceChanged", EventCallback.Factory.Create<Audience>(this, audience => _audience = audience)), ("Order", _order), ("OrderChanged", EventCallback.Factory.Create<CommentOrder>(this, order => _order = order)), ("Languages", SampleComments.Languages), ("ReadIn", _readIn),
            ("ReadInChanged", EventCallback.Factory.Create<string?>(this, language => _readIn = language)), ("Needs", _audience.IsNotes ? CommentNeeds.None : _needs), ("Reasons", SampleComments.Reasons), ("CameFor", _cameFor), ("OnAct", EventCallback.Factory.Create<CommentAct>(this, TakeAsync)))))));
    }

    private RenderFragment InItsPlace(RenderFragment thread) => !InChartDetails ? thread : Draw.All(Draw.Part<ChartDetailsStyles>(), Draw.Box("div class=cd-lead", Draw.Box("div style=height:20rem", Draw.Words("The video"))), Draw.Box("div class=cd-about", Draw.All(
        Draw.Html("""<div class="piu-tabs" role="tablist"><button type="button" role="tab" aria-selected="true">Comments</button></div>"""), Draw.Box("div class=cd-panel", Draw.Box("div class=cd-talk", thread)))));

    private async Task TakeAsync(CommentAct act)
    {
        await AnswerAsync();
        _acts += $"{act.Deed} {act.Text.Length}. ";
        if (act.Deed == CommentDeed.Post && ++_tries == 1) throw new RefusedException(SampleComments.Refused);
        _needs &= ~act.Needs;
        _talk.Take(act, _audience);
    }
}
