using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace ScoreTracker.Tests.ArchitectureTests;

/// <summary>
///     A text box is emptied by replacing it: give the element around it another <c>@key</c>, and the browser gets a new
///     one. But the old one has a last word. It says its text once more when it loses the focus, and Blazor goes on
///     hearing a replaced element until the browser has confirmed the draw without it. By then the component's fields are
///     the new box's, so a handler that writes to them puts the old words into the new box. A comment that was sent stood
///     in its box again that way, now and then: only when two draws reached the browser apart, which on localhost they
///     hardly ever do.
///     <para>
///         So a text box in an element with a <c>@key</c> hands its handlers the draw it's from. The key is a local, taken
///         while drawing, and every handler of the box names it:
///         <code>
///             var turn = _turn;
///             &lt;form @key="turn"&gt;&lt;textarea @bind:get="Text" @bind:set="text =&gt; HearAsync(turn, text)"&gt;&lt;/textarea&gt;&lt;/form&gt;
///         </code>
///         <c>HearAsync</c> then leaves out what isn't from <c>_turn</c> any more. A field as the key doesn't do: it has
///         moved on when the old box speaks. Nor does <c>@bind="_text"</c>, which writes without asking. In a list the
///         key is a local already, and <c>@bind="row.Name"</c> names it. The other way round it's the same: what a box
///         has heard, its <c>Typed</c>, is replaced only together with the box.
///     </para>
///     <para>
///         It's about boxes drawn by hand. A box of the library needs none of this from the page around it: what it has
///         heard goes with it, so its last word is no news. And it can't see whether a handler does anything with the
///         draw it's handed. The storybook's lab holds that for the comment box.
///     </para>
/// </summary>
public sealed class ReplacedBoxTests
{
    private const string TheCommentBox = "ScoreTracker/ScoreTracker.Components/Players/CommentBox.razor";

    private static readonly TimeSpan AMoment = TimeSpan.FromSeconds(1);

    private static readonly Regex Start = new(@"<(?<ends>/)?(?<name>[A-Za-z][\w.]*)", RegexOptions.None, AMoment);

    private static readonly Regex Key = new(@"\s@key=""@?\(*(?<of>\w*)", RegexOptions.None, AMoment);

    private static readonly Regex NotForText = new(@"\stype=""(?:checkbox|radio|file|range|hidden|color|button|submit|reset|image)""", RegexOptions.None, AMoment);

    private static readonly Regex Handler = new(@"\s(?<name>@bind(?::set)?|@on(?:change|input|writing|blur|focusout))=""(?<does>[^""]*)""", RegexOptions.None, AMoment);

    private static readonly Regex WhatItHeard = new(@"^\s*private Typed<.+?> (?<name>_\w+)(?: =|;)", RegexOptions.Multiline, AMoment);

    private static readonly HashSet<string> HoldNothing = new(StringComparer.Ordinal) { "input", "br", "img", "hr", "link", "meta", "source", "wbr" };

    [Fact]
    public void WhatAReplacedTextBoxStillSaysIsHeardAsItsOwn()
    {
        var boxes = UiSource.FilesAnywhere(".razor").SelectMany(file => BoxesIn(SourceTree.ReadAllText(file)).Select(box => (File: file, Box: box))).ToArray();
        Assert.Contains(boxes, found => found.File == TheCommentBox);

        var deaf = boxes.SelectMany(found => found.Box.WhatIsWrong().Select(wrong => $"{found.File}:{found.Box.Line}: {wrong}")).ToArray();

        Assert.True(deaf.Length == 0, "A text box that's replaced says its old text once more, into the new one's state. Take the key into a local while drawing, " +
                                      $"key by that, and name it in every handler of the box:{Environment.NewLine}{string.Join(Environment.NewLine, deaf)}");
    }

    [Fact]
    public void WhatABoxHasHeardIsReplacedOnlyWithTheBox()
    {
        Assert.Matches(WhatItHeard, SourceTree.ReadAllText(TheCommentBox));

        var alone = UiSource.FilesAnywhere(".razor").Select(file => (File: file, Text: SourceTree.ReadAllText(file))).Where(component => !BoxesIn(component.Text).Any())
            .SelectMany(component => WhatItHeard.Matches(component.Text).Select(field => $"{component.File}: {field.Groups["name"].Value}")).ToArray();

        Assert.True(alone.Length == 0, $"A Typed is readonly, or its box has a key and goes with it: the box would say its old text into the new one:{Environment.NewLine}{string.Join(Environment.NewLine, alone)}");
    }

    [Theory]
    [InlineData("""<form @key="_turn"><textarea @bind:get="Shown" @bind:set="HearAsync"></textarea></form>""", 1)]
    [InlineData("""<form @key="_turn"><textarea @bind:get="Shown" @bind:set="text => HearAsync(_turn, text)"></textarea></form>""", 1)]
    [InlineData("""<form @key="turn"><textarea @bind:get="Shown" @bind:set="HearAsync"></textarea></form>""", 1)]
    [InlineData("""<form @key="turn"><label @onwriting="HearWriting"><input type="text" @bind:get="Shown" @bind:set="text => HearAsync(turn, text)" /></label></form>""", 1)]
    [InlineData("""<input @key="_turn" @bind="_text" @bind:event="oninput" />""", 1)]
    [InlineData("""<form @key="@($"box-{_turn}")"><textarea @bind="_text"></textarea></form>""", 1)]
    [InlineData("""<div @key="@_turn"><p>Name</p><input @oninput="Hear" /></div>""", 1)]
    [InlineData("""<form @key="turn"><label @onwriting="writing => Hear(turn, writing)"><textarea @bind:get="Shown" @bind:set="text => HearAsync(turn, text)"></textarea></label></form>""", 0)]
    [InlineData("""@foreach (var row in _rows) {<li @key="row.Id"><input @bind="row.Name" /></li>}""", 0)]
    [InlineData("""<input type="text" @key="_was" value="" /><textarea @bind="_text"></textarea>""", 0)]
    [InlineData("""<div @key="_turn"><input type="checkbox" @onchange="Turn" /></div><textarea @bind="_text"></textarea>""", 0)]
    [InlineData("""<div @key="_turn"><TextField Label="Name" @bind-Value="_text" /></div>""", 0)]
    public void ItSeesTheBoxesThatWouldSpeakForAnother(string markup, int wrong)
    {
        Assert.Equal(wrong, BoxesIn(markup).SelectMany(box => box.WhatIsWrong()).Count());
    }

    private static IEnumerable<ReplacedBox> BoxesIn(string text)
    {
        var around = new List<(string Name, string Tag)>();
        foreach (Match start in Start.Matches(text))
        {
            var name = start.Groups["name"].Value;
            if (start.Groups["ends"].Success)
            {
                var opened = around.FindLastIndex(element => element.Name == name);
                if (opened >= 0) around.RemoveRange(opened, around.Count - opened);
                continue;
            }

            var tag = TagAt(text, start.Index);
            around.Add((name, tag));
            var keyed = around.FindLastIndex(element => Key.IsMatch(element.Tag));
            if (keyed >= 0 && (name == "textarea" || name == "input" && !NotForText.IsMatch(tag)))
                yield return new ReplacedBox(text.AsSpan(0, start.Index).Count('\n') + 1, Key.Match(around[keyed].Tag).Groups["of"].Value,
                    around.Skip(keyed).SelectMany(element => Handler.Matches(element.Tag)).Select(handler => (handler.Groups["name"].Value, handler.Groups["does"].Value)).ToArray());
            if (HoldNothing.Contains(name) || tag.EndsWith("/>", StringComparison.Ordinal)) around.RemoveAt(around.Count - 1);
        }
    }

    private static string TagAt(string text, int start)
    {
        var (end, isInQuotes) = (start, false);
        for (; end < text.Length && (isInQuotes || text[end] != '>'); end++)
            if (text[end] == '"')
                isInQuotes = !isInQuotes;
        return text[start..Math.Min(end + 1, text.Length)];
    }

    private sealed record ReplacedBox(int Line, string Key, IReadOnlyList<(string Name, string Does)> Handlers)
    {
        private bool IsKeyedByALocal => Key.Length > 0 && char.IsLower(Key[0]);

        public IEnumerable<string> WhatIsWrong() => Handlers.Where(handler => !IsKeyedByALocal || !Regex.IsMatch(handler.Does, $@"\b{Regex.Escape(Key)}\b", RegexOptions.None, AMoment))
            .Select(handler => IsKeyedByALocal ? $"{handler.Name}=\"{handler.Does}\" doesn't name {Key}, the draw it's from" : $"{handler.Name}=\"{handler.Does}\", and the key is {(Key.Length > 0 ? Key : "put together on the spot")}, no local taken while drawing");
    }
}
