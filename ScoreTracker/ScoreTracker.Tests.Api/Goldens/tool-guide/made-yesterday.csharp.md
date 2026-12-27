# Arrow Almanac: building on PIU Scores

For whoever writes the code, an AI agent included. Made for this tool on 27 Dec 2026. The exact shape of every answer is in the schema, `piu-scores-openapi.json`, the same file as <https://piu.example/swagger/v1/swagger.json>.

PIU Scores keeps Pump It Up players’ scores. A tool reads the scores of the players who share with it, and can be called when they get new ones.

## This tool

- **Address:** `https://piu.example`
- **Reads:** 0 players today, besides its maker: those who connected to it, and everybody who shares with all tools.
- **Keys:** none yet.
- **Deliveries:** none yet. Its maker turns them on under “Deliveries”, on the tool’s page.
- **The header it checks:** `X-PIU-Scores-Token`, not set yet.

The key, the header’s value and the verification secret aren’t in this file. Read them from the environment, as `PIU_KEY`, `PIU_TOKEN` and `PIU_VERIFICATION_SECRET`. They never belong in code, a repository, a log or a web page.

## What it has to keep to

- Free to use, no ads, no paid features. It helps players understand the game, not one person’s edge.
- It only reads. A key can’t save scores or act as a player.
- A player with `isPublic: false` shares with this tool, not with everybody. Don’t show their scores to others.
- Somebody who stops sharing is gone from `/api/v2/players` at once, and asking for them answers 404.
- 600 requests a minute for each key.

## Signing in

`Authorization: Bearer <key>` on every call, with `Bearer` written exactly so.

- A key works under `/api/v2/` only. The older `/api/` answers 401.
- A 401 has no body. The key is missing, wrong, revoked or expired.
- A key is the tool, never a player, so `/api/v2/players/me` answers 400 `tool-has-no-self`.
- Call from a server. A browser may call the API too, but then everybody can read the key.

## What every call has in common

- **Name the mix.** `mix=Phoenix2`. The names are in `/api/v2/mixes`. Without one: 400 `mix-required`.
- **Lists come in pages:** `data`, `limit` (1 to 500, 100 if you don’t ask), `total`, `next`. Follow `next` as it is until it’s null. Never build or store a cursor: it fits only its own filters, and none survives a restart of the site. On 400 `invalid-cursor`, start at the first page again.
- **Too fast: 429.** Wait as many seconds as `Retry-After` says, and one more, because it’s rounded down. Then ask again.
- **Refusals** are `application/problem+json`: `type` ends in `/errors/` and a code, then `title`, `status` and `detail`. What this key may not read answers 404, never 403. A 401, 429 or 500 has no such body, and a 500 is an HTML page.
- **A number, date or true/false that can’t be read is ignored,** not refused: `level=twenty` gives you every level.
- **Several values:** `type=Single,Double`, or the parameter twice. A name that doesn’t exist is refused.
- **Nothing new?** Mixes, songs, charts, skills, channels, versions and tier lists send an `ETag`. Send it back as `If-None-Match`, and the answer is an empty 304.
- **Look at `scoringModel` before you read a `score`.** `phoenix` goes up to 1,000,000 and has plates. `legacy` is a letter grade, and its numbers don’t compare.

## Everybody’s scores

1. `/api/v2/players?limit=500`, page by page.
2. For each `userId`: `/api/v2/players/{userId}/scores?mix=Phoenix2&limit=500`, page by page.
3. `/api/v2/charts?mix=Phoenix2&limit=500` once. A score’s `chartId` is a chart’s `id`.

Do it once, and let deliveries keep it up to date. Everybody’s best on one chart is a single list: `/api/v2/charts/{chartId}/scores?mix=Phoenix2`.

## Hearing about new scores

When a player gets new scores, PIU Scores can POST to the tool’s server. Its maker picks what arrives, on the tool’s page:

- **Score Push:** the scores that changed.
- **Player ping:** who, and on which mix. `changes` is empty, so ask the API.
- **PIUGame session:** something else entirely, and not for this tool.

**First, prove the server is yours.** PIU Scores POSTs `{"type":"url_verification"}`. Answer 200 within 10 seconds, with the verification secret as the body. That call has the `X-PIU-Scores-Token` header, and no `X-PIU-Delivery-Id`. Until it passes nothing is sent, and a new address or a new secret needs it again.

**What arrives** has `X-PIU-Delivery-Id` and `X-PIU-Scores-Token` in its headers. Turn away whatever comes without the right token.

```json
{
  "deliveryId": "d-4f819c0e21ab",
  "schemaVersion": 1,
  "sentAt": "2026-12-26T14:21:55+00:00",
  "test": false,
  "player": {
    "mix": "Phoenix2",
    "scoringModel": "phoenix",
    "userId": "3f6e8a1b-0040-4a7b-9d20-5c1e00000040",
    "username": "NIGHTJAR",
    "gameTag": "NIGHTJAR#7"
  },
  "sessionId": "9f2d6c11-7a34-4e0b-8c55-1b2a3c4d5e6f",
  "changes": [
    {
      "chartId": "b1c0a6de-52f7-4c1e-9a86-0d7e4f3b2a19",
      "isNewPass": false,
      "oldScore": 912000,
      "newScore": 951300,
      "oldLetterGrade": null,
      "newLetterGrade": null,
      "plate": "SuperbGame",
      "isBroken": false
    }
  ],
  "next": null
}
```

The schema doesn’t cover deliveries, so this is all there is. `gameTag`, `sessionId`, `oldScore`, `newScore`, `plate` and `next` can be null. The two letter grades always are.

What to do with it, in this order:

1. Check the token. If it’s wrong, answer 401.
2. If it’s the verification call, answer with the secret.
3. If you’ve already handled this `deliveryId`, answer 200 and stop. Keep the ids in your database, not in memory.
4. If `test` is true, answer 200 and save nothing. Its scores are made up.
5. Save each change by player, mix and chart.
6. If `next` isn’t null, there’s more than what arrived. Note down that you have to ask the API for it.
7. Save the `deliveryId` last. If anything before that fails, answer 500, and the delivery comes again.
8. Answer 2xx within 10 seconds. Longer work comes after the answer.

- **Only the first 100 changes arrive.** `next` is then a path, such as `/api/v2/players/{userId}/scores?mix=Phoenix2`. Put the address in front of it, and sign in with the key.
- **A failure is tried five times:** at once, then after at least 1, 5, 15 and 40 minutes. After that it’s given up, and only the API still has its scores.
- **It can arrive twice,** with the same `deliveryId` when it’s tried again, and now and then with a new one. Saved by player, mix and chart, neither does any harm.
- **An older one can arrive after a newer one,** when it had to be tried again. `sentAt` says when it was first made.
- **Never sent:** scores on any mix but `Phoenix`, `Phoenix2`, `Rise` and `RiseArcade`, scores that were removed, a better plate at the same score, and a failed stage on a chart the player had no score on.

## Endpoints

(the endpoints)

## A start in C#

The key in it is cut short. Read the whole one from `PIU_KEY`.

```csharp
using System.Net;
using System.Net.Http.Json;

var http = new HttpClient { BaseAddress = new("https://piu.example/") };
http.DefaultRequestHeaders.Authorization = new("Bearer", "piu_scores_live_…");

// The players who shared with this tool, then each one's best scores by id.
// A tool key has no "me" — that is a personal token's own scores.
await foreach (var player in Rows<Player>("api/v2/players?limit=500"))
    await foreach (var score in Rows<BestScore>(
        $"api/v2/players/{player.UserId}/scores?mix=Phoenix2&limit=500"))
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
```

The other direction, on the tool’s server:

```csharp
// ASP.NET Core. _config holds the header value and the secret set on the tool's page. _seen and _store are
// yours: the delivery ids you've handled, and your storage with a job for the rest.
[ApiController]
[Route("hooks/piu")]
public sealed class PiuScoresController : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Receive([FromBody] JsonElement body)
    {
        if (Request.Headers["X-PIU-Scores-Token"] != _config.Token)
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
```

## Plates and grades

- Plates, the lowest first: Rough Game, Fair Game, Talented Game, Marvelous Game, Superb Game, Extreme Game, Ultimate Game, Perfect Game. On Rise, a Full Combo reads `Ultimate Game`.
- Letter grades, the lowest first: F, D, C, B, A, A+, AA, AA+, AAA, AAA+, S, S+, SS, SS+, SSS, SSS+. Where one starts differs from mix to mix, so take `letterGrade` from the API and don’t work it out.

## Traps

- A delivery’s list is called `changes`.
- `next` is a whole address in the API, and only a path in a delivery.
- A plate reads `Superb Game` in the API, and `SuperbGame` in a delivery.
- `recordedAfter` and `since` go by the day of the play. Today’s import can bring last week’s plays, so they can’t tell you what’s new. Deliveries can.
- A page of 500 from the journal has `next: null` even when there’s more. Ask with `limit=499`.
- `/scores` holds failed stages, too. `isBroken=false` leaves them out.
- A chart’s `id` is the same on every mix. Its `level` and `noteCount` aren’t.
- `gameTag` can be null, and it’s one for each player, not one for each mix.

## Questions

Ask in the PIU Scores Discord: <https://discord.gg/AvS5PxnvSN>. Try every endpoint at <https://piu.example/swagger>.
