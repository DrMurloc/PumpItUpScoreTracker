using System;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace ScoreTracker.Tests.ArchitectureTests;

/// <summary>
///     A button that starts work in the background sends a <c>PressCommand</c> with its name and its message. The run
///     log then knows when that work began and how it ended. A page that puts a message on the bus by itself starts
///     work nobody can follow: a crash of it looks like the crash of something nobody started.
/// </summary>
public sealed class PressedWorkTests
{
    private static readonly Regex TheBus = new(@"\bI(?:Bus|PublishEndpoint|MessageScheduler)\b", RegexOptions.Compiled);

    [Fact]
    [Trait("Verifies", "RUNLOG-001")]
    public void NoPagePutsAMessageOnTheBusByItself()
    {
        var files = UiSource.Files(".razor", ".cs");
        var found = files.Where(file => TheBus.IsMatch(SourceTree.ReadAllText(file))).ToArray();

        Assert.True(files.Count > 100, $"Only {files.Count} files read.");
        Assert.True(found.Length == 0,
            $"These name the bus. Send a PressCommand with the button's name and the message instead: {string.Join(", ", found)}");
    }
}
