using System;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace ScoreTracker.Tests.ArchitectureTests;

/// <summary>
///     Two rules in azure-pipelines.yml go by a project's folder, and leaving a project out of either gives no
///     error. What only draws the site (<see cref="UiSource" />) stays out of the coverage number: component and
///     browser tests cover it, and only the unit suite is measured, so its lines would read as covered by nothing.
///     And a change to it alone doesn't start the integration suite, because it never reaches a database.
/// </summary>
public sealed class PipelineTests
{
    private static readonly string Pipeline = SourceTree.ReadAllText("azure-pipelines.yml");

    [Fact]
    public void WhatOnlyDrawsTheSiteStaysOutOfTheCoverageNumber()
    {
        var excluded = Regex.Match(Pipeline, @"^\s*sonar\.coverage\.exclusions=(?<folders>\S+)", RegexOptions.Multiline)
            .Groups["folders"].Value.Split(',');
        var counted = UiSource.Projects.Where(p => !excluded.Contains($"{p}**")).ToArray();

        Assert.True(counted.Length == 0,
            $"The coverage number counts {string.Join(", ", counted)}: add it to sonar.coverage.exclusions in azure-pipelines.yml.");
    }

    [Fact]
    public void AChangeToWhatOnlyDrawsTheSiteDoesNotStartTheDatabaseSuite()
    {
        var pattern = Regex.Match(Pipeline, @"behind_the_web=.*\| grep -vE '(?<pattern>[^']+)'").Groups["pattern"].Value;
        Assert.True(pattern.Length > 0, "azure-pipelines.yml no longer sorts out what's behind the web the way this reads it.");

        Assert.All(UiSource.Projects, project => Assert.Matches(pattern, project + "Any.razor"));
        Assert.DoesNotMatch(pattern, "ScoreTracker/ScoreTracker.SharedKernel/Enums/MixEnum.cs");
        Assert.DoesNotMatch(pattern, "ScoreTracker/ScoreTracker.Data/Persistence/ChartAttemptDbContext.cs");
        Assert.DoesNotMatch(pattern, "ScoreTracker/ScoreTracker.sln");
    }
}
