using Microsoft.AspNetCore.Components.Endpoints;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using ScoreTracker.Web.Middleware;
using ScoreTracker.Web.Pages;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class NotFoundPageMiddlewareTests
{
    private const string Address = "/Player/1/Recap/2026";

    private static readonly Endpoint NoPage = EndpointOf(typeof(NotFoundCatchAll));

    private readonly DefaultHttpContext _context = new() { Request = { Path = Address } };
    private readonly List<(Endpoint? Endpoint, string Path, int Status, int RouteValues)> _asked = new();

    private static Endpoint EndpointOf(Type page)
    {
        return new Endpoint(null, new EndpointMetadataCollection(new ComponentTypeMetadata(page)), page.Name);
    }

    private Task Answer(int status, string? contentType)
    {
        return new NotFoundPageMiddleware(context =>
        {
            _asked.Add((context.GetEndpoint(), context.Request.Path, context.Response.StatusCode,
                context.Request.RouteValues.Count));
            context.SetEndpoint(EndpointOf(typeof(object)));
            context.Request.RouteValues["edition"] = "2026";
            context.Response.StatusCode = status;
            context.Response.ContentType = contentType;
            return Task.CompletedTask;
        }, new DefaultEndpointDataSource(EndpointOf(typeof(object)), new Endpoint(null, null, null), NoPage)).InvokeAsync(_context);
    }

    [Fact]
    [Trait("Verifies", "DECK-013")]
    public async Task AnEmptyNotFoundIsAnsweredAgainAsAnAddressNoPageHas()
    {
        await Answer(StatusCodes.Status404NotFound, null);

        Assert.Equal(2, _asked.Count);
        Assert.Equal((NoPage, Address, StatusCodes.Status200OK, 0), _asked[1]);
    }

    [Theory]
    [InlineData(StatusCodes.Status200OK, null)]
    [InlineData(StatusCodes.Status302Found, null)]
    [InlineData(StatusCodes.Status404NotFound, "text/html")]
    public async Task EveryOtherAnswerIsLeftAlone(int status, string? contentType)
    {
        await Answer(status, contentType);

        Assert.Single(_asked);
        Assert.Equal(status, _context.Response.StatusCode);
    }
}
