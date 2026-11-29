---
prefix: APIAUTH
---
# API credentials and limits - who may call the API and how often

## Purpose

Every call to a v1 or v2 endpoint carries one credential in its `Authorization` header. There are two kinds: a player's
**personal token** (the API Token on their Account page), which acts as that player on both surfaces, and a **tool key**
(an API key a toolmaker issues on their tool's console), which acts as the tool on `api/v2/*` alone and reads only the
players the tool may read. A tool that reads the players who shared with it uses a tool key; anything that records a
player's scores uses that player's personal token. Here v1 means the partner endpoints under `api/charts`,
`api/phoenixScores`, `api/tierlist`, `api/tournaments` and `api/weeklyCharts`. This spec says how each credential is
presented, what each reaches, which player a v2 request may address, how many requests v2 takes from one credential, and
which web pages may call the API from a browser. Which players have shared with a tool (see SHARE-001), the console that
issues and revokes keys (see CONSOLE-020, CONSOLE-021) and counts their activity (see INSIGHT-003), and the conventions
every answer follows (see APICONV-004) have their own specs. The tools and scripts that hold the credentials are not
described here.

## Requirements

### Requirement: APIAUTH-001 Two credentials, and what each reaches
The API MUST accept the two credentials below, each reaching what the table gives, and every call MUST act as the
subject its credential names. A personal token MUST be one its player's Account page issued (see ACCOUNT-013); a
tool key MUST be one issued for a registered tool on its console (see CONSOLE-020).

| | Personal token | Tool key |
|---|---|---|
| Acts as | the token's own player | the tool, never a player |
| `api/*` (v1) | every endpoint | refused, `401` |
| `api/v2/players/*` and `api/v2/charts/{chartId}/scores` | the token's own player alone (see APIAUTH-006, APIAUTH-007) | the players the tool may read (see SHARE-001) |
| every other `api/v2/*` read, the catalog and the official boards among them | answered | answered, the same as for a personal token |
| writes, on either surface | made as the token's player | never (see APIAUTH-005) |

#### Scenario: a tool key on v1
- **GIVEN** a tool key that authenticates on `api/v2/*`
- **WHEN** a tool sends it to `GET api/phoenixScores`
- **THEN** the answer is `401`

#### Scenario: a personal token on both surfaces
- **GIVEN** PlayerOne's personal token
- **WHEN** a script sends it to `GET api/phoenixScores` and to `GET api/v2/players/me`
- **THEN** both calls answer for PlayerOne

### Requirement: APIAUTH-002 How the Authorization header is read
A request MUST carry exactly one `Authorization` header, and the API MUST read it as the table says, the words
`Bearer` and `Basic` matched in exactly that letter case and followed by a space. A Basic header's user name MUST be
ignored, and a tool key MUST be the same tool whichever way it is presented.

| `Authorization` header | Read as |
|---|---|
| missing, empty, blank, or sent more than once | no credential: `401` |
| `Bearer <key>`, the key trimmed of the spaces around it | a tool key; on v1, and for a personal token sent this way, `401` |
| `Basic <base64 of user:password>`, the password a GUID | a personal token, never tried as a tool key |
| `Basic <base64 of user:password>`, any other password | a tool key on v2; on v1, `401` |
| `Basic` whose text is not base64, or decodes to no colon or to more than one | no credential: `401` |
| any other scheme (`bearer`, `Digest`, `Token` and the rest) | no credential: `401` |

#### Scenario: a tool key in the password position
- **GIVEN** a live tool key for the tool "Example Tracker"
- **WHEN** a tool calls `GET api/v2/players` with `Basic` carrying `anything:` and that key as the password
- **THEN** the call answers as "Example Tracker"

#### Scenario: a personal token sent as Bearer
- **GIVEN** PlayerOne's personal token
- **WHEN** a script sends it to `GET api/v2/mixes` as `Bearer`
- **THEN** the answer is `401`

### Requirement: APIAUTH-003 A credential that does not resolve is refused with a bare 401
A request to v1 or `api/v2/*` whose credential is missing, unreadable or resolves to no player or live tool key MUST be
answered `401` with no body, and the endpoint MUST NOT run. A signed-in browser session MUST NOT stand in for a
credential: a request that carries only the site's sign-in cookie MUST be answered the same way.

| Case | Answer |
|---|---|
| a personal token no player holds | `401` |
| a tool key that was never issued, was revoked, is past its expiry or belongs to a deleted tool | `401` |
| a signed-in player's browser calling the API with no `Authorization` header | `401` |

#### Scenario: a signed-in browser without a token
- **GIVEN** PlayerOne is signed in to PIU Scores in their browser
- **WHEN** the browser opens `GET api/v2/mixes` with no `Authorization` header
- **THEN** the answer is `401` with no body

### Requirement: APIAUTH-004 A tool key works until it is revoked, expires or its tool is deleted
A tool key MUST authenticate from the moment it is issued until it is revoked (see CONSOLE-021), its expiry passes or
its tool is deleted (see CONSOLE-017, PURGE-004), and from the next request after any of these it MUST be refused (see
APIAUTH-003); nothing else ends it, and a key issued with no expiry MUST NOT expire.

#### Scenario: a revoked key
- **GIVEN** the maker of "Example Tracker" revokes the key named "nightly-sync"
- **WHEN** the tool's next request presents that key
- **THEN** the answer is `401`

#### Scenario: an expired key
- **GIVEN** a tool key set to expire at 12:00 UTC on 2026-12-01
- **WHEN** the tool presents it at 12:00 UTC on 2026-12-01
- **THEN** the answer is `401`

### Requirement: APIAUTH-005 A tool is never a player
A tool key MUST NOT address `me` and MUST NOT write: on `api/v2/players/me` and every path under it, a tool key MUST be
answered with a `400` problem document of type `tool-has-no-self` (see APICONV-004) before any other check, and MUST
NOT record anything. Every write the API offers MUST therefore be made with a personal token, as the player it
belongs to.

| Endpoint | With a tool key |
|---|---|
| `POST api/v2/players/me/plays` | `400` `tool-has-no-self`, "Plays are recorded with the player's own token." |
| `POST api/v2/players/me/sittings/close` | `400` `tool-has-no-self`, "Sittings are closed with the player's own token." |
| `GET api/v2/players/me` and its `scores`, `sessions`, `journal` and `stats` | `400` `tool-has-no-self`, pointing at `GET api/v2/players` |
| any v1 endpoint, the writes included | `401` (see APIAUTH-001) |

#### Scenario: a tool posts plays
- **GIVEN** a live tool key for "Example Tracker"
- **WHEN** the tool sends a valid body to `POST api/v2/players/me/plays`
- **THEN** the answer is `400` with the problem type `tool-has-no-self`
- **AND** no play is recorded

### Requirement: APIAUTH-006 Which player a v2 request may address
A v2 endpoint that names a player in its path (`api/v2/players/{playerId}` and the `scores`, `sessions`, `journal` and
`stats` under it) MUST resolve the player as the table says, before it checks any other parameter. A player the
credential may not read MUST be answered `404` with the problem type `not-found` and the detail "No player with that
id is readable with this credential.", the same answer an id no account holds gets, and never `403`.

| Credential | Path names | Resolves to |
|---|---|---|
| Personal token | `me`, in any letter case | the token's own player |
| Personal token | the token's own player's id | the token's own player |
| Personal token | any other id, or text that is not an id | `404` |
| Tool key | `me`, in any letter case | `400` `tool-has-no-self` (see APIAUTH-005) |
| Tool key | the id of a player the tool may read (see SHARE-001) | that player |
| Tool key | any other id, or text that is not an id | `404` |

#### Scenario: a personal token asks for someone else
- **GIVEN** PlayerOne's personal token, and PlayerTwo holds an account
- **WHEN** a script calls `GET api/v2/players/{PlayerTwo's id}/scores` with PlayerOne's token
- **THEN** the answer is `404` with the problem type `not-found`

#### Scenario: a tool asks for a player who never shared with it
- **GIVEN** PlayerThree has never shared with "Example Tracker"
- **WHEN** the tool calls `GET api/v2/players/{PlayerThree's id}`
- **THEN** the answer is the same `404` an unknown id gets

### Requirement: APIAUTH-007 The v2 player lists hold only the players the credential may read
`GET api/v2/players`, `GET api/v2/players/stats` and `GET api/v2/charts/{chartId}/scores` MUST start from the players
the credential may read: a personal token's own player alone, or the players a tool may read (see SHARE-001). A
`community` filter on the first two MUST only narrow that set, to the community's members as the reader sees them - the
tool's maker for a tool key, the token's player for a personal token (see CMTY-006); an empty `community` MUST be no
filter, and a community the reader may not see MUST be answered `404`, "No community by that name is readable with this
credential.", as an unknown name is.

#### Scenario: a personal token lists players
- **GIVEN** PlayerOne's personal token
- **WHEN** a script calls `GET api/v2/players`
- **THEN** the page holds one row, PlayerOne

#### Scenario: a community filter never adds a player
- **GIVEN** "Example Tracker" may read PlayerOne and PlayerTwo
- **AND** the community "Example Club" holds PlayerTwo and PlayerFour
- **WHEN** the tool calls `GET api/v2/players?community=Example Club`
- **THEN** the page holds PlayerTwo alone

### Requirement: APIAUTH-008 v2 takes a set number of requests a minute from each credential
`api/v2/*` MUST limit each credential to a set number of requests a minute, and MUST answer `429` beyond it, with
`Retry-After`, `RateLimit-Remaining` and `RateLimit-Reset`.

#### Scenario: one request past the limit
- **GIVEN** a tool has used its minute's requests
- **WHEN** it sends another request within the same minute
- **THEN** the answer is `429` with `Retry-After`, `RateLimit-Remaining` and `RateLimit-Reset`

### Requirement: APIAUTH-009 Any web page may call the API from a browser
Every v1 partner endpoint (`api/charts`, `api/phoenixScores`, `api/tierlist`, `api/tournaments`, `api/weeklyCharts`) and
every `api/v2/*` endpoint MUST answer cross-origin browser requests from any origin, with any request header and any
method; the credential rules above apply to those requests unchanged.

#### Scenario: a tool's own site reads the catalog
- **GIVEN** a page served from `https://tracker.example.com` holds a tool key
- **WHEN** the page's script calls `GET api/v2/mixes` with the key as `Bearer`
- **THEN** the browser lets the page read the answer
