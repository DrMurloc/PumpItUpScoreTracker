using Bunit;

namespace ScoreTracker.Tests.Components;

internal static class ScriptCalls
{
    public static JSRuntimeInvocation[] Calls(this TestContext test, string script) => test.BetweenTwoTurns(() => test.JSInterop.Invocations[script].ToArray());

    public static JSRuntimeInvocation[] Calls(this TestContext test) => test.BetweenTwoTurns(() => test.JSInterop.Invocations.ToArray());

    private static T BetweenTwoTurns<T>(this TestContext test, Func<T> read) => test.Renderer.Dispatcher.InvokeAsync(read).GetAwaiter().GetResult();
}
