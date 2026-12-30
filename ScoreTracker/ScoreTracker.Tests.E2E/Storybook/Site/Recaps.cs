using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Http;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Tests.E2E.Storybook.Lab;
using ScoreTracker.Web.Components.Recaps;
using ScoreTracker.Web.Components.Recaps.Boards;
using ScoreTracker.Web.Components.Recaps.Frame;
using ScoreTracker.Web.Components.Recaps.Parts;
using ScoreTracker.Web.Components.Recaps.Year2026;
using ScoreTracker.Web.Components.Recaps.Year2026.Set;

namespace ScoreTracker.Tests.E2E.Storybook.Site;

[Route("/Lab/Recap")]
[Route("/Lab/Recap/{What}")]
public sealed class Recaps : ComponentBase
{
    public const string Waiting = "Waiting";
    public const string LongName = "LongName";
    public const string Private = "Private";
    public const string IsThere = "there-is-a-recap";

    private const string Head = """
                                <!DOCTYPE html>
                                <html lang="en-US"><head><meta charset="utf-8" /><meta name="viewport" content="width=device-width, initial-scale=1" /><title>A recap</title>
                                <link rel="stylesheet" href="/css/recap.css" /><style>:is(.opening, .people, .places, .ending, .sheet) > h2 { padding: 8rem 2rem 0; font-size: 12rem }</style><script type="module" src="/js/recap.js"></script></head><body>
                                """;

    private const string FarDown = """<div style="height:60rem"></div>""";
    private const string PartOfAPersonsPage = """<template data-part="badge"><p class="badge">Pump Mashter <span data-own></span></p></template>""";

    [CascadingParameter] private HttpContext Http { get; set; } = null!;

    [SupplyParameterFromQuery] private string? Behind { get; set; }

    [Parameter] public string What { get; set; } = "";

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        var isWaiting = What == Waiting && !Http.Request.Cookies.ContainsKey(IsThere);
        var recap = SampleRecaps.Of(What, isWaiting, Behind);
        if (Behind != null)
        {
            builder.AddContent(0, Draw.Part<CascadingValue<OpenedRecap>>(("Value", recap), ("IsFixed", true), ("ChildContent", PageBehind(recap))));
            return;
        }

        builder.AddMarkupContent(1, Head);
        builder.AddContent(2, Draw.Part<RecapFrame>(("Of", recap), ("ChildContent", isWaiting ? Slide("waiting", true, Title("t-waiting", "Nothing yet")) : Deck(recap))));
        builder.AddMarkupContent(3, "</body></html>");
    }

    private static RenderFragment Deck(OpenedRecap recap) => Draw.All(
        Slide("opening", true, Draw.Part<Underfoot>(("IsOnKeyboard", false)), Title("t-opening", "Your year")),
        Slide("people", false, Title("t-people", "Everybody under one flag"), Draw.Html("""<ul class="wall"><li>"""), Draw.Part<Door>(("To", "sh-people"), ("Says", "Everybody")), Draw.Html("</li></ul>")),
        Slide("places", false, Title("t-places", "Places"),
            Draw.Html("""<p><label>K-Pop <input type="radio" name="place" checked /></label> <label>Songs <input type="radio" name="place" /></label></p><button data-sheet="sh-boards#crew">Every board</button>""")),
        Draw.Part<YearInNumbers>(("Slide", recap.Deck.Numbers)),
        Draw.Part<TheWholeSet>(),
        Slide("ending", false, Title("t-ending", "One long title that says what the whole year was like"), Draw.Part<ShareButton>()),
        People, Person(SampleRecaps.Kestrel), Draw.Html(PartOfAPersonsPage), Draw.Part<BoardsSheet>(("Kinds", SampleRecaps.Boards(recap))));

    private static RenderFragment PageBehind(OpenedRecap recap) => recap.Behind == "sh-people" ? People
        : SampleRecaps.Everybody.FirstOrDefault(person => PersonDoor.AddressOf(person) == recap.Behind) is { } person ? Draw.All(Person(person), Draw.Html(PartOfAPersonsPage))
        : Draw.Part<PageBehind>(("Recap", recap));

    private static RenderFragment People => Draw.Part<RecapSheet>(("Name", "sh-people"), ("ChildContent", Draw.All(
        Title("t-sh-people", "People"), Draw.Html(FarDown), Draw.Html("""<div data-list>"""), Draw.Part<ThePeople>(), Draw.Html("</div>"), Draw.Html(FarDown))));

    private static RenderFragment Person(RecapPerson person) => Draw.Part<RecapSheet>(("Name", PersonDoor.Sheet), ("Key", person.Id),
        ("ChildContent", Draw.All(Title($"t-{PersonDoor.AddressOf(person)}", person.Name), Draw.Html("""<div class="badges" data-copy="badge" data-times="2"><i>49 of 718</i></div>"""))));

    private static RenderFragment Slide(string name, bool isFirst, params RenderFragment[] inside) =>
        Draw.Part<RecapSlide>(("Name", name), ("IsFirst", isFirst), ("ChildContent", Draw.All(inside)));

    private static RenderFragment Title(string id, string words) => Draw.Html($"""<h2 id="{id}" data-fit="{(words.Contains(' ') ? 2 : 1)}">{words}</h2>""");
}

internal sealed class ThePeople : RecapPart
{
    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddContent(0, Names(SampleRecaps.Known));
        builder.AddContent(1, Draw.Part<AndMore>(("Count", SampleRecaps.TheRest.Count), ("Page", "sh-people")));
        if (Recap.IsWhole) builder.AddContent(2, Names(SampleRecaps.TheRest));
    }

    private static RenderFragment Names(IEnumerable<RecapPerson> people) => Draw.All(people.Select(person => Draw.Part<PersonDoor>(("Of", person), ("ChildContent", Draw.Words(person.Name)))).ToArray());
}
