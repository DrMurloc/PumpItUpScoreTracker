using System.Text.RegularExpressions;
using Bunit;
using Microsoft.AspNetCore.Components;
using ScoreTracker.Storybook;
using ScoreTracker.Storybook.Frame;
using Xunit;

namespace ScoreTracker.Tests.Components.Storybook;

public abstract class StorybookTestBase : ComponentTestBase
{
    protected StorybookTestBase()
    {
        Renderer.SetRendererInfo(new RendererInfo("Static", false));
    }

    public static TheoryData<string> Pages => new(Stories.All.Select(story => story.Name));

    protected IRenderedComponent<StoryFrame> Open(string name)
    {
        return RenderComponent<StoryFrame>(p => p.Add(frame => frame.Story, Stories.Find(name)!));
    }

    protected static string WordsOf(string text)
    {
        return Regex.Replace(text, @"\s+", " ").Trim();
    }
}
