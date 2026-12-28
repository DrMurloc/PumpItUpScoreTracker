using System.Linq;
using Bunit;
using ScoreTracker.Web.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Shell;

public sealed class ShellImportPulseTests : ImportTestBase
{
    [Fact]
    [Trait("Verifies", "IMPORT-012")]
    public void AnImportNeverWaitsForABrowserThatIsGone()
    {
        var neverAnswered = JSInterop.SetupVoid("shell.setImportPulse", _ => true);
        RenderComponent<ShellImportPulse>();

        var heard = new[] { HearAsync("Importing your scores…"), HearAsync("Charts finished saving"), HearAsync("Importing your scores…"), HearAnErrorAsync("Invalid Login Information") };

        Assert.All(heard, news => Assert.True(news.IsCompletedSuccessfully));
        Assert.Equal([true, false, true, false], neverAnswered.Invocations.Select(told => (bool)told.Arguments[0]!));
    }
}
