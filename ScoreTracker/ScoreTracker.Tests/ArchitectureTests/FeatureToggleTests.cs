using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace ScoreTracker.Tests.ArchitectureTests;

/// <summary>
///     Only the toggle code itself names a state, so every gate asks "is this on for this person?" and a new kind of
///     viewer, a beta community, changes one place.
/// </summary>
public sealed class FeatureToggleTests
{
    private static readonly HashSet<string> MayNameAState = new(StringComparer.Ordinal)
    {
        "ScoreTracker/ScoreTracker.Domain/Models/FeatureState.cs",
        "ScoreTracker/ScoreTracker.Domain/Records/FeatureToggleRecord.cs",
        "ScoreTracker/ScoreTracker.Domain/SecondaryPorts/IFeatureToggleRepository.cs",
        "ScoreTracker/ScoreTracker.Data/Repositories/EFFeatureToggleRepository.cs",
        "ScoreTracker/ScoreTracker.Application/Commands/SetFeatureStateCommand.cs",
        "ScoreTracker/ScoreTracker/Pages/Admin/Toggles.razor"
    };

    private static readonly Regex ShippedSource = new(
        @"^ScoreTracker/(?!ScoreTracker\.(?:Tests|ExplorationTests|AppHost)|ScoreTracker\.Data/Migrations/).*\.(?:cs|razor|cshtml)$",
        RegexOptions.Compiled);

    [Fact]
    public void OnlyTheToggleCodeNamesAState()
    {
        var files = SourceTree.Files().Where(f => ShippedSource.IsMatch(f)).ToList();
        var violations = files
            .Where(f => !MayNameAState.Contains(f) && Regex.IsMatch(SourceTree.ReadAllText(f), @"\bFeatureState\b"))
            .Select(f => $"{f} names a FeatureState. A gate asks FeatureGate.IsOn, or IFeatureToggleReader.IsOnFor outside a page.")
            .ToList();

        Assert.True(files.Count > 1000, $"Only {files.Count} files scanned: the scan no longer sees the code.");
        Assert.True(MayNameAState.All(f => files.Contains(f)), "A file on the allowed list has moved: update the list.");
        Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
    }
}
