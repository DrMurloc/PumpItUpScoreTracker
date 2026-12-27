using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Identity.Application;
using ScoreTracker.Identity.Contracts.Queries;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class GetCountriesHandlerTests
{
    [Fact]
    [Trait("Verifies", "ACCOUNT-005")]
    public async Task TheCountriesComeInTheOrderOfTheirNamesWithTheirFlags()
    {
        var flag = new Uri("https://example.invalid/flag.png");
        var users = Mock.Of<IUserRepository>(u => u.GetCountries(It.IsAny<CancellationToken>()) ==
            Task.FromResult(new[] { "Chile", "Brazil", "United States of America" }.Select(name => new CountryRecord(name, flag))));

        var countries = await new GetCountriesHandler(users).Handle(new GetCountriesQuery(), CancellationToken.None);

        Assert.Equal(new[] { new CountryRecord("Brazil", flag), new CountryRecord("Chile", flag), new CountryRecord("United States of America", flag) }, countries);
    }
}
