using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Net.Http.Headers;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Commands;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.Security;
using ScoreTracker.Web.Services;
using ScoreTracker.Web.Services.Search;

namespace ScoreTracker.Web.Controllers;

[Route("Search")]
[ApiExplorerSettings(IgnoreApi = true)]
public sealed class SearchController(SearchFiles files, SearchPeople people, IMediator mediator, FeatureGate features, IFeatureToggleReader toggles) : Controller
{
    private const int LongestQuestion = 2048;
    private const string JsonFile = "application/json; charset=utf-8";
    private const string Gzip = "gzip";

    private static readonly Dictionary<string, SearchEnd> Ends = new()
    {
        ["taken"] = SearchEnd.Taken, ["answers"] = SearchEnd.LeftWithAnswers, ["nothing"] = SearchEnd.LeftWithNothing
    };

    [HttpGet("Songs/{mix}/{hash}")]
    public async Task<IActionResult> Songs(string mix, string hash, CancellationToken cancellationToken)
    {
        if (!ChartSlugs.TryParseMixSlug(mix, out var asked)) return NotFound();

        return Answer(await files.Songs(asked, cancellationToken), hash, "public");
    }

    [HttpGet("Elsewhere/{mix}")]
    public async Task<IActionResult> Elsewhere(string mix, CancellationToken cancellationToken)
    {
        if (!ChartSlugs.TryParseMixSlug(mix, out var asked)) return NotFound();

        Response.Headers.CacheControl = toggles.IsOnFor(FeatureToggle.EveryMix, null) ? "public, max-age=86400" : "no-store";
        return features.IsOn(FeatureToggle.EveryMix) ? Sent(await files.Elsewhere(asked, cancellationToken)) : NotFound();
    }

    [HttpGet("Destinations/{mix}/{language}/{hash}")]
    public async Task<IActionResult> Destinations(string mix, string language, string hash,
        CancellationToken cancellationToken)
    {
        if (!ChartSlugs.TryParseMixSlug(mix, out var asked) || !SupportedCultures.Codes().Contains(language))
            return NotFound();

        return Answer(await files.Destinations(asked, language, cancellationToken), hash, "private");
    }

    [HttpPost("People/{mix}")]
    [EnableRateLimiting(SearchLimit.PolicyName)]
    [RequestSizeLimit(LongestQuestion)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> People(string mix, [FromForm] string? name, CancellationToken cancellationToken)
    {
        if (!FormOrigin.IsThisSite(Request.Headers.Origin.ToString(), Request.Host.Value)) return BadRequest();
        if (!ChartSlugs.TryParseMixSlug(mix, out var asked)) return NotFound();
        if (string.IsNullOrWhiteSpace(name)) return Json(Array.Empty<SearchPerson>());

        try
        {
            return Json(await people.Named(name.Trim(), asked, cancellationToken));
        }
        catch (Exception) when (cancellationToken.IsCancellationRequested)
        {
            return new EmptyResult();
        }
    }

    [HttpPost("Ended")]
    [EnableRateLimiting(SearchLimit.PolicyName)]
    [RequestSizeLimit(LongestQuestion)]
    public async Task<IActionResult> Ended([FromForm] string? how, [FromForm] string? asked, [FromForm] string? screen)
    {
        if (!FormOrigin.IsThisSite(Request.Headers.Origin.ToString(), Request.Host.Value)) return BadRequest();
        if (!Ends.TryGetValue(how ?? string.Empty, out var ended) || asked is not ("question" or "short") ||
            screen is not ("phone" or "desktop"))
            return BadRequest();

        try
        {
            await mediator.Send(new CountSearchCommand(ended, asked == "question", screen == "phone"));
        }
        catch (Exception)
        {
            return new EmptyResult();
        }

        return NoContent();
    }

    private FileContentResult Answer(SearchFile file, string hash, string keptBy)
    {
        Response.Headers.CacheControl = hash == file.Hash ? $"{keptBy}, max-age=31536000, immutable" : "no-store";
        return Sent(file);
    }

    private FileContentResult Sent(SearchFile file)
    {
        if (file.Packed == null) return File(file.Content, JsonFile);
        Response.Headers.Vary = HeaderNames.AcceptEncoding;
        if (!TakesGzip()) return File(file.Content, JsonFile);
        Response.Headers.ContentEncoding = Gzip;
        return File(file.Packed, JsonFile);
    }

    private bool TakesGzip()
    {
        return Request.GetTypedHeaders().AcceptEncoding.Any(way =>
            way.Value.Equals(Gzip, StringComparison.OrdinalIgnoreCase) && way.Quality != 0);
    }
}
