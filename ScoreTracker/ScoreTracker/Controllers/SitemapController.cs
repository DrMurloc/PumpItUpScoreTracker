using System.Text;
using System.Xml.Linq;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.EventCompetition.Contracts.Queries;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.Services;

namespace ScoreTracker.Web.Controllers
{
    [Route("")]
    public sealed class SitemapController : Controller
    {
        private static readonly XNamespace Ns = "http://www.sitemaps.org/schemas/sitemap/0.9";

        private static readonly TimeSpan Ttl = TimeSpan.FromHours(1);

        private readonly IMemoryCache _cache;
        private readonly IMediator _mediator;
        private readonly IFeatureToggleReader _toggles;

        public SitemapController(IMediator mediator, IMemoryCache cache, IFeatureToggleReader toggles)
        {
            _mediator = mediator;
            _cache = cache;
            _toggles = toggles;
        }

        [ApiExplorerSettings(IgnoreApi = true)]
        [Route("sitemap.xml")]
        public async Task<IActionResult> GetSitemap(CancellationToken cancellationToken)
        {
            var sitemap = await _cache.GetOrCreateAsync(nameof(SitemapController), entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = Ttl;
                return Build(cancellationToken);
            });
            return Content(sitemap!, "application/xml; charset=utf-8");
        }

        private async Task<string> Build(CancellationToken cancellationToken)
        {
            var charts = await ChartsAndGhosts(ChartUrlResolver.DefaultMix, cancellationToken);
            var pages = new List<string> { "https://piuscores.arroweclip.se/Welcome" };
            pages.AddRange(ChartPages(charts, _ => true));
            var current = charts.Select(c => c.Id).ToHashSet();
            foreach (var mix in Enum.GetValues<MixEnum>().Where(m => m != ChartUrlResolver.DefaultMix))
                pages.AddRange(ChartPages(await ChartsAndGhosts(mix, cancellationToken),
                    c => c.OriginalMix == mix && !current.Contains(c.Id)));
            var hasEveryMix = _toggles.IsOnFor(FeatureToggle.EveryMix, null);
            if (hasEveryMix)
                pages.AddRange((await _mediator.Send(new GetSongAddressesQuery(), cancellationToken))
                    .Concat(await _mediator.Send(new GetArtistAddressesQuery(), cancellationToken))
                    .Concat(await _mediator.Send(new GetMixAddressesQuery(), cancellationToken))
                    .Select(address => $"https://piuscores.arroweclip.se{address}"));
            pages.Add("https://piuscores.arroweclip.se/Charts");
            if (hasEveryMix)
                pages.AddRange([
                    "https://piuscores.arroweclip.se/Songs", "https://piuscores.arroweclip.se/Artists",
                    "https://piuscores.arroweclip.se/StepArtists", "https://piuscores.arroweclip.se/Mixes"
                ]);
            pages.Add("https://piuscores.arroweclip.se/TierLists");
            pages.Add("https://piuscores.arroweclip.se/WeeklyCharts");
            pages.Add("https://piuscores.arroweclip.se" + MoMText.SeasonRoute);
            pages.Add("https://piuscores.arroweclip.se" + MoMText.RulesRoute);
            pages.AddRange((await _mediator.Send(new GetMoMSeasonsQuery(MixEnum.Phoenix), cancellationToken))
                .Where(s => !s.Season.IsLive)
                .Select(s => "https://piuscores.arroweclip.se" + MoMText.SeasonPath(s.Season.Id)));
            pages.AddRange((await _mediator.Send(new GetChartsQuery(MixEnum.Phoenix2), cancellationToken))
                .Where(c => c.Type.Category() != ChartTypeCategory.CoOp)
                .Select(c => (Type: c.Type.Category(), Level: (int)c.Level))
                .Distinct()
                .OrderBy(f => f.Type).ThenBy(f => f.Level)
                .Select(f => $"https://piuscores.arroweclip.se/TierLists/{f.Type}/{f.Level}"));
            if (!hasEveryMix)
            {
                var era = Enum.GetValues<MixEnum>().OrderBy(m => m.DisplayOrder()).ToArray();
                pages.AddRange(era.Zip(era.Skip(1), (from, to) =>
                    $"https://piuscores.arroweclip.se/MixChanges/{ChartSlugs.MixSlug(from)}/{ChartSlugs.MixSlug(to)}"));
                pages.Add("https://piuscores.arroweclip.se/MixChanges/phoenix/phoenix-2");
            }

            pages.Add("https://piuscores.arroweclip.se/ChartRandomizer");
            pages.AddRange(Web.Services.ScoreCalculator.ScoreCalculatorMixes.All
                .Select(m => $"https://piuscores.arroweclip.se{Web.Services.ScoreCalculator.ScoreCalculatorMixes.PathFor(m)}"));
            pages.AddRange(Web.Services.PumbilityCalculator.PumbilityCalculatorMixes.All
                .Select(m => $"https://piuscores.arroweclip.se{Web.Services.PumbilityCalculator.PumbilityCalculatorMixes.PathFor(m)}"));
            pages.Add("https://piuscores.arroweclip.se/LifeCalculator");

            var urlset = new XElement(Ns + "urlset",
                pages.Select(page => new XElement(Ns + "url", new XElement(Ns + "loc", page))));
            var document = new XDocument(new XDeclaration("1.0", "utf-8", null), urlset);

            var xml = new StringBuilder();
            using (var writer = new Utf8StringWriter(xml))
            {
                document.Save(writer);
            }

            return xml.ToString();
        }

        private async Task<IReadOnlyList<Chart>> ChartsAndGhosts(MixEnum mix, CancellationToken cancellationToken)
        {
            return (await _mediator.Send(new GetChartsQuery(mix, IncludeGhosts: true), cancellationToken)).ToArray();
        }

        private static IEnumerable<string> ChartPages(IEnumerable<Chart> charts, Func<Chart, bool> isListedHere)
        {
            return ChartUrlResolver.OnePerAddress(charts)
                .Where(c => !c.IsGhost && isListedHere(c))
                .Select(c => $"https://piuscores.arroweclip.se{c.CanonicalPath()}");
        }

        /// <summary>
        ///     StringWriter reports UTF-16, and XDocument.Save writes the writer's encoding
        ///     into the declaration — this pins it to the UTF-8 the response actually ships.
        /// </summary>
        private sealed class Utf8StringWriter : StringWriter
        {
            public Utf8StringWriter(StringBuilder builder) : base(builder)
            {
            }

            public override Encoding Encoding => Encoding.UTF8;
        }
    }
}
