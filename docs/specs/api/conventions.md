---
prefix: APICONV
claims:
  api: [GET swagger, GET swagger/v1/swagger.json]
---
# API conventions - versions, the mix parameter, errors, paging and Swagger

## Purpose

PIU Scores answers partner tools and players' scripts on two surfaces: `api/*` (v1), the first API, kept as it was
for the tools built on it, and `api/v2/*`, which answers for every mix. This spec holds what the endpoints on them
share: how each surface reads the mix, how each refuses a request, what a caller gets when the server fails, how v2
lists are laid out and paged, how a v2 parameter that takes several values reads them, how a value of the wrong kind
is read, how catalog reads answer "nothing changed", and the public Swagger page and OpenAPI document that describe
both. What each endpoint returns is its own feature's spec; who may call, which players a credential reaches, how
often a caller may ask and which web pages may call from a browser are the API credentials spec's. The tools that
call the API are not described here.

## Requirements

### Requirement: APICONV-001 v1 reads Phoenix unless told otherwise
A v1 endpoint that takes a mix MUST read Phoenix when `Mix` is missing or blank - always, and never the mix the caller
has selected on the site - so a tool written before Phoenix 2 keeps getting the answers it was written against. `Mix`
MUST be read as the table says, in any letter case and with the spaces around it ignored; any other value MUST be
refused with a 400 whose body is the table's sentence.

| Endpoint | `Mix` comes from | Accepted | Refused with |
|---|---|---|---|
| `GET api/charts` | the query string | `XX`, `Phoenix`, `Phoenix2`, and the numbers `0`, `1` and `2`, read as those three | "Invalid Mix. Options are: XX,Phoenix,Phoenix2" |
| `GET api/charts/random`, `GET api/phoenixScores`, the four `GET api/tierlist/*` reads, `GET api/weeklyCharts`, `GET api/weeklyCharts/scores` | the query string | `Phoenix`, `Phoenix2` | "Mix is invalid, valid values: Phoenix, Phoenix2" |
| `POST api/phoenixScores` | the body's `Mix` field | `Phoenix`, `Phoenix2` | "Mix is invalid, valid values: Phoenix, Phoenix2" |
| `POST api/phoenixScores/import`, `GET api/tournaments` | no `Mix` | - | - |

#### Scenario: a Phoenix 2 player's tool that never names a mix
- **GIVEN** PlayerOne plays Phoenix 2 and has Phoenix 2 selected on the site
- **WHEN** their tool calls `GET api/phoenixScores` with their personal token and no `Mix`
- **THEN** the response holds PlayerOne's Phoenix scores

#### Scenario: a legacy mix on v1
- **GIVEN** a tool calls `GET api/tierlist/scores` with a valid chart type and level
- **WHEN** it passes `Mix=XX`
- **THEN** the answer is 400 with the body "Mix is invalid, valid values: Phoenix, Phoenix2"

### Requirement: APICONV-002 v1 refuses with a plain sentence
A v1 endpoint MUST refuse a value it does not accept, such as a name it does not know or a number out of range, with a
400 whose body is a plain sentence naming what was wrong and, where there is a choice, the values it accepts, and MUST
NOT answer any refusal with a problem document; its other refusals, such as a chart it cannot find or an import
already running, are plain sentences too, under their own status. A value that cannot be read as its kind at all is
ignored (see APICONV-010), and a v1 write whose body is missing or is not JSON it can read is not refused: it fails
(see APICONV-005).

#### Scenario: a bad count
- **GIVEN** a tool calls `GET api/charts` with `Mix=Phoenix`
- **WHEN** it passes `Count=0`
- **THEN** the answer is 400 with the body "Invalid count, minimum is 1"

### Requirement: APICONV-003 v2 makes the caller name the mix
v2 answers for every mix, so it MUST NOT assume one: every v2 read that answers for one mix MUST take a required `mix`
query parameter, and the two v2 writes a required `mix` body field, and a call that leaves it out MUST be refused
rather than read as Phoenix. `mix` MUST accept every mix by the `name` `GET api/v2/mixes` lists, Rise and the legacy
mixes included, and MUST be read as the table says; a refusal is the `mix-required` problem (see APICONV-004), whose
detail lists every mix name. A read that names a player or a tier list in its path MUST answer for that first, so an
unknown one is a 404 even when `mix` is missing, except `GET api/v2/official/players/{gameTag}`, which reads `mix`
first (see OPLAYER-017). `api/v2/mixes`, `api/v2/charts/{chartId}/skills`, `api/v2/players`
and `api/v2/players/{playerId}` take no `mix`.

| `mix` value | Read as |
|---|---|
| a mix's name in any letter case, the spaces around it ignored: `Phoenix2`, `phoenix2`, `  FiestaEx  `, `XX`, `Rise` | that mix |
| missing, empty or only spaces | refused, `mix-required` |
| a display name (`Phoenix 2`) or a name no mix has | refused, `mix-required` |
| a value that starts with a digit (`2`, `7`) | refused, `mix-required` |
| a number with a sign in front (`+2`), or names joined by commas (`Phoenix,XX`) | not refused: one mix, `+2` as Phoenix 2 and `Phoenix,XX` as Phoenix |

#### Scenario: a call that leaves the mix out
- **GIVEN** a tool holding a valid tool key
- **WHEN** it calls `GET api/v2/charts` with no `mix`
- **THEN** the answer is 400 with a problem document of type `mix-required`
- **AND** its detail lists every mix name, `Phoenix2` and `FiestaEx` among them

#### Scenario: a legacy mix on v2
- **GIVEN** a tool holding a valid tool key
- **WHEN** it calls `GET api/v2/charts?mix=prime2`
- **THEN** the answer holds Prime 2's charts

### Requirement: APICONV-004 v2 refuses with a problem document
Every refusal a v2 endpoint makes MUST be a problem document sent as `application/problem+json`, carrying a `type`
that is the site's address followed by `/errors/` and a code naming the refusal, a `title`, the `status`, a `detail`
where there is more to say, and an `instance` holding the request's path. Its words MUST be the site's own, never a
stack trace or the framework's error text, and a v2 endpoint MUST NOT answer `403`: what a caller may not read gets the
same 404 as what does not exist (see APIAUTH-006). The codes every endpoint shares are in the first table; an
endpoint's own codes are in its feature's spec. The answers in the second table are not made by an endpoint's own
code and MUST NOT be problem documents.

| Code | Status | `title` | `detail` |
|---|---|---|---|
| `mix-required` | 400 | "The mix parameter is required." (for a missing and an unknown mix alike) | "Valid values: " and every mix name |
| `invalid-cursor` | 400 | "The cursor is not valid for this request." | "A cursor belongs to the filters it was issued under. Follow the 'next' link rather than reusing a cursor across different filters." |
| `not-found` | 404 | "Not found." | what is missing, such as "No chart with that id exists in this mix." |
| `invalid-chart-type`, `invalid-song-type`, `invalid-channel` | 400 | see APICONV-009 | see APICONV-009 |

| Answer | See |
|---|---|
| the `401` for a missing or unresolved credential | APIAUTH-003 |
| the `429` past the rate limit | APIAUTH-008 |
| the bare 404 for an address no endpoint answers, a chart path whose id is not an id among them (`api/v2/charts/not-an-id`) | PAGE-011 |
| the error page for a request the server fails on | APICONV-005 |

#### Scenario: a chart the mix does not hold
- **GIVEN** a chart that exists on Phoenix 2 but not on Phoenix
- **WHEN** a tool calls `GET api/v2/charts/{chartId}?mix=Phoenix` with that chart's id
- **THEN** the answer is 404 as `application/problem+json`
- **AND** its `type` ends `/errors/not-found` and its `detail` is "No chart with that id exists in this mix."

#### Scenario: a misspelled v2 path
- **GIVEN** a tool holding a valid tool key
- **WHEN** it calls `GET api/v2/chart?mix=Phoenix`
- **THEN** the answer is 404 with no problem document

### Requirement: APICONV-005 A server failure answers with the error page
Where the site runs outside development (`ASPNETCORE_ENVIRONMENT`), a request on either surface that the server fails
on MUST be answered `500` with the error page (see PAGE-013), which is HTML: never a problem document on v2 and never
a plain sentence on v1.

#### Scenario: the database is unreachable during a v2 read
- **GIVEN** the database stops answering
- **WHEN** a tool calls `GET api/v2/players/{playerId}/scores?mix=Phoenix2` for a player it may read
- **THEN** the answer is 500 with the error page, not a problem document

### Requirement: APICONV-006 A v2 list is data, limit, total and next
The v2 lists in the first table MUST arrive as an object whose `data` holds the rows, `limit` the page size the read
used, `total` the number of matching rows or null where the table says, and `next` the address of the next page or
null on the last; the lists in the second table MUST carry their rows in `data` beside fields of their own, with no
`limit`, `total` or `next`. A score page MUST also carry the `mix` it answered for and its `scoringModel`, `phoenix` or
`legacy`, so a reader knows how to read the scores before it reads one. Every v2 field name MUST be written in
camelCase.

| Read | `limit` | `total` | Also carries |
|---|---|---|---|
| `api/v2/charts`, `api/v2/charts/skills`, `api/v2/songs` | the page size | every matching row | - |
| `api/v2/players`, `api/v2/players/stats` | the page size | every matching row | - |
| `api/v2/players/{playerId}/sessions`, `api/v2/players/{playerId}/journal` | the page size | null | - |
| `api/v2/charts/{chartId}/scores` | the page size | every matching row | `mix`, `scoringModel` |
| `api/v2/players/{playerId}/scores` | the page size | (no field) | `mix`, `scoringModel` |
| `api/v2/mixes`, `api/v2/channels`, `api/v2/versions`, `api/v2/tier-lists/{listType}`, `api/v2/weekly-charts`, `api/v2/weekly-charts/scores`, `api/v2/official/popularity`, `api/v2/charts/random` | the number of rows | the number of rows | always one page, `next` null |

| Read | Carries beside `data` |
|---|---|
| `api/v2/charts/{chartId}/similar` | `chartsCompared`, `matchFloor` |
| `api/v2/official/rankings` | `snapshotAt`, `ratingIsOfficial` |
| `api/v2/official/charts/{chartId}/board` | `asOf` |

#### Scenario: a legacy mix's score page
- **GIVEN** PlayerTwo has shared their scores with a tool
- **WHEN** the tool calls `GET api/v2/players/{playerId}/scores?mix=XX` with no `limit`
- **THEN** the response's `mix` is `XX` and its `scoringModel` is `legacy`
- **AND** its `limit` is 100

### Requirement: APICONV-007 A v2 page holds 1 to 500 rows, 100 when not asked
A paged v2 read MUST take `limit`, the rows per page, defaulting to 100; a `limit` below 1 MUST be read as 1 and one
above 500 as 500 rather than refused, and the answer's `limit` MUST say the size used. A page MUST carry `next` while
rows remain, except on `api/v2/players/{playerId}/journal`, where a page of 500 always carries a null `next`, however
many plays remain.

#### Scenario: asking for too much
- **GIVEN** the Phoenix 2 catalog holds 1,800 charts
- **WHEN** a tool calls `GET api/v2/charts?mix=Phoenix2&limit=2000`
- **THEN** `data` holds 500 charts and `limit` is 500
- **AND** `next` is the address of the second page

#### Scenario: a full journal page
- **GIVEN** PlayerOne has 800 plays on Phoenix 2
- **WHEN** their script calls `GET api/v2/players/me/journal?mix=Phoenix2&limit=500`
- **THEN** `data` holds their newest 500 plays
- **AND** `next` is null

### Requirement: APICONV-008 Follow the next link; a cursor fits only its own request
A paged v2 read's `next` MUST be an absolute address with the request's own scheme, host and path, repeating every
query value the caller sent except `cursor`, with `cursor` set to an opaque value; following it MUST continue the list
as the table says, where the caller is the tool, or the token's player. A cursor MUST be refused with the
`invalid-cursor` problem when it cannot be read, when a value it is bound to differs in the request it comes with, or
when the site has restarted since it was issued; a blank `cursor` MUST read the first page. A list parameter's
values given by repeating the parameter MUST bind a cursor in any order, while each value MUST bind as written: the
same names in another letter case, or reordered inside one comma list, are refused as another request.

| Read | A cursor is bound to | The next page starts |
|---|---|---|
| `api/v2/charts`, `api/v2/charts/skills` | `mix`, `level`, `type`, the version parameters, `channel`, `songType`, `limit` | at the next position in the list |
| `api/v2/songs` | `mix`, `channel`, `limit` | at the next position in the list |
| `api/v2/players` | the caller, `community`, `limit` | at the next position in the list |
| `api/v2/players/stats` | the caller, `mix`, `community`, `limit` | after the last row's PUMBILITY and player |
| `api/v2/charts/{chartId}/scores` | the caller, the chart, `mix`, `limit` | at the next position in the list |
| `api/v2/players/{playerId}/scores` | the player, `mix`, `minLevel`, `maxLevel`, `chartType`, `isBroken`, `recordedAfter`, `chartIds` in any order, `limit` | after the last row's date and chart |
| `api/v2/players/{playerId}/sessions` | the player, `mix`, `limit` | at the next position in the list |
| `api/v2/players/{playerId}/journal` | the player, `mix`, `since`, `limit` | after the last row's date and chart |

#### Scenario: a cursor reused under another filter
- **GIVEN** a tool read `GET api/v2/charts?mix=Phoenix&level=20&limit=50` and kept its `next` cursor
- **WHEN** it sends that cursor with `GET api/v2/charts?mix=Phoenix&level=21&limit=50`
- **THEN** the answer is 400 with the `invalid-cursor` problem

#### Scenario: following the link
- **GIVEN** a tool read `GET api/v2/songs?mix=Phoenix2&channel=KPop&limit=50` and the list runs past 50 songs
- **WHEN** it calls the `next` address it was given
- **THEN** the answer holds the next 50 K-Pop songs, still filtered by `channel=KPop`

#### Scenario: a cursor from before a restart
- **GIVEN** a tool kept the `next` address of `GET api/v2/songs?mix=Phoenix2`
- **AND** the site has restarted since
- **WHEN** the tool calls that address
- **THEN** the answer is 400 with the `invalid-cursor` problem

### Requirement: APICONV-009 A v2 parameter that takes several values reads them as a union
A v2 parameter that takes several values MUST take them as a comma list, the parameter repeated, or both, and keep
a row that matches any value named. Each value MUST be matched by name in any letter case, with spaces around it
ignored; a number MUST NOT be read as a name; an empty value MUST be no filter; and a list holding any value that is
not a name MUST be refused whole, on the first such value, with a 400 whose `title` is "'<value>' is not a <kind>."
and whose `detail` lists the valid names. `chartIds` on `api/v2/players/{playerId}/scores` is not one of these: it
is one comma list of chart ids, so only its first value counts when it is repeated (see APICONV-010).

| Parameter | On | Kind | Problem code |
|---|---|---|---|
| `type` | `api/v2/charts`, `api/v2/charts/skills` | chart type | `invalid-chart-type` |
| `chartTypes` | `api/v2/charts/random` | chart type | `invalid-chart-type` |
| `chartType` | `api/v2/players/{playerId}/scores` | chart type | `invalid-chart-type` |
| `songType` | `api/v2/charts`, `api/v2/charts/skills` | song type | `invalid-song-type` |
| `songTypes` | `api/v2/charts/random` | song type | `invalid-song-type` |
| `channel` | `api/v2/charts`, `api/v2/charts/skills`, `api/v2/charts/random`, `api/v2/songs` | channel; a channel the mix does not offer is refused too, titled "'<channel>' is not a channel of this mix." | `invalid-channel` |

#### Scenario: two chart types at once
- **GIVEN** the Phoenix catalog holds singles, doubles and co-op charts
- **WHEN** a tool calls `GET api/v2/charts?mix=Phoenix&type=Single,Double`
- **THEN** the page holds the singles and the doubles and no co-op chart

#### Scenario: a number where a name belongs
- **GIVEN** a tool holding a valid tool key
- **WHEN** it calls `GET api/v2/charts?mix=Phoenix&type=1`
- **THEN** the answer is 400 with a problem document of type `invalid-chart-type`
- **AND** its `title` is "'1' is not a chart type."

### Requirement: APICONV-010 A value of the wrong kind is ignored, and a repeated one reads its first
On both surfaces, a query parameter meant to hold a number, a date, or `true` or `false` MUST be read as not sent when
its value cannot be read as one, and the request MUST be answered as if it had left that parameter out; a parameter
that takes one value MUST be read by its first value when it is sent more than once.

#### Scenario: a level that is not a number
- **GIVEN** the Phoenix catalog holds charts at every level
- **WHEN** a tool calls `GET api/v2/charts?mix=Phoenix&level=twenty`
- **THEN** the page holds charts of every level

#### Scenario: a mix sent twice
- **GIVEN** a tool holding a valid tool key
- **WHEN** it calls `GET api/v2/charts?mix=XX&mix=Phoenix`
- **THEN** the page holds XX's charts

### Requirement: APICONV-011 Catalog reads answer "nothing changed" with a 304
The v2 catalog reads in the table MUST send an `ETag` that changes whenever the response body changes and
`Cache-Control: private, max-age=0, must-revalidate`; a request whose `If-None-Match` is exactly that tag MUST be
answered 304 with no body, and a weak tag, a list of tags or `*` MUST be answered in full. Any other v2 read MUST NOT
send an `ETag`.

| Catalog reads |
|---|
| `api/v2/mixes`, `api/v2/songs`, `api/v2/charts`, `api/v2/charts/{chartId}`, `api/v2/charts/skills`, `api/v2/charts/{chartId}/skills`, `api/v2/channels`, `api/v2/versions`, `api/v2/tier-lists/{listType}` |

#### Scenario: a nightly sync with nothing new
- **GIVEN** a tool read `GET api/v2/charts?mix=Phoenix2` yesterday and kept its `ETag`
- **AND** no Phoenix 2 chart has changed since
- **WHEN** it sends the same request with that tag in `If-None-Match`
- **THEN** the answer is 304 with no body

#### Scenario: a level changed
- **GIVEN** a tool kept the `ETag` of `GET api/v2/charts?mix=Phoenix2`
- **AND** one chart's level has changed since
- **WHEN** it sends the same request with that tag in `If-None-Match`
- **THEN** the answer is 200 with the charts and a new `ETag`

### Requirement: APICONV-012 Swagger describes the API to anyone
The Swagger page at `/swagger` and the OpenAPI document at `/swagger/v1/swagger.json` MUST be served to anyone, signed
in or not. The document MUST describe the endpoints partner tools call with their written descriptions, and offer two
ways to sign a call: Basic, with a personal token as the password and any user name, its text adding that a tool key
works there too, and a tool key on its own, entered without the word Bearer. Every v2 endpoint MUST declare the shape
of its success - its JSON, or a 204 for a write that answers nothing - each problem it answers with, as
`application/problem+json`, and the 401 and 429 any v2 call can get; the body of `POST api/phoenixScores` MUST carry a
filled-in example.

#### Scenario: a toolmaker opens Swagger
- **GIVEN** a visitor who is not signed in
- **WHEN** they open `/swagger`
- **THEN** the page lists the v1 and v2 endpoints
- **AND** `GET api/v2/charts` shows its 200 shape and its 400 problem document
