using Bunit;
using Microsoft.JSInterop;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class ScriptCallsTests : ComponentTestBase
{
    [Fact]
    public async Task APageInTheMiddleOfItsWorkIsReadOnceThatIsDone()
    {
        Task<JSRuntimeInvocation[]>? read = null;

        await Renderer.Dispatcher.InvokeAsync(() =>
        {
            CallsAScript("first");
            read = Task.Run(() => this.Calls());
            SpinWait.SpinUntil(() => read.IsCompleted, 200);
            CallsAScript("second");
        });

        Assert.Equal(["first", "second"], (await read!).Select(call => call.Identifier));

        void CallsAScript(string name) => _ = JSInterop.JSRuntime.InvokeVoidAsync(name);
    }
}
