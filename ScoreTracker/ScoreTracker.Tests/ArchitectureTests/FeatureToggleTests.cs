using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using ScoreTracker.Domain.Models;
using Xunit;

namespace ScoreTracker.Tests.ArchitectureTests;

/// <summary>
///     A toggle is scaffolding for one effort, and every one left behind is a branch nobody reads again. These keep
///     the list short and make taking a toggle out the only way forward.
///     <para>
///         Three at most: a fourth can't be added until one comes out, which catches a clean-up that was skipped at
///         the start of the next effort rather than in the middle of one. A toggle that names its effort's ADR fails
///         the build once that ADR moves to the archive. And only the toggle code itself names a state, so every gate
///         asks "is this on for this person?" and a new kind of viewer, a beta community, changes one place.
///     </para>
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
    public void ThreeTogglesAtMost()
    {
        var toggles = Enum.GetValues<FeatureToggle>();

        Assert.True(toggles.Length <= 3,
            $"{toggles.Length} toggles: {string.Join(", ", toggles)}. Take out one whose feature is Live before adding another.");
    }

    [Fact]
    public void AToggleOutlivesNoArchivedAdr()
    {
        var violations = Enum.GetValues<FeatureToggle>()
            .Select(t => (Toggle: t, t.Info().Adr))
            .Where(t => t.Adr != null && !File.Exists(SourceTree.FullPath($"docs/adr/{t.Adr}")))
            .Select(t => $"{t.Toggle} names docs/adr/{t.Adr}, which is archived or gone: take the toggle out first.")
            .ToList();

        Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
    }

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
