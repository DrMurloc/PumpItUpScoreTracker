using Xunit;

namespace ScoreTracker.Tests.Components;

internal static class Problems
{
    public static void None(IEnumerable<string?> problems)
    {
        var found = problems.Where(problem => problem != null).ToArray();
        Assert.True(found.Length == 0, string.Join(Environment.NewLine, found));
    }
}
