using System;
using System.IO;
using System.Net.Http;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Threading.Tasks;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Domain;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class ImportOutcomeClassifierTests
{
    [Fact]
    [Trait("Verifies", "IMPHIST-002")]
    public void AResetConnectionIsPiuGamesFault()
    {
        Assert.Equal(ImportOutcome.PiuGameError,
            ImportOutcomeClassifier.For(new HttpRequestException("The SSL connection could not be established.")));
    }

    [Fact]
    public void ARawSocketFailureIsPiuGamesFault()
    {
        Assert.Equal(ImportOutcome.PiuGameError,
            ImportOutcomeClassifier.For(new SocketException(10060)));
    }

    [Fact]
    [Trait("Verifies", "IMPHIST-002")]
    public void AnHttpClientTimeoutIsPiuGamesFault()
    {
        var timeout = new TaskCanceledException("The request was canceled due to the configured HttpClient.Timeout",
            new TimeoutException());

        Assert.Equal(ImportOutcome.PiuGameError, ImportOutcomeClassifier.For(timeout));
    }

    [Fact]
    public void ARemoteFailureBuriedUnderOurOwnExceptionIsStillPiuGamesFault()
    {
        var buried = new InvalidOperationException("Import failed",
            new HttpRequestException("Connection reset", new SocketException(10054)));

        Assert.Equal(ImportOutcome.PiuGameError, ImportOutcomeClassifier.For(buried));
    }

    [Fact]
    [Trait("Verifies", "IMPHIST-002")]
    public void AStreamThatDiedMidResponseIsPiuGamesFault()
    {
        Assert.Equal(ImportOutcome.PiuGameError,
            ImportOutcomeClassifier.For(new IOException("The response ended prematurely.")));
    }

    [Fact]
    [Trait("Verifies", "IMPHIST-002")]
    public void ABugInOurOwnCodeIsOurs()
    {
        Assert.Equal(ImportOutcome.PiuScoresError,
            ImportOutcomeClassifier.For(new NullReferenceException()));
    }

    [Fact]
    public void ADatabaseFailureIsOurs()
    {
        Assert.Equal(ImportOutcome.PiuScoresError,
            ImportOutcomeClassifier.For(new InvalidOperationException("The connection pool has been exhausted.")));
    }

    [Fact]
    public void ACredentialRejectionIsNotTreatedAsARemoteOutage()
    {
        Assert.Equal(ImportOutcome.PiuScoresError,
            ImportOutcomeClassifier.For(new InvalidCredentialException("Could not log in user to PIUgame")));
    }
}
