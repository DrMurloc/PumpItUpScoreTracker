# Arrow Almanac: building on PIU Scores

For whoever writes the code, an AI agent included. Made for this tool on 27 Dec 2026. The exact shape of every answer is in the schema, `piu-scores-openapi.json`, the same file as <https://piu.example/swagger/v1/swagger.json>.

PIU Scores keeps Pump It Up players’ scores. A tool reads the scores of the players who share with it, and can be called when they get new ones.

## This tool

- **Address:** `https://piu.example`
- **Reads:** 2 players today, besides its maker: those who connected to it and agreed to hand over their PIUGame session.
- **Keys:** production (…9f3e, expired).
- **Deliveries:** PIUGame session to `https://hooks.almanac.example/piu`, verified, for every mix that sends any.
- **The header it checks:** `X-PIU-Scores-Token`, set.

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

With 2 players that’s at least 3 requests, about 1 minute at the limit. Do it once, and let deliveries keep it up to date. Everybody’s best on one chart is a single list: `/api/v2/charts/{chartId}/scores?mix=Phoenix2`.

## Hearing about new scores

When a player gets new scores, PIU Scores can POST to the tool’s server. Its maker picks what arrives, on the tool’s page:

- **Score Push:** the scores that changed.
- **Player ping:** who, and on which mix. `changes` is empty, so ask the API.
- **PIUGame session:** the player’s session on piugame.com. That’s this tool. See below.

**First, prove the server is yours.** PIU Scores POSTs `{"type":"url_verification"}`. Answer 200 within 10 seconds, with the verification secret as the body. That call has the `X-PIU-Scores-Token` header, and no `X-PIU-Delivery-Id`. Until it passes nothing is sent, and a new address or a new secret needs it again.

## The PIUGame session

This tool gets no scores in a delivery. Each time a connected player imports from piugame.com, it gets the session they’re signed in with, once:

```json
{
  "deliveryId": "s-4f819c0e21ab",
  "schemaVersion": 1,
  "sentAt": "2026-12-26T14:21:55+00:00",
  "mix": "Phoenix2",
  "userId": "3f6e8a1b-0040-4a7b-9d20-5c1e00000040",
  "gameTag": "NIGHTJAR#7",
  "sid": "…"
}
```

- `sid` is control of the player’s PIUGame account. Use it for this one import. Never store it, never log it.
- It’s sent once and waits 10 seconds. Answer first, then import. If your server was down, there’s nothing until the player’s next import.

## Endpoints

(the endpoints)

## A start in Java

The key in it is cut short. Read the whole one from `PIU_KEY`.

```java
static final HttpClient HTTP = HttpClient.newHttpClient();
static final ObjectMapper MAPPER = new ObjectMapper();
static final String AUTH = "Bearer piu_scores_live_…9f3e";

public static void main(String[] args) throws Exception {
    // The players who shared with this tool, then each one's best scores by id.
    // A tool key has no "me" — that is a personal token's own scores.
    for (JsonNode player : rows("https://piu.example/api/v2/players?limit=500")) {
        String id = player.path("userId").asText();
        for (JsonNode score : rows("https://piu.example/api/v2/players/" + id + "/scores?mix=Phoenix2&limit=500"))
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
