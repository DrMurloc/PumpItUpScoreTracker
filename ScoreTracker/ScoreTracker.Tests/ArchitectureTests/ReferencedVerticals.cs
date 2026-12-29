using System;
using System.Linq;
using System.Reflection;
using ScoreTracker.CompositionRoot;

namespace ScoreTracker.Tests.ArchitectureTests;

/// <summary>
///     The verticals, found by what CompositionRoot is compiled against rather than by a list: every assembly of
///     ours with a <c>Wiring</c> namespace. For the tests that hold the lists themselves, such as
///     <see cref="VerticalAssemblies" /> and <see cref="VerticalModelContributions" />.
/// </summary>
internal static class ReferencedVerticals
{
    public static Assembly[] All()
    {
        return typeof(VerticalAssemblies).Assembly.GetReferencedAssemblies()
            .Where(name => name.Name is not null
                           && name.Name.StartsWith("ScoreTracker.", StringComparison.Ordinal))
            .Select(Assembly.Load)
            .Where(a => a.GetTypes().Any(t => t.Namespace?.EndsWith(".Wiring", StringComparison.Ordinal) == true))
            .ToArray();
    }
}
