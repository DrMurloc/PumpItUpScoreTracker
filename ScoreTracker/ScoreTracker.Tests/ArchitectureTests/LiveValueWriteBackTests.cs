using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace ScoreTracker.Tests.ArchitectureTests;

/// <summary>
///     Live-value write-back ratchet (comment-box fix, 2026-10-18): a raw <c>&lt;input&gt;</c> or
///     <c>&lt;textarea&gt;</c> that the circuit hears on every keystroke binds with <c>@bind</c>,
///     never <c>value="@x"</c> beside a hand-written <c>@oninput</c>.
///     <para>
///         Only <c>@bind</c> marks the input handler as updating the <c>value</c> attribute, which
///         is what lets the renderer patch its last render to the text the browser already has
///         before diffing. The hand-rolled pair has no such mark, so every keystroke's render
///         writes that keystroke's text back into the field — one round trip late, over whatever
///         was typed since. On a real connection the chart comment box lost keys and split what
///         survived between two copies of the text; on localhost the stale value IS the current
///         one, so nothing ever looked wrong. A range slider fails the same way, which is UX rule
///         12 (docs/UX-GUIDELINES.md). MudBlazor fields are not scanned: their own focus guard
///         already refuses the write-back.
///     </para>
///     <para>
///         The allowlist is the debt when the rule landed. Counts may only go DOWN.
///     </para>
/// </summary>
public sealed class LiveValueWriteBackTests
{
    private static readonly Regex HandRolledValue = new(@"\svalue\s*=\s*""?@", RegexOptions.Compiled);

    private static readonly IReadOnlyDictionary<string, int> Allowance = new Dictionary<string, int>();

    [Fact]
    public void LiveInputsNeverWriteTheirOwnValueBack()
    {
        var found = new Dictionary<string, List<int>>();

        foreach (var file in UiSource.Files(".razor"))
        {
            var text = SourceTree.ReadAllText(file);
            foreach (var (tag, line) in UiSource.OpenTags(text, "<input").Concat(UiSource.OpenTags(text, "<textarea")))
            {
                if (!tag.Contains("@oninput", StringComparison.Ordinal)) continue;
                if (!HandRolledValue.IsMatch(tag)) continue;

                if (!found.TryGetValue(file, out var lines)) found[file] = lines = new List<int>();
                lines.Add(line);
            }
        }

        var violations = new List<string>();
        foreach (var (file, lines) in found)
        {
            var allowed = Allowance.GetValueOrDefault(file);
            if (lines.Count <= allowed) continue;
            violations.Add($"{file}:{string.Join(",", lines)}: an input the circuit hears on every keystroke " +
                           "binds with @bind=\"x\" @bind:event=\"oninput\" (a slider: the RangeSlider pattern), " +
                           "not value=\"@x\" beside @oninput — the hand-rolled pair writes each keystroke's " +
                           "value back one round trip late and eats whatever was typed since");
        }

        foreach (var (file, allowed) in Allowance)
        {
            var now = found.GetValueOrDefault(file)?.Count ?? 0;
            if (now < allowed)
                violations.Add($"{file}: down to {now} from an allowance of {allowed} — lower its entry " +
                               "(or remove it) so the debt cannot creep back");
        }

        Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
    }
}
