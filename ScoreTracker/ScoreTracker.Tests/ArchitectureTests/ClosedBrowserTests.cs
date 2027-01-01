using System;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace ScoreTracker.Tests.ArchitectureTests;

/// <summary>
///     A component that calls a script while it's taken away lets a browser go that left, and nothing else.
///     <para>
///         A browser that left answers such a call in two ways. Was it gone before the call, Blazor throws
///         <c>JSDisconnectedException</c>, which is no <c>JSException</c>. Did it leave during the call, the call
///         comes back as cancelled. Blazor writes either to the log as an unhandled error, and three quarters of
///         the error log of December 2026 was one panel that caught the wrong type. A script that fails throws
///         <c>JSException</c>: that one is never caught here, or nobody hears of it.
///     </para>
/// </summary>
public sealed class ClosedBrowserTests
{
    private const string TheBrowserLeft = "when (gone is JSDisconnectedException or OperationCanceledException)";

    private static readonly Regex Goodbye = new(@"^(?<in>[ ]*)public (?:async )?ValueTask DisposeAsync\(\)\s*(?<body>=>.*?;|\{.*?\n\k<in>\})", RegexOptions.Compiled | RegexOptions.Multiline | RegexOptions.Singleline);

    private static readonly Regex AScript = new(@"InvokeVoidAsync|InvokeAsync<|\.DisposeAsync\(\)|Unmount\(\)", RegexOptions.Compiled);

    private static readonly Regex ACatch = new(@"catch\b[^{]*", RegexOptions.Compiled);

    [Fact]
    [Trait("Verifies", "ISSUES-006")]
    public void AGoodbyeLetsOnlyABrowserGoThatLeft()
    {
        var goodbyes = UiSource.FilesAnywhere(".razor", ".cs")
            .SelectMany(file => Goodbye.Matches(SourceTree.ReadAllText(file)).Select(match => (File: file, Body: match.Groups["body"].Value)))
            .Where(each => AScript.IsMatch(each.Body)).ToArray();

        var wrong = goodbyes.Where(each => ACatch.Matches(each.Body).Select(match => match.Value.Trim()).ToArray() is not [var only] || !only.EndsWith(TheBrowserLeft, StringComparison.Ordinal)).Select(each => each.File).ToArray();

        Assert.NotEmpty(goodbyes);
        Assert.True(wrong.Length == 0, $"A DisposeAsync that calls a script has one catch, `catch (Exception gone) {TheBrowserLeft}`:\n{string.Join("\n", wrong)}");
    }
}
