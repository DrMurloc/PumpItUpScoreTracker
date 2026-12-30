using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace ScoreTracker.Tests.ArchitectureTests;

/// <summary>
///     Seven rules in azure-pipelines.yml that give no error when they stop holding. A change to what only draws the
///     site (<see cref="UiSource" />) doesn't start the integration suite, because it never reaches a database. And
///     the storybook's browser tests run in a job of their own with the engines of Chrome and Safari, whenever the
///     other browser tests do: the two jobs split one project by namespace, so a filter that no longer matches would
///     leave tests that run nowhere. For the same reason each test of the storybook is on exactly one of its
///     machines, one that has the engine in its name. Those machines build without the migrations, which no page of
///     the storybook needs, and no other job may: the site it ships would start on an old database. A run on main
///     cancels the older ones only when it deploys itself, or a merge of docs would stop the code before it from
///     shipping: a whole run while its build stage is unfinished, and after that only its slow suites, because it may
///     be deploying. It looks for both stages by name. And the deploy waits for the build with the fast suites, never
///     for a slow one: the owner sees that it failed, and decides. Last, the step for a second server is skipped until
///     the pipeline names one, and the name isn't in the file, where it would win over that one.
/// </summary>
public sealed class PipelineTests
{
    private const string Storybook = "ScoreTracker.Tests.E2E.Storybook";

    private static readonly string Pipeline = SourceTree.ReadAllText("azure-pipelines.yml");
    private static readonly string[] Stages = Pipeline.ReplaceLineEndings("\n").Split("- stage: ")[1..];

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
        var (site, itself) = (Job("E2ETests"), Job("StorybookTests"));

        Assert.Contains("install --with-deps $(browser)", itself);
        Assert.Equal(ConditionOf(site), ConditionOf(itself));
        Assert.Contains($"--filter \"FullyQualifiedName~{Storybook}&$(tests)\"", itself);
        Assert.Contains($"--filter \"FullyQualifiedName!~{Storybook}\"", site);
    }

    [Fact]
    public void EachTestOfTheStorybookRunsOnOneOfItsMachinesOneWithItsBrowser()
    {
        var machines = Regex.Matches(Job("StorybookTests"), @"browser: '(?<browsers>[^']+)'\s+tests: '(?<tests>[^']+)'", RegexOptions.None, TimeSpan.FromSeconds(1))
            .Select(machine => (Browsers: machine.Groups["browsers"].Value.Split(' '), Tests: machine.Groups["tests"].Value)).ToArray();
        var classes = SourceTree.Files().Where(file => file.StartsWith("ScoreTracker/ScoreTracker.Tests.E2E/Storybook/", StringComparison.Ordinal) && file.EndsWith("Tests.cs", StringComparison.Ordinal))
            .Select(file => file["ScoreTracker/".Length..^".cs".Length].Replace('/', '.')).ToArray();
        Assert.Contains($"{Storybook}.EveryPageTests", classes);
        Assert.Contains($"{Storybook}.Lab.DialogTests", classes);

        foreach (var name in classes)
        foreach (var width in new[] { "", "1280", "390" })
        foreach (var (engine, browser) in new[] { ("", "chromium"), ("Chrome", "chromium"), ("Safari", "webkit") })
        {
            var test = $"{name}.Any(width: {width}, engine: {engine})";
            Assert.True(machines.Where(machine => Picks(machine.Tests, test)).ToArray() is [var only] && only.Browsers.Contains(browser), $"{test} has to run on one machine, with {browser}.");
        }
    }

    [Fact]
    public void ASecondServerIsLeftOutUntilThePipelineNamesOne()
    {
        var step = Assert.Single(Pipeline.Split("- task: "), part => part.Contains("$(linuxWebAppName)", StringComparison.Ordinal));

        Assert.Contains("condition: and(succeeded(), ne(variables['linuxWebAppName'], ''))", step);
        Assert.DoesNotContain("linuxWebAppName:", Pipeline);
    }

    [Fact]
    public void OnlyTheStorybookIsBuiltWithoutTheMigrations()
    {
        const string without = "-p:WithoutMigrations=true";

        var itself = Job("StorybookTests");

        Assert.Contains(without, itself);
        Assert.Equal(itself.Split(without).Length, Pipeline.Split(without).Length);
    }

    [Fact]
    public void OnlyARunThatDeploysCancelsWhatIsStillBuildingBeforeIt()
    {
        var step = Assert.Single(Job("Touched").Split("\n    - "), part => part.Contains("{\"status\":\"cancelling\"}", StringComparison.Ordinal));

        Assert.Contains("condition: and(succeeded(), eq(variables['Build.SourceBranch'], 'refs/heads/main'), eq(variables['scope.deploy'], 'true'))", step);
        Assert.Contains("if grep -qx Build <<< \"$running\"; then what=\"$run\"; order='{\"status\":\"cancelling\"}'", step);
        Assert.Contains("elif grep -qx SlowSuites <<< \"$running\"; then what=\"$run/stages/SlowSuites\"; order='{\"state\":\"cancel\"}'", step);
        Assert.Equal(["Build", "SlowSuites"], new[] { StageOf("BuildAndUnitTests"), StageOf("IntegrationTests") });
    }

    [Fact]
    public void ASlowSuiteThatFailsDoesNotStopARelease()
    {
        var waitsFor = Regex.Match(Stages.Single(stage => stage.StartsWith("DeployProduction\n", StringComparison.Ordinal)), @"dependsOn: \[(?<stages>[^\]]+)\]", RegexOptions.None, TimeSpan.FromSeconds(1))
            .Groups["stages"].Value.Split(", ");

        Assert.Contains(StageOf("BuildAndUnitTests"), waitsFor);
        Assert.All(new[] { "IntegrationTests", "E2ETests", "StorybookTests" }, slow => Assert.DoesNotContain(StageOf(slow), waitsFor));
    }

    [Fact]
    public void ProductionIsLookedAtAfterADeployAndByNobodyElse()
    {
        const string looks = "ScoreTracker.Tests.Production.csproj";
        var stage = Assert.Single(Stages, each => each.Contains(looks, StringComparison.Ordinal));

        Assert.StartsWith("CheckProduction\n", stage, StringComparison.Ordinal);
        Assert.Contains("dependsOn: DeployProduction\n", stage);
        Assert.Contains("EXPECTED_COMMIT: $(Build.SourceVersion)", stage);
    }

    private static bool Picks(string filter, string test)
    {
        if (Parts(filter, '|') is { Count: > 1 } either) return either.Any(part => Picks(part, test));
        if (Parts(filter, '&') is { Count: > 1 } both) return both.All(part => Picks(part, test));
        if (filter.StartsWith('(')) return Picks(filter[1..^1], test);
        var (property, has) = (filter[..filter.IndexOf('~')], filter[(filter.IndexOf('~') + 1)..]);
        return test.Contains(has, StringComparison.OrdinalIgnoreCase) != property.EndsWith('!');
    }

    private static IReadOnlyList<string> Parts(string filter, char between)
    {
        var parts = new List<string> { "" };
        var depth = 0;
        foreach (var letter in filter)
        {
            depth += letter switch { '(' => 1, ')' => -1, _ => 0 };
            if (letter == between && depth == 0) parts.Add("");
            else parts[^1] += letter;
        }

        return parts;
    }

    private static string Job(string name)
    {
        return Assert.Single(Pipeline.ReplaceLineEndings("\n").Split("\n  - job: "), job => job.StartsWith($"{name}\n", StringComparison.Ordinal)).Split("\n- ")[0];
    }

    private static string StageOf(string job)
    {
        return Assert.Single(Stages, stage => stage.Contains($"\n  - job: {job}\n", StringComparison.Ordinal)).Split('\n')[0];
    }

    private static string ConditionOf(string job)
    {
        return job.Split('\n').First(line => line.StartsWith("    condition: ", StringComparison.Ordinal));
    }
}
