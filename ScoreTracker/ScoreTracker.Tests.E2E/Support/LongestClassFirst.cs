using System.Reflection;
using ScoreTracker.Tests.E2E.Support;
using Xunit.Abstractions;

[assembly: TestCollectionOrderer("ScoreTracker.Tests.E2E.Support.LongestClassFirst", "ScoreTracker.Tests.E2E")]

namespace ScoreTracker.Tests.E2E.Support;

public sealed class LongestClassFirst : ITestCollectionOrderer
{
    private const string BeforeTheClass = "Test collection for ";

    public IEnumerable<ITestCollection> OrderTestCollections(IEnumerable<ITestCollection> testCollections)
    {
        return testCollections.OrderByDescending(TestsIn);
    }

    private static int TestsIn(ITestCollection collection)
    {
        var tests = typeof(LongestClassFirst).Assembly.GetType(collection.DisplayName.Replace(BeforeTheClass, ""));
        return tests?.GetMethods().Where(method => method.IsDefined(typeof(FactAttribute))).Sum(method => Math.Max(1, method.GetCustomAttributes<InlineDataAttribute>().Count())) ?? int.MaxValue;
    }
}
