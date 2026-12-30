using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace ScoreTracker.Tests.ArchitectureTests;

/// <summary>
///     Each thing is proved once, at the level of whatever could break it (docs/HOW-TO-TEST.md), and a browser is the
///     slowest way to prove one. So three places open it: the storybook, for what a script or the browser itself does;
///     <c>Tests.E2E/Site</c>, for the test that opens every page and the eight journeys; and the production check. Three
///     files in <c>Support/</c> serve the first two. A test in <c>Tests.E2E</c> is in one of its four folders, and
///     <c>Site/</c> is a closed list. A failure says where the test goes instead.
///     <para>
///         It reads the project files, and the source of <c>Tests.E2E</c>. It can't see a test that gets its page from a
///         helper in <c>Site/</c> or <c>Storybook/</c> and only looks at it, a test that has its attribute from a base
///         class, a journey that takes on more steps or more cases, or a whole page drawn in the storybook. A browser
///         driven with another library would be a new package, and that's the owner's question anyway.
///     </para>
/// </summary>
public sealed class WhoOpensABrowserTests
{
    private const string Suite = "ScoreTracker/ScoreTracker.Tests.E2E/";

    private const string WhereItGoes = """
        Where a test goes depends on who does the thing it proves (docs/HOW-TO-TEST.md):
        - C# alone, or a handler once its ports have answered: ScoreTracker.Tests
        - a public endpoint, by its exact JSON: ScoreTracker.Tests.Api
        - a page or a component, by what it draws, what it asks for and where it sends the reader: ScoreTracker.Tests.Components, the whole page in bUnit
        - SQL Server, or another vertical over the bus: ScoreTracker.Tests.Integration
        - the running site, in its answer to one request: ScoreTracker.Tests.E2E/Http, without a browser
        - a script, or the browser itself: ScoreTracker.Tests.E2E/Storybook, one part on made-up data, never a page
        If two of them do it, each gets its own test. If a lower test would already fail, don't write a higher one.
        A page gets no browser test of its own: Tests.E2E/Site opens every page and finds a new one by itself. Another journey is the owner's question.
        """;

    private static readonly string[] MayOpenOne =
    {
        "ScoreTracker/ScoreTracker.Tests.Production/", $"{Suite}ScoreTracker.Tests.E2E.csproj", $"{Suite}Site/", $"{Suite}Storybook/",
        $"{Suite}Support/E2EAppFixture.cs", $"{Suite}Support/PagePlaces.cs", $"{Suite}Support/PiuGameLoginFlow.cs"
    };

    private static readonly string[] HaveTests = { "Http/", "Site/", "Storybook/", "Support/" };

    /// <summary>The test that opens every page, what proves that it sees what's broken, and the eight journeys.</summary>
    private static readonly string[] TheWholeSite =
    {
        "EveryPageTests.APageOpensAndNothingOnItIsBroken",
        "EveryPageTests.WhatIsBrokenIsNamed",
        "EveryPageTests.APageWhoseLivePartsNeverComeUpIsNamed",
        "EveryPageTests.AnAddressThatTakesAValueNobodyGaveItSaysWhatToDo",
        "FirstSignInTests.FirstPiuGameLoginCreatesTheAccountAndSignsTheBrowserIn",
        "ScoreImportTests.ImportingFromPiuGameStreamsProgressAndPersistsTheSnapshotScores",
        "ScoreImportTests.TheConsoleScriptReadsAPhoenix2BestListIntoPhoenix2Records",
        "RecordedScoreTests.ARecordedScoreComesBackToTheSameBoardInTheSameGroupAndIsThePlayersScoreNowhereElse",
        "RecordedScoreTests.SoItDoesOnTodaysPageForAsLongAsThatIsWherePlayersRecord",
        "AccountDeletionTests.WhoeverAsksForTheirAccountToBeDeletedIsSignedOutAndHiddenAndCanStopItOnceTheySignInAgain",
        "AccountMergeTests.AMergeMovesEverythingOverAndUndoingItPutsItBack",
        "MixAndLanguageTests.TheMixAndTheLanguageAPlayerPicksAreThoseOfTheNextPageTooAndSoIsAVisitorsMix",
        "FeatureToggleTests.OnceTheOwnerTurnsAFeatureLiveAVisitorGetsItsPage"
    };

    private static readonly Regex OpensABrowser = new(@"\.Playwright\b|\b(?:NewPageAsync|GotoAsync)\(", RegexOptions.None, TimeSpan.FromSeconds(1));

    private static readonly Regex ATest = new(@"\[\w*(?:Fact|Theory)\b.*?\b(?:\w*Task|void)\s+(?<name>\w+)\(", RegexOptions.Singleline, TimeSpan.FromSeconds(1));

    [Fact]
    public void OnlyTheStorybookTheSiteAndTheProductionCheckOpenABrowser()
    {
        var open = SourceTree.Files().Where(file => file.EndsWith(".csproj", StringComparison.Ordinal)).Concat(SourceOfTheSuite())
            .Where(file => OpensABrowser.IsMatch(SourceTree.ReadAllText(file))).ToArray();

        Assert.All(MayOpenOne, place => Assert.True(open.Any(file => IsIn(file, place)), $"Nothing in {place} opens a browser any more: take it off the list."));
        AssertNone("Only Tests.E2E/Storybook, Tests.E2E/Site and Tests.Production open a browser. So do these:", open.Where(file => !MayOpenOne.Any(place => IsIn(file, place))));
    }

    [Fact]
    public void ATestOfTheRunningSiteOrInABrowserIsInOneOfFourFolders()
    {
        AssertNone($"Tests.E2E has its tests in {string.Join(", ", HaveTests)} and nowhere else. These are outside:",
            Tests().Where(test => !HaveTests.Any(folder => IsIn(test.File, Suite + folder))).Select(test => $"{test.File}: {test.Name}"));
    }

    [Fact]
    public void TheWholeSiteIsAClosedList()
    {
        var there = Tests().Where(test => IsIn(test.File, $"{Suite}Site/")).Select(test => $"{Path.GetFileNameWithoutExtension(test.File)}.{test.Name}").ToArray();

        AssertNone("Tests.E2E/Site is a closed list: the test that opens every page, and eight journeys. These aren't on it:", there.Except(TheWholeSite));
        Assert.True(!TheWholeSite.Except(there).Any(), $"No longer in Tests.E2E/Site: take them off the list.\n{string.Join("\n", TheWholeSite.Except(there))}");
    }

    private static IEnumerable<string> SourceOfTheSuite() => SourceTree.Files().Where(file => IsIn(file, Suite) && file.EndsWith(".cs", StringComparison.Ordinal));

    private static IEnumerable<(string File, string Name)> Tests() => SourceOfTheSuite().SelectMany(file => ATest.Matches(SourceTree.ReadAllText(file)).Select(test => (file, test.Groups["name"].Value)));

    private static bool IsIn(string file, string place) => file.StartsWith(place, StringComparison.Ordinal);

    private static void AssertNone(string rule, IEnumerable<string> found)
    {
        var problems = found.Order(StringComparer.Ordinal).Select(problem => $"- {problem}").ToArray();
        Assert.True(problems.Length == 0, $"{rule}\n{string.Join("\n", problems)}\n\n{WhereItGoes}");
    }
}
