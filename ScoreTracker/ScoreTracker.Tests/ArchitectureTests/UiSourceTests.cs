using System;
using System.Linq;
using System.Xml.Linq;
using Xunit;

namespace ScoreTracker.Tests.ArchitectureTests;

/// <summary>
///     The ratchets on UI code read what <see cref="UiSource" /> lists: colors, live text boxes, masked fields, raw
///     errors, stylesheets and the tags that load them. They stay green over a project it leaves out, because they
///     never see it. So every project built with the SDK for Razor or for the web is on the list.
/// </summary>
public sealed class UiSourceTests
{
    [Fact]
    public void EveryProjectWithRazorInItIsRead()
    {
        var projects = SourceTree.Files()
            .Where(f => f.StartsWith("ScoreTracker/", StringComparison.Ordinal) &&
                        f.EndsWith(".csproj", StringComparison.Ordinal))
            .Where(f => XDocument.Parse(SourceTree.ReadAllText(f)).Root?.Attribute("Sdk")?.Value
                is "Microsoft.NET.Sdk.Razor" or "Microsoft.NET.Sdk.Web")
            .Select(f => f[..(f.LastIndexOf('/') + 1)]).ToArray();

        var problems = projects.Except(UiSource.Projects).Select(p => $"{p} isn't on the list, so no ratchet on UI code reads it")
            .Concat(UiSource.Projects.Except(projects).Select(p => $"{p} is on the list, and isn't a project with Razor in it"))
            .ToArray();
        Assert.True(problems.Length == 0,
            $"UiSource says what the ratchets on UI code read:{Environment.NewLine}{string.Join(Environment.NewLine, problems)}");
    }

    [Fact]
    public void TheScanReachesEachOfThem()
    {
        var files = UiSource.Files(".razor", ".cs");
        var unreached = UiSource.Projects.Where(p => !files.Any(f => f.StartsWith(p, StringComparison.Ordinal))).ToArray();

        Assert.True(unreached.Length == 0, $"The scan finds nothing in {string.Join(", ", unreached)}: it guards an empty set there.");
    }
}
