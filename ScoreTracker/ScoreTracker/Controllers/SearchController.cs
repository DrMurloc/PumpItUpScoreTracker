using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ScoreTracker.Domain.Records;
using ScoreTracker.Web.Security;
using ScoreTracker.Web.Services;
using ScoreTracker.Web.Services.Search;

namespace ScoreTracker.Web.Controllers;

[Route("Search")]
[ApiExplorerSettings(IgnoreApi = true)]
public sealed class SearchController(SearchFiles files, SearchPeople people) : Controller
{
    private const int LongestQuestion = 2048;

    [HttpGet("Songs/{mix}/{hash}")]
    public async Task<IActionResult> Songs(string mix, string hash, CancellationToken cancellationToken)
    {
        if (!ChartSlugs.TryParseMixSlug(mix, out var asked)) return NotFound();

        return Answer(await files.Songs(asked, cancellationToken), hash, "public");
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

    private FileContentResult Answer(SearchFile file, string hash, string keptBy)
    {
        Response.Headers.CacheControl = hash == file.Hash ? $"{keptBy}, max-age=31536000, immutable" : "no-store";
        return File(file.Content, "application/json; charset=utf-8");
    }
}
