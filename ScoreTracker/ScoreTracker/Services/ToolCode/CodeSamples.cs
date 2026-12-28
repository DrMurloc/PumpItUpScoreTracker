using ScoreTracker.CommunityTools.Contracts;

namespace ScoreTracker.Web.Services.ToolCode;

public static class CodeSamples
{
    public static string ThatAsks(SampleLanguage language, CodeValues values) => Asks(language, values).ReplaceLineEndings("\n");

    public static string ThatReceives(SampleLanguage language, CodeValues values) => Receives(language, values).ReplaceLineEndings("\n");

    private static string Asks(SampleLanguage language, CodeValues values) => language switch
    {
        SampleLanguage.CSharp => $$"""
            using System.Net;
            using System.Net.Http.Json;

            var http = new HttpClient { BaseAddress = new("{{values.Site}}/") };
            http.DefaultRequestHeaders.Authorization = new("Bearer", "{{values.Key}}");

            // The players who shared with this tool, then each one's best scores by id.
            // A tool key has no "me" — that is a personal token's own scores.
            await foreach (var player in Rows<Player>("api/v2/players?limit=500"))
                await foreach (var score in Rows<BestScore>(
                    $"api/v2/players/{player.UserId}/scores?mix={{values.Mix}}&limit=500"))
                    Console.WriteLine($"{player.Username}: {score.ChartId} {score.Score} {score.LetterGrade}");

            // Up to 500 rows a page. `next` is the full URL of the next page: follow it as it is
            // until it is null. 600 requests a minute per key: a 429 is waited out for its
            // Retry-After and asked again, and any other failure throws, so a sweep is never cut
            // short in silence.
            async IAsyncEnumerable<T> Rows<T>(string? url)
            {
                while (url is not null)
                {
                    using var response = await http.GetAsync(url);
                    if (response.StatusCode == HttpStatusCode.TooManyRequests)
                    {
                        await Task.Delay((response.Headers.RetryAfter?.Delta ?? TimeSpan.FromMinutes(1)) + TimeSpan.FromSeconds(1));
                        continue;
                    }
                    response.EnsureSuccessStatusCode();

                    var page = await response.Content.ReadFromJsonAsync<Page<T>>();
                    foreach (var row in page!.Data) yield return row;
                    url = page.Next;
                }
            }

            record Page<T>(T[] Data, string? Next);
            record Player(Guid UserId, string Username);
            record BestScore(Guid ChartId, int? Score, string? LetterGrade, string? Plate, double? Pumbility);
            """,
        SampleLanguage.Java => $$"""
            static final HttpClient HTTP = HttpClient.newHttpClient();
            static final ObjectMapper MAPPER = new ObjectMapper();
            static final String AUTH = "Bearer {{values.Key}}";

            public static void main(String[] args) throws Exception {
                // The players who shared with this tool, then each one's best scores by id.
                // A tool key has no "me" — that is a personal token's own scores.
                for (JsonNode player : rows("{{values.Site}}/api/v2/players?limit=500")) {
                    String id = player.path("userId").asText();
                    for (JsonNode score : rows("{{values.Site}}/api/v2/players/" + id + "/scores?mix={{values.Mix}}&limit=500"))
                        System.out.println(player.path("username").asText() + ": " + score);
                }
            }

            // Up to 500 rows a page. `next` is the full URL of the next page: follow it as it is
            // until it is null. 600 requests a minute per key: a 429 is waited out for its
            // Retry-After and asked again, and any other failure throws, so a sweep is never cut
            // short in silence.
            static List<JsonNode> rows(String url) throws Exception {
                List<JsonNode> found = new ArrayList<>();
                while (url != null) {
                    HttpRequest request = HttpRequest.newBuilder(URI.create(url))
                            .header("Authorization", AUTH)
                            .build();
                    HttpResponse<String> response = HTTP.send(request, BodyHandlers.ofString());
                    if (response.statusCode() == 429) {
                        String wait = response.headers().firstValue("Retry-After").orElse("60");
                        Thread.sleep(1000L * (Long.parseLong(wait) + 1));
                        continue;
                    }
                    if (response.statusCode() != 200)
                        throw new IllegalStateException(response.statusCode() + " " + url + " " + response.body());

                    JsonNode page = MAPPER.readTree(response.body());
                    page.path("data").forEach(found::add);
                    url = page.path("next").isTextual() ? page.path("next").asText() : null;
                }
                return found;
            }
            """,
        SampleLanguage.Python => $$"""
            import time
            import requests

            s = requests.Session()
            s.headers["Authorization"] = "Bearer {{values.Key}}"

            # Up to 500 rows a page. `next` is the full URL of the next page: follow it as it is
            # until it is None. 600 requests a minute per key: a 429 is waited out for its
            # Retry-After and asked again, and any other failure raises, so a sweep is never cut
            # short in silence.
            def rows(url):
                while url:
                    r = s.get(url)
                    if r.status_code == 429:
                        time.sleep(int(r.headers.get("Retry-After", "60")) + 1)
                        continue
                    r.raise_for_status()

                    page = r.json()
                    yield from page["data"]
                    url = page["next"]

            # The players who shared with this tool, then each one's best scores by id.
            # A tool key has no "me" — that is a personal token's own scores.
            for player in rows("{{values.Site}}/api/v2/players?limit=500"):
                for score in rows(f"{{values.Site}}/api/v2/players/{player['userId']}/scores?mix={{values.Mix}}&limit=500"):
                    print(player["username"], score["chartId"], score["score"], score["letterGrade"])
            """,
        SampleLanguage.TypeScript => $$"""
            const headers = { Authorization: "Bearer {{values.Key}}" };

            // Up to 500 rows a page. `next` is the full URL of the next page: follow it as it is
            // until it is null. 600 requests a minute per key: a 429 is waited out for its
            // Retry-After and asked again, and any other failure throws, so a sweep is never cut
            // short in silence.
            async function* rows(url: string | null): AsyncGenerator<any> {
              while (url) {
                const res = await fetch(url, { headers });
                if (res.status === 429) {
                  const wait = Number(res.headers.get("Retry-After") ?? 60) + 1;
                  await new Promise(resolve => setTimeout(resolve, 1000 * wait));
                  continue;
                }
                if (!res.ok) throw new Error(`${res.status} ${url}: ${await res.text()}`);

                const page = await res.json();
                yield* page.data;
                url = page.next;
              }
            }

            // The players who shared with this tool, then each one's best scores by id.
            // A tool key has no "me" — that is a personal token's own scores.
            for await (const player of rows("{{values.Site}}/api/v2/players?limit=500"))
              for await (const score of rows(
                `{{values.Site}}/api/v2/players/${player.userId}/scores?mix={{values.Mix}}&limit=500`))
                console.log(player.username, score.chartId, score.score, score.letterGrade);
            """,
        _ => throw new ArgumentOutOfRangeException(nameof(language), language, null)
    };

    private static string Receives(SampleLanguage language, CodeValues values) => language switch
    {
        SampleLanguage.CSharp => $$"""
            // ASP.NET Core. _config holds the header value and the secret set on the tool's page. _seen and _store are
            // yours: the delivery ids you've handled, and your storage with a job for the rest.
            [ApiController]
            [Route("{{values.Path.TrimStart('/')}}")]
            public sealed class PiuScoresController : ControllerBase
            {
                [HttpPost]
                public async Task<IActionResult> Receive([FromBody] JsonElement body)
                {
                    if (Request.Headers["{{WebhookContract.OutboundHeader}}"] != _config.Token)
                        return Unauthorized();

                    // The verification call. Answer with your secret, nothing else.
                    if (body.TryGetProperty("type", out var type)
                        && type.GetString() == "url_verification")
                        return Content(_config.VerificationSecret);

                    // X-PIU-Delivery-Id is stable across retries — dedupe on it.
                    var id = Request.Headers["X-PIU-Delivery-Id"].ToString();
                    if (await _seen.Has(id))
                        return Ok();

                    // A test carries made-up scores.
                    if (body.GetProperty("test").GetBoolean())
                        return Ok();

                    foreach (var change in body.GetProperty("changes").EnumerateArray())
                        await _store.Upsert(change);

                    // An import's first 100 scores arrive. If there are more, `next` is where to ask for them, with your key.
                    if (body.GetProperty("next").GetString() is { } next)
                        await _store.FetchLater(next);

                    // Last of all, so that one that failed halfway still counts as new when it comes again.
                    await _seen.Add(id);
                    return Ok();
                }
            }
            """,
        SampleLanguage.Java => $$"""
            // Spring Boot. config holds the header value and the secret set on the tool's page. seen and store are
            // yours: the delivery ids you've handled, and your storage with a job for the rest.
            @RestController
            public class PiuScoresController {

                @PostMapping("{{values.Path}}")
                public ResponseEntity<String> receive(
                        @RequestHeader("{{WebhookContract.OutboundHeader}}") String token,
                        @RequestHeader(value = "X-PIU-Delivery-Id", required = false) String deliveryId,
                        @RequestBody JsonNode body) {

                    if (!config.token().equals(token))
                        return ResponseEntity.status(401).build();

                    // The verification call. Answer with your secret, nothing else.
                    if ("url_verification".equals(body.path("type").asText()))
                        return ResponseEntity.ok(config.verificationSecret());

                    // X-PIU-Delivery-Id is stable across retries — dedupe on it.
                    if (seen.has(deliveryId))
                        return ResponseEntity.ok().build();

                    // A test carries made-up scores.
                    if (body.path("test").asBoolean())
                        return ResponseEntity.ok().build();

                    for (JsonNode change : body.path("changes"))
                        store.upsert(change);

                    // An import's first 100 scores arrive. If there are more, `next` is where to ask for them, with your key.
                    if (body.path("next").isTextual())
                        store.fetchLater(body.path("next").asText());

                    // Last of all, so that one that failed halfway still counts as new when it comes again.
                    seen.add(deliveryId);
                    return ResponseEntity.ok().build();
                }
            }
            """,
        SampleLanguage.Python => $$"""
            from fastapi import FastAPI, HTTPException, Request
            from fastapi.responses import PlainTextResponse

            # PIU_TOKEN and PIU_VERIFICATION_SECRET are the header value and the secret set on the tool's page.
            # seen, upsert and fetch_later are yours: the ids you've handled, your storage, a job for the rest.
            app = FastAPI()

            @app.post("{{values.Path}}")
            async def piu(request: Request):
                if request.headers.get("{{WebhookContract.OutboundHeader}}") != PIU_TOKEN:
                    raise HTTPException(401)

                body = await request.json()

                # The verification call. Answer with your secret, nothing else.
                if body.get("type") == "url_verification":
                    return PlainTextResponse(PIU_VERIFICATION_SECRET)

                # X-PIU-Delivery-Id is stable across retries — dedupe on it.
                delivery_id = request.headers["X-PIU-Delivery-Id"]
                if delivery_id in seen:
                    return {"ok": True}

                # A test carries made-up scores.
                if body["test"]:
                    return {"ok": True}

                for change in body["changes"]:
                    upsert(change)

                # An import's first 100 scores arrive. If there are more, `next` is where to ask for them, with your key.
                if body["next"]:
                    fetch_later(body["next"])

                # Last of all, so that one that failed halfway still counts as new when it comes again.
                seen.add(delivery_id)
                return {"ok": True}
            """,
        SampleLanguage.TypeScript => $$"""
            // Express. PIU_TOKEN and PIU_VERIFICATION_SECRET are the header value and the secret set on the tool's page.
            // seen, upsert and fetchLater are yours: the ids you've handled, your storage, a job for the rest.
            app.post("{{values.Path}}", express.json(), async (req, res) => {
              if (req.header("{{WebhookContract.OutboundHeader}}") !== process.env.PIU_TOKEN)
                return res.sendStatus(401);

              // The verification call. Answer with your secret, nothing else.
              if (req.body.type === "url_verification")
                return res.type("text/plain").send(process.env.PIU_VERIFICATION_SECRET);

              try {
                // X-PIU-Delivery-Id is stable across retries — dedupe on it.
                const id = req.header("X-PIU-Delivery-Id")!;
                if (await seen.has(id)) return res.sendStatus(200);

                // A test carries made-up scores.
                if (req.body.test) return res.sendStatus(200);

                for (const change of req.body.changes) await upsert(change);

                // An import's first 100 scores arrive. If there are more, `next` is where to ask for them, with your key.
                if (req.body.next) await fetchLater(req.body.next);

                // Last of all, so that one that failed halfway still counts as new when it comes again.
                await seen.add(id);
                res.sendStatus(200);
              } catch (error) {
                // After a 500 it comes again. Express 4 answers nothing by itself when an await fails.
                console.error(error);
                res.sendStatus(500);
              }
            });
            """,
        _ => throw new ArgumentOutOfRangeException(nameof(language), language, null)
    };
}
