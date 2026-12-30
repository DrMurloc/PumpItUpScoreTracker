using System.Collections.Concurrent;
using Xunit.Abstractions;
using Xunit.Sdk;

namespace ScoreTracker.Tests.E2E.Site;

public sealed class SelectedVisits : ITestCaseOrderer
{
    private static readonly ConcurrentDictionary<Visit, IReadOnlyList<Visit>> Selected = new();

    public static IReadOnlyList<Visit> With(Visit visit) => Selected.GetValueOrDefault(visit) ?? [visit];

    public IEnumerable<TTestCase> OrderTestCases<TTestCase>(IEnumerable<TTestCase> testCases) where TTestCase : ITestCase
    {
        var tests = testCases.ToArray();
        var visits = tests.Select(VisitOf).OfType<Visit>().ToArray();
        foreach (var visit in visits) Selected[visit] = visits;
        return tests.OrderBy(test => VisitOf(test) == null);
    }

    private static Visit? VisitOf<TTestCase>(TTestCase test) where TTestCase : ITestCase => test.TestMethodArguments is [string page, Who who] ? new Visit(page, who) : null;
}
