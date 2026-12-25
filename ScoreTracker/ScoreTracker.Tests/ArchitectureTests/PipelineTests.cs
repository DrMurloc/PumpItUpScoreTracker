using System;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace ScoreTracker.Tests.ArchitectureTests;

/// <summary>
///     Four rules in azure-pipelines.yml that give no error when they stop holding. What only draws the site
///     (<see cref="UiSource" />) stays out of the coverage number: component and browser tests cover it, and only the
///     unit suite is measured, so its lines would read as covered by nothing. A change to it alone doesn't start the
///     integration suite, because it never reaches a database. And the storybook's browser tests run in a job of
///     their own with the engines of Chrome and Safari, whenever the other browser tests do: the two jobs split one
///     project by namespace, and the storybook's machines split its tests by the engine in their name, so a filter
///     that no longer matches would leave tests that run nowhere. Those two machines build without the migrations,
///     which no page of the storybook needs, and no other job may: the site it ships would start on an old database.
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

    [Fact]
    public void TheStorybookIsOpenedInTwoBrowsersWheneverABrowserTestRuns()
    {
        const string storybook = "ScoreTracker.Tests.E2E.Storybook";
        var (site, itself) = (Job("E2ETests"), Job("StorybookTests"));

        Assert.Contains("playwright.ps1 install --with-deps $(browser)", itself);
        Assert.Equal(ConditionOf(site), ConditionOf(itself));
        Assert.Contains($"--filter \"FullyQualifiedName~{storybook}&$(tests)\"", itself);
        Assert.Equal(["browser: 'chromium'", "tests: 'DisplayName!~Safari'", "browser: 'webkit'", "tests: 'DisplayName~Safari'"],
            itself.Split('\n').Select(line => line.Trim()).Where(line => line.StartsWith("browser: ", StringComparison.Ordinal) || line.StartsWith("tests: ", StringComparison.Ordinal)));
        Assert.Contains($"--filter \"FullyQualifiedName!~{storybook}\"", site);
        Assert.Contains($"namespace {storybook};", SourceTree.ReadAllText("ScoreTracker/ScoreTracker.Tests.E2E/Storybook/EveryPageTests.cs"));
    }

    [Fact]
    public void OnlyTheStorybookIsBuiltWithoutTheMigrations()
    {
        const string without = "-p:WithoutMigrations=true";

        Assert.Contains(without, Job("StorybookTests"));
        Assert.Equal(2, Pipeline.Split(without).Length);
    }

    private static string Job(string name)
    {
        return Assert.Single(Pipeline.ReplaceLineEndings("\n").Split("\n  - job: "), job => job.StartsWith($"{name}\n", StringComparison.Ordinal));
    }

    private static string ConditionOf(string job)
    {
        return job.Split('\n').First(line => line.StartsWith("    condition: ", StringComparison.Ordinal));
    }
}
