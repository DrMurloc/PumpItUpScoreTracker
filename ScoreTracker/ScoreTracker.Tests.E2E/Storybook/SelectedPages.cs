using Xunit.Abstractions;
using Xunit.Sdk;

namespace ScoreTracker.Tests.E2E.Storybook;

public sealed class SelectedPages : ITestCaseOrderer
{
    private static IReadOnlyList<Opening> _selected = [];

    public static IEnumerable<Opening> With(Opening opening) => _selected.Append(opening).Distinct();

    public IEnumerable<TTestCase> OrderTestCases<TTestCase>(IEnumerable<TTestCase> testCases) where TTestCase : ITestCase
    {
        var tests = testCases.ToArray();
        _selected = tests.Where(test => test.TestMethodArguments is [string, int, Engine])
            .Select(test => new Opening((string)test.TestMethodArguments[0], (int)test.TestMethodArguments[1], (Engine)test.TestMethodArguments[2])).ToArray();
        return tests;
    }
}
