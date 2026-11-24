using System.Reflection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.AspNetCore.Mvc.Formatters;
using Microsoft.AspNetCore.Mvc.Routing;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Controllers.Api.V2;

namespace ScoreTracker.Tests.Api;

/// <summary>
///     The conventions every api/v2 endpoint inherits. These are wire contract even though the types
///     are internal: a caller depends on the mix vocabulary, on cursors being opaque-but-durable, and
///     on a stale cursor failing loudly instead of returning shifted rows.
/// </summary>
public sealed class V2ConventionTests
{
    [Theory]
    [InlineData("Phoenix", MixEnum.Phoenix)]
    [InlineData("phoenix2", MixEnum.Phoenix2)]
    [InlineData("XX", MixEnum.XX)]
    [InlineData("  FiestaEx  ", MixEnum.FiestaEx)]
    [InlineData("prime2", MixEnum.Prime2)]
    [InlineData("FirstDanceFloor", MixEnum.FirstDanceFloor)]
    [Trait("Verifies", "APICONV-003")]
    public void EveryMixIsReachableByEnumName(string raw, MixEnum expected)
    {
        Assert.True(V2MixParser.TryParse(raw, out var mix));
        Assert.Equal(expected, mix);
    }

    [Fact]
    [Trait("Verifies", "APICONV-003")]
    public void AllThirtyMixesParse()
    {
        foreach (var mix in Enum.GetValues<MixEnum>())
        {
            Assert.True(V2MixParser.TryParse(mix.ToString(), out var parsed), $"{mix} did not parse");
            Assert.Equal(mix, parsed);
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [Trait("Verifies", "APICONV-003")]
    public void MixIsRequired(string? raw)
    {
        Assert.False(V2MixParser.TryParse(raw, out _));
    }

    // A number would bind to whatever member currently sits at that position, and the enum is
    // append-only precisely because those positions move.
    [Theory]
    [InlineData("7")]
    [InlineData("0")]
    [InlineData("Phoenix 2")]
    [InlineData("NotAMix")]
    [Trait("Verifies", "APICONV-003")]
    public void NumericAndDisplayFormsAreRejected(string raw)
    {
        Assert.False(V2MixParser.TryParse(raw, out _));
    }

    [Fact]
    [Trait("Verifies", "APICONV-008")]
    public void OffsetCursorRoundTrips()
    {
        var fingerprint = ContinuationToken.FingerprintOf("Phoenix", 20);
        var token = ContinuationToken.FromOffset(200, fingerprint);

        Assert.True(ContinuationToken.TryDecode(token.Encode(), fingerprint, out var decoded));
        Assert.Equal(200, decoded.Offset);
        Assert.Null(decoded.Key);
    }

    [Fact]
    [Trait("Verifies", "APICONV-008")]
    public void KeysetCursorRoundTripsWithItsTiebreaker()
    {
        var id = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var fingerprint = ContinuationToken.FingerprintOf("Phoenix");
        var token = ContinuationToken.FromKeyset("2026-07-30T22:08:24.0000000+00:00", id, fingerprint);

        Assert.True(ContinuationToken.TryDecode(token.Encode(), fingerprint, out var decoded));
        Assert.Equal("2026-07-30T22:08:24.0000000+00:00", decoded.Key);
        Assert.Equal(id, decoded.Id);
    }

    // The whole point of the fingerprint: replaying a cursor against different filters would
    // otherwise return quietly wrong rows.
    [Fact]
    [Trait("Verifies", "APICONV-008")]
    public void CursorFromDifferentFiltersIsRejected()
    {
        var token = ContinuationToken.FromOffset(200, ContinuationToken.FingerprintOf("Phoenix", 20));

        Assert.False(ContinuationToken.TryDecode(token.Encode(),
            ContinuationToken.FingerprintOf("Phoenix", 21), out _));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-base64!!")]
    [InlineData("YWJj")]
    [Trait("Verifies", "APICONV-008")]
    public void MalformedCursorsAreRejectedRatherThanThrowing(string? raw)
    {
        Assert.False(ContinuationToken.TryDecode(raw, 0, out _));
    }

    [Fact]
    public void CursorSurvivesAQueryStringWithoutEscaping()
    {
        var encoded = ContinuationToken
            .FromKeyset("2026-07-30T22:08:24.0000000+00:00", Guid.NewGuid(), 12345)
            .Encode();

        Assert.Equal(encoded, Uri.EscapeDataString(encoded));
    }

    /// <summary>
    ///     Every v2 action tells Swagger what its success looks like: a 200 and its type, or a 204
    ///     for a write with nothing to say back (closing a sitting, docs/design/rise.md D25). Without
    ///     the declaration the docs page shows a bare "200 Success" with no schema — which is what the
    ///     whole v2 surface showed until 2026-09-05 — and a maker learns the shape by calling.
    ///     Additive: a new action fails here until it declares one.
    /// </summary>
    [Fact]
    [Trait("Verifies", "APICONV-012")]
    public void EveryV2ActionDeclaresItsSuccessShape()
    {
        var offenders = V2Actions()
            .Where(m => !DeclaresNoContent(m) && !m.GetCustomAttributes<ProducesResponseTypeAttribute>()
                .Any(a => a.StatusCode == StatusCodes.Status200OK && a.Type != typeof(void)))
            .Select(m => $"{m.DeclaringType!.Name}.{m.Name}")
            .OrderBy(x => x)
            .ToArray();

        Assert.Empty(offenders);
    }

    private static IEnumerable<MethodInfo> V2Actions()
    {
        return typeof(ApiV2ControllerBase).Assembly.GetTypes()
            .Where(t => !t.IsAbstract && typeof(ApiV2ControllerBase).IsAssignableFrom(t))
            .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(m => m.GetCustomAttributes<HttpMethodAttribute>().Any()));
    }

    // A 204 has no body, so there is no type to declare and no content type to name — and an action
    // that answers one declares no 200 beside it.
    private static bool DeclaresNoContent(MethodInfo action)
    {
        var declared = action.GetCustomAttributes<ProducesResponseTypeAttribute>().ToArray();
        return declared.Any(a => a.StatusCode == StatusCodes.Status204NoContent)
               && declared.All(a => a.StatusCode != StatusCodes.Status200OK);
    }

    /// <summary>
    ///     A v2 error is an <c>application/problem+json</c> document, and the one attribute that can
    ///     silently take that away is <see cref="ProducesAttribute" />: besides being Swagger
    ///     metadata it is a result filter that rewrites every ObjectResult's content type — which is
    ///     what every <c>Problem()</c> response is. It shipped on the base class for one commit and
    ///     turned every v2 400/404 into plain <c>application/json</c> on the wire while the docs kept
    ///     promising a problem document; the direct-invocation tests could not see it because no
    ///     filter runs there. So: no Produces filter anywhere on the v2 surface, and each action names
    ///     the JSON content type on its own 200 declaration instead, which carries no filter.
    /// </summary>
    [Fact]
    [Trait("Verifies", "APICONV-004")]
    [Trait("Verifies", "APICONV-012")]
    public void NoV2ControllerCarriesAProducesFilterAndEach200NamesJsonItself()
    {
        var controllers = typeof(ApiV2ControllerBase).Assembly.GetTypes()
            .Where(t => typeof(ApiV2ControllerBase).IsAssignableFrom(t))
            .ToArray();

        var filters = controllers
            .Where(t => t.GetCustomAttributes<ProducesAttribute>(inherit: true).Any())
            .Select(t => t.Name)
            .Concat(controllers.SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
                .Where(m => m.GetCustomAttributes<ProducesAttribute>().Any())
                .Select(m => $"{m.DeclaringType!.Name}.{m.Name}"))
            .ToArray();
        Assert.Empty(filters);

        var untyped = V2Actions()
            .Where(m => !DeclaresNoContent(m))
            .Where(m => !m.GetCustomAttributes<ProducesResponseTypeAttribute>()
                .Where(a => a.StatusCode == StatusCodes.Status200OK)
                .Any(a =>
                {
                    var types = new MediaTypeCollection();
                    ((IApiResponseMetadataProvider)a).SetContentTypes(types);
                    return types.Contains("application/json");
                }))
            .Select(m => $"{m.DeclaringType!.Name}.{m.Name}")
            .OrderBy(x => x)
            .ToArray();
        Assert.Empty(untyped);
    }
}
