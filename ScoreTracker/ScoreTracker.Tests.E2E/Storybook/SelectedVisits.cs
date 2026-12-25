using System.Collections.Concurrent;
using Xunit.Abstractions;
using Xunit.Sdk;

namespace ScoreTracker.Tests.E2E.Storybook;

public sealed class SelectedVisits : ITestCaseOrderer
{
    private static readonly ConcurrentDictionary<Visit, IReadOnlyList<Visit>> Selected = new();

    public static IReadOnlyList<Visit> With(Visit visit) => Selected.GetValueOrDefault(visit) ?? [visit];

    public IEnumerable<TTestCase> OrderTestCases<TTestCase>(IEnumerable<TTestCase> testCases) where TTestCase : ITestCase
    {
        var tests = testCases.ToArray();
        var visits = tests.Select(VisitOf).OfType<Visit>().Distinct().ToArray();
        foreach (var visit in visits) Selected[visit] = visits;
        return tests;
    }

    private static Visit? VisitOf<TTestCase>(TTestCase test) where TTestCase : ITestCase => test.TestMethodArguments switch
    {
        [string page, int width, Engine engine] => new Visit(new Opening(page, width, engine), LosesItsPictures: test.TestMethod.TestClass.Class.Name.EndsWith(nameof(LostPicturesTests), StringComparison.Ordinal)),
        [string, string page, string button, int width, Engine engine] => new Visit(new Opening(page, width, engine), button),
        _ => null
    };
}
