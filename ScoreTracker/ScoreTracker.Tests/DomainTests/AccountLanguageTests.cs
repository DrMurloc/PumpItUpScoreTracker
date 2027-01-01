using System;
using System.Threading;
using System.Threading.Tasks;
using ScoreTracker.OfficialMirror.Domain;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class AccountLanguageTests
{
    private readonly AccountLanguage _language = new();

    [Fact]
    [Trait("Verifies", "PATCH-005")]
    public async Task NobodyTakesTheLanguageWhileAnImportRuns()
    {
        var (first, second) = (await _language.KeepEnglish(CancellationToken.None), await _language.KeepEnglish(CancellationToken.None));

        Assert.Null(_language.TryTake());
        first.Dispose();
        first.Dispose();
        Assert.Null(_language.TryTake());
        second.Dispose();

        using var taken = _language.TryTake();
        Assert.NotNull(taken);
        Assert.Null(_language.TryTake());
    }

    [Fact]
    [Trait("Verifies", "PATCH-005")]
    public async Task AnImportWaitsUntilTheLanguageIsBack()
    {
        var taken = _language.TryTake()!;

        var import = _language.KeepEnglish(CancellationToken.None);
        Assert.False(import.IsCompleted);
        taken.Dispose();

        using var english = await import;
        Assert.Null(_language.TryTake());
    }

    [Fact]
    [Trait("Verifies", "PATCH-005")]
    public async Task AnImportThatIsCalledOffStopsWaiting()
    {
        using var taken = _language.TryTake();
        using var cancelling = new CancellationTokenSource();

        var import = _language.KeepEnglish(cancelling.Token);
        await cancelling.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => import);
    }
}
