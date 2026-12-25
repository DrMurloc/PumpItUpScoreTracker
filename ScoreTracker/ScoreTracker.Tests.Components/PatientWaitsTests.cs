using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class PatientWaitsTests : TestContext
{
    [Fact]
    public void AWaitOutlastsARenderThatTakesLongerThanASecond()
    {
        var late = RenderComponent<Late>();

        late.WaitForAssertion(() => Assert.Equal("there", late.Markup));
    }

    private sealed class Late : ComponentBase
    {
        private string _words = "";

        protected override async Task OnInitializedAsync()
        {
            await Task.Delay(1_200);
            _words = "there";
        }

        protected override void BuildRenderTree(RenderTreeBuilder builder) => builder.AddContent(0, _words);
    }
}
