using Bunit;
using Xunit;

namespace ScoreTracker.Tests.Components;

internal static class ScriptHooks
{
    public static void HasWhatItsScriptLooksFor(this IRenderedFragment page, params string[] parts) => Assert.Empty(parts.Where(part => page.FindAll(part).Count == 0));
}
