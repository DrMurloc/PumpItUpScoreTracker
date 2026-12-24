using ScoreTracker.OfficialMirror.Contracts;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class OfficialPlayerNamesTests
{
    [Theory]
    [InlineData("ROXY#4471", "ROXY", "#4471")]
    [InlineData("ROXY", "ROXY", "")]
    [InlineData("#4471", "#4471", "")]
    public void ATagIsANameAndTheDigitsBesideIt(string tag, string name, string digits)
    {
        Assert.Equal((name, digits), (OfficialPlayerNames.Human(tag), OfficialPlayerNames.Discriminator(tag)));
    }
}
