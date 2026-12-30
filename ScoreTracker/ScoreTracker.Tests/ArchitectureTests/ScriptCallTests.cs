using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace ScoreTracker.Tests.ArchitectureTests;

/// <summary>
///     A script calls the server by a method's name, in quotes: <c>server.invokeMethodAsync('Turn', …)</c>. Take the
///     <c>[JSInvokable]</c> off that method, or give it another name, and everything still compiles, the component tests
///     still call it directly, the storybook's pages still answer with a method of their own, and on the site the press
///     does nothing. So every name a script calls has a public <c>[JSInvokable]</c> method, in a component that hands
///     scripts a way back to itself: the one that loads the script, where one does, and any of them for a script that
///     App.razor or a page's own tag loads.
///     <para>
///         It reads the names that stand in quotes after <c>invokeMethodAsync</c>, or after the <c>tell</c> and
///         <c>ask</c> through which the randomizer's two scripts hand them on. It can't see a name that comes from the server
///         (the <c>does</c> of a message, which <c>Toasts</c> writes with <c>nameof</c>) or one put together in the
///         script, whether the arguments fit, or which component's reference a script was handed when several have a
///         method of that name.
///     </para>
/// </summary>
public sealed class ScriptCallTests
{
    private static readonly TimeSpan AMoment = TimeSpan.FromSeconds(1);

    private static readonly Regex Call = new(@"\binvokeMethodAsync\('(?<name>\w+)'", RegexOptions.None, AMoment);

    private static readonly Regex CallHandedOn = new(@"\b(?:invokeMethodAsync|tell|ask)\('(?<name>\w+)'", RegexOptions.None, AMoment);

    private static readonly Regex Answer = new(@"\[JSInvokable\]\s+public\s+(?:async\s+)?[\w<>?]+\s+(?<name>\w+)\(", RegexOptions.None, AMoment);

    [Fact]
    public void EveryNameAScriptCallsIsAMethodThatAnswersScripts()
    {
        var calls = UiSource.FilesAnywhere(".js").ToDictionary(script => script, script => CallsIn(SourceTree.ReadAllText(script)));
        var components = UiSource.FilesAnywhere(".razor", ".cs").Select(file => new Component(Path.GetFileName(file).Split('.')[0], SourceTree.ReadAllText(file)))
            .Where(component => component.Text.Contains("DotNetObjectReference.Create(", StringComparison.Ordinal)).ToArray();
        Assert.Contains("Turn", calls["ScoreTracker/ScoreTracker/wwwroot/js/tool-page.js"]);
        Assert.Contains("Shut", calls["ScoreTracker/ScoreTracker/wwwroot/js/tournament.js"]);
        Assert.Contains("Unfold", calls["ScoreTracker/ScoreTracker/wwwroot/js/chart-randomizer.js"]);
        Assert.Contains("Forget", calls["ScoreTracker/ScoreTracker.Components/wwwroot/feedback.js"]);

        var unanswered = calls.SelectMany(script => script.Value.Except(ListenersTo(script.Key, components).SelectMany(listener => listener.Answers)).Select(name => $"{script.Key} calls '{name}'"));

        Assert.True(!unanswered.Any(), $"No component that listens to the script has a public [JSInvokable] method of that name:{Environment.NewLine}{string.Join(Environment.NewLine, unanswered)}");
    }

    private static string[] CallsIn(string script) => (script.Contains("invokeMethodAsync(what,", StringComparison.Ordinal) ? CallHandedOn : Call).Matches(script).Select(call => call.Groups["name"].Value).Distinct().ToArray();

    private static IReadOnlyList<Component> ListenersTo(string script, IReadOnlyList<Component> components)
    {
        var loads = components.Where(component => component.Text.Contains($"/{Path.GetFileName(script)}\"", StringComparison.Ordinal)).ToArray();
        return loads.Length == 0 ? components : components.Where(component => loads.Contains(component) || loads.Any(one => component.Text.Contains($"\"import\", {one.Name}.Script)", StringComparison.Ordinal))).ToArray();
    }

    private sealed record Component(string Name, string Text)
    {
        public IEnumerable<string> Answers => Answer.Matches(Text).Select(method => method.Groups["name"].Value);
    }
}
