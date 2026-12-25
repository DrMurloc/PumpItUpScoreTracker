using Bunit;
using Microsoft.AspNetCore.Components;

namespace ScoreTracker.Tests.Components;

internal static class BunitInteractive
{
    internal static void RenderInteractive(this TestContext context)
    {
        context.Renderer.SetRendererInfo(new RendererInfo("Server", true));
    }

    internal static void RenderStatic(this TestContext context)
    {
        context.Renderer.SetRendererInfo(new RendererInfo("Static", false));
    }
}
