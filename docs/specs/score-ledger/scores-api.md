---
prefix: SCOREAPI
claims:
  api: ["GET api/v2/players/{playerId}/scores", "GET api/v2/players/{playerId}/journal", "GET api/v2/players/{playerId}/sessions", "GET api/v2/charts/{chartId}/scores", GET api/phoenixScores]
---
# Scores API - a player's bests, plays and sessions for tools

## Purpose

Tools and players' scripts read scores through five endpoints. On v2, a player's records on one mix
(`GET api/v2/players/{playerId}/scores`), every play the player's play history holds (`.../journal`), their sessions
(`.../sessions`), and every readable player's record on one chart (`GET api/v2/charts/{chartId}/scores`). On v1,
`GET api/phoenixScores` pages the personal token's own records on Phoenix or Phoenix 2, each with its PUMBILITY and
PUMBILITY+ value. This spec says what rows each read holds, in what order, how each filter and sort is read and
refused, and what a row carries. Which player a request may address, which players a credential reaches, the mix
parameter, problem documents, paging and cursors are the API specs' (see APIAUTH-006, APIAUTH-007, APICONV-001,
APICONV-003, APICONV-004, APICONV-006 to APICONV-010); what becomes a record and the date it carries are the
personal-best spec's (see BEST-001, BEST-011). The tools that call these reads are not described here.

## Requirements

### Requirement: SCOREAPI-001 A player's scores are their records on one mix, newest first
`GET api/v2/players/{playerId}/scores` MUST list the player's records on the mix named by `mix`, one per chart (see
BEST-001), keeping only records whose chart the mix's catalog holds and that pass every filter sent (see
SCOREAPI-003). The rows MUST be ordered by `recordedAt`, newest first, and then by chart id from highest to lowest,
and a page's `next` MUST continue after the last row's date and chart (see APICONV-008).

#### Scenario: two records, newest first
- **GIVEN** PlayerOne's Phoenix 2 records are a 951,000 on Conflict S20 dated 2026-11-10 and a 978,000 on District 1 D22 dated 2026-11-20
- **WHEN** their script calls `GET api/v2/players/me/scores?mix=Phoenix2`
- **THEN** `data` holds the District 1 D22 row first and the Conflict S20 row second

### Requirement: SCOREAPI-002 What a score row carries
A row on `api/v2/players/{playerId}/scores` and on `api/v2/charts/{chartId}/scores` MUST carry the fields in the
table, and MUST NOT carry a PUMBILITY+ value. `pumbility` MUST be the score's value under the mix's per-chart
PUMBILITY formula (see PMBCALC-001) with co-op charts priced, a record with no plate priced as a Rough Game, rounded
to two decimals; it MUST be null on a mix with no PUMBILITY formula, on a ghost chart (see GHOST-005) and on a record
with no score.

| Field | Holds |
|---|---|
| `chartId` | the chart's id, as `api/v2/charts` gives it |
| `recordedAt` | the record's date (see BEST-011) |
| `source` | where the record came from: `officialImport`, `csv`, `manual`, `api:` followed by the posting tool's name, or null for a record older than sources were kept |
| `score` | the score, or null |
| `letterGrade` | the grade the score earns under the mix's cutoffs, written as the site writes it (`SSS+`), or null with no score |
| `plate` | the plate by its name (`Superb Game`), or null; on Rise, the name of the plate a mark is kept as (see PSCALC-005), so a Full Combo reads `Ultimate Game` |
| `isBroken` | whether the record is broken |
| `pumbility` | as above |
| `judgments` | `perfects`, `greats`, `goods`, `bads`, `misses` and `maxCombo`, where the source carried them (see HISTORY-005, HISTORY-006); null otherwise, never zeros. `maxCombo` alone may be null beside the five counts |

#### Scenario: a score typed in by hand
- **GIVEN** PlayerTwo typed a 978,210 Marvelous Game on a Phoenix chart into the Record Score form
- **WHEN** a tool they shared with reads their Phoenix scores
- **THEN** that row's `source` is `manual` and its `judgments` is null

#### Scenario: a mix with no PUMBILITY
- **GIVEN** PlayerTwo has a record on a Fiesta EX chart
- **WHEN** a tool reads their scores with `mix=FiestaEx`
- **THEN** every row's `pumbility` is null

### Requirement: SCOREAPI-003 The score filters narrow together
Each filter in the table MUST keep only the records it describes, every filter sent MUST apply together, and a
filter left out MUST keep every record. A number, date or `true`/`false` that cannot be read is ignored (see
APICONV-010), and `chartType` is read as a union (see APICONV-009). `minLevel` above `maxLevel` MUST NOT be refused: it
keeps nothing.

| Parameter | Keeps | Refused |
|---|---|---|
| `minLevel`, `maxLevel` | charts at or above, at or below that level on the mix | never |
| `chartType` | charts of any named type: `Single`, `Double`, `HalfDouble`, `CoOp`, `SinglePerformance`, `DoublePerformance` | `invalid-chart-type` (see APICONV-009) |
| `isBroken` | `true`: broken records only; `false`: passes only | never |
| `recordedAfter` | records dated strictly after that instant (see SCOREAPI-004) | never |
| `chartIds` | the named charts only: one comma list of chart ids, blank entries skipped, each id counted once; a list of nothing but commas keeps no record | `invalid-chart-id`, "The chartIds parameter is not a list of chart ids.", when an entry is not a chart id; `too-many-chart-ids`, "The chartIds parameter names too many charts.", past 50 distinct ids |

#### Scenario: one chart's record without paging the rest
- **GIVEN** PlayerThree holds 600 Phoenix records, one on Conflict S20
- **WHEN** their script calls their scores with `mix=Phoenix` and `chartIds` naming Conflict S20's id followed by a trailing comma
- **THEN** `data` holds the Conflict S20 record alone

#### Scenario: fifty-one charts
- **GIVEN** a tool holding a valid tool key and a player who shared with it
- **WHEN** it reads the player's scores with `chartIds` naming 51 different chart ids
- **THEN** the answer is 400 with the problem type `too-many-chart-ids`

### Requirement: SCOREAPI-004 `recordedAfter` and `since` filter on when a play happened, not when it was saved
`recordedAfter` on a player's scores and `since` on their journal MUST compare the date each row carries, which is
when its play happened wherever the source says so (see BEST-011), and never the time PIU Scores saved it, and the
reads in this spec MUST NOT offer the time a row was saved. A score saved after a tool's last check can therefore be
dated before it, and a filter set to that check does not return it: an import run today can bring plays from days ago,
and a Phoenix 2 best read off the official best list can carry the date of the chart's first play (see BEST-011), even
when it was played after the check. A tool that must see every new score re-reads its players' scores or hears of them
through its webhooks (see HOOKS-002, DELIVERY-001).

#### Scenario: a weekend play imported on Monday
- **GIVEN** a tool last read PlayerFour's scores on Sunday 2026-11-22
- **AND** PlayerFour played an S22 on Saturday 2026-11-21 and imported it on Monday 2026-11-23, where it became their record
- **WHEN** the tool reads their scores with `recordedAfter=2026-11-22T00:00:00Z`
- **THEN** the S22 record is not in the answer

### Requirement: SCOREAPI-005 The player reads check in a fixed order
The three player reads MUST check their request in the order the table gives, top to bottom, and answer with the
first refusal they reach.

| Order | `.../scores` | `.../journal` | `.../sessions` |
|---|---|---|---|
| 1 | the player (see APIAUTH-006) | the player | the player |
| 2 | `mix` (see APICONV-003) | `mix` | `mix` |
| 3 | `chartType` | `cursor` (see APICONV-008) | `cursor` |
| 4 | `chartIds` | - | - |
| 5 | `cursor` | - | - |

#### Scenario: an unreadable player and no mix
- **GIVEN** PlayerFive has never shared with "Example Tracker"
- **WHEN** the tool calls `GET api/v2/players/{PlayerFive's id}/journal` with no `mix`
- **THEN** the answer is 404 with the problem type `not-found`, not `mix-required`

### Requirement: SCOREAPI-006 The journal is every play on one mix, newest first
`GET api/v2/players/{playerId}/journal` MUST list every play the player's play history holds on the mix (see HISTORY-001), the plays that
never became a record and stage breaks included, keeping only plays dated at or after `since` when it is sent. The
rows MUST be ordered by `occurredAt`, newest first, then by chart id from highest to lowest; a page's `next` MUST
continue after the last row's date and chart, and a page of 500 carries none (see APICONV-007).

#### Scenario: a play that did not beat the record
- **GIVEN** PlayerSix's record on a Phoenix S21 is 980,000 and an official import later brings a 962,000 play on it
- **WHEN** their script reads their Phoenix journal
- **THEN** both plays are rows, the 962,000 one with `isBest` false

### Requirement: SCOREAPI-007 What a journal row carries
A journal row MUST carry the fields in the table.

| Field | Holds |
|---|---|
| `occurredAt` | when the play happened, as its source dated it (see BEST-011) |
| `source` | where the play came from: `officialImport`, `csv`, `manual`, `api:` followed by the posting tool's name, or `backfill` for history seeded from records before plays were kept |
| `sessionId` | the stored session the play arrived in, which appears in exactly one session's `sessionIds` (see SCOREAPI-008); null for a play older than sessions were kept |
| `chartId` | the chart's id |
| `isBest` | whether the play became the record when it was saved |
| `score`, `letterGrade`, `plate` | as on a score row (see SCOREAPI-002); all null for a stage break |
| `isBroken` | whether the play is broken; always true for a stage break |
| `isStageBroken` | whether the play is a stage break (see BEST-007, HISTORY-004); such a play is never the best |
| `judgments` | as on a score row; a stage break's counts stop where the song did |

#### Scenario: a stage break in the journal
- **GIVEN** PlayerSix's stage broke 70 misses into a Phoenix 2 D23
- **WHEN** their script reads their Phoenix 2 journal
- **THEN** the play's row has `isStageBroken` and `isBroken` true, `isBest` false and a null `score`
- **AND** its `judgments` carry the 70 misses

### Requirement: SCOREAPI-008 Sessions are the player's sessions on one mix, newest first
`GET api/v2/players/{playerId}/sessions` MUST list the player's sessions on the mix, folded from their stored sessions
as UNDO-004 says, every one of them however long the history, ordered by their last play, newest first, with a
`total` of null. A session MUST carry the fields in the table.

| Field | Holds |
|---|---|
| `sessionId` | the newest stored session in it; null for activity older than sessions were kept, which is grouped by mix and day |
| `sessionIds` | every stored session folded into it, oldest first; empty for activity older than sessions were kept |
| `mix` | the mix, by its `api/v2/mixes` name |
| `source` | the source most of its plays came from, written as a journal row's `source` |
| `startedAt`, `lastActivityAt` | when its first and its last play happened |
| `scoreCount` | how many plays it holds |

#### Scenario: a night of imports
- **GIVEN** PlayerSeven imported twice on Phoenix one evening, forty minutes apart
- **WHEN** their script reads their Phoenix sessions
- **THEN** the first row's `sessionIds` lists both imports, oldest first, and its `sessionId` is the second import

#### Scenario: a long history
- **GIVEN** PlayerSeven has 130 Phoenix sessions
- **WHEN** their script reads their Phoenix sessions with `limit=100` and follows `next`
- **THEN** the two pages hold all 130 sessions

### Requirement: SCOREAPI-009 A private player's sessions are empty to everyone but themselves
Where the player's profile is not public (see VISIBLE-001), `GET api/v2/players/{playerId}/sessions` MUST answer an
empty list to every credential but the player's own personal token, a tool they shared with included, while the scores
and journal reads (see SCOREAPI-001, SCOREAPI-006) answer for every player the credential may address (see
APIAUTH-006).

#### Scenario: a tool reads a private player who shared with it
- **GIVEN** PlayerEight's profile is private and they have shared with "Example Tracker"
- **WHEN** the tool calls `GET api/v2/players/{PlayerEight's id}/sessions?mix=Phoenix2`
- **THEN** `data` is empty and `next` is null

### Requirement: SCOREAPI-010 A chart's scores are every readable player's record on it
`GET api/v2/charts/{chartId}/scores` MUST list the record on the chart and mix of every player the credential may
read (see APIAUTH-007), and no one else's. The rows MUST be ordered passes first, then broken records and records
with no score, each part by score from highest to lowest with no score last, then by player id; `total` MUST count
every such record. A chart the mix does not hold MUST be answered 404 with the problem type `not-found` and the detail
"No chart with that id in this mix.", after `mix` is checked and before `cursor` is.

#### Scenario: passes above a higher break
- **GIVEN** "Example Tracker" may read PlayerOne, PlayerTwo and PlayerThree, whose Phoenix records on Conflict S20 are a passing 950,000, a passing 990,000 and a broken 999,000
- **WHEN** the tool calls `GET api/v2/charts/{Conflict S20's id}/scores?mix=Phoenix`
- **THEN** the rows are PlayerTwo, PlayerOne, PlayerThree in that order
- **AND** `total` is 3

### Requirement: SCOREAPI-011 A chart score row names its player first
A row on `api/v2/charts/{chartId}/scores` MUST carry `userId`, the player's PIU Scores `username` and `gameTag`, and
then the fields of a score row (see SCOREAPI-002), in the same order and meaning. `gameTag` MUST be the tag the
player's Phoenix 2 link carries (see IMPMAP-005), else the one their Phoenix link carries, a blank tag counting as
none, else null.

#### Scenario: a player linked only on Phoenix
- **GIVEN** PlayerNine shared with "Example Tracker" and is linked to the tag EXAMPL on Phoenix alone
- **WHEN** the tool reads a Phoenix 2 chart's scores that hold PlayerNine's record
- **THEN** PlayerNine's row has `gameTag` EXAMPL

### Requirement: SCOREAPI-012 `GET api/phoenixScores` pages the token's own records
`GET api/phoenixScores` MUST list the personal token's own records on the mix it reads (see APICONV-001), keeping only
records whose chart the mix's catalog holds and that pass every filter sent (see SCOREAPI-013), sorted as SCOREAPI-014
says, and MUST answer one page of them as `page`, `count` (the rows on this page), `totalResults` (every matching
record) and `results`. `Count` MUST default to 50 and is not bounded: a `Count` of 0 or below answers no rows. `Page`
MUST read the first page when it is missing or below 1, and `page` MUST echo the value read, 0 when `Page` is left out.

#### Scenario: the second page
- **GIVEN** PlayerTen holds 120 Phoenix records
- **WHEN** their script calls `GET api/phoenixScores?Page=2&Count=50`
- **THEN** `results` holds records 51 to 100, `count` is 50 and `totalResults` is 120

### Requirement: SCOREAPI-013 The v1 filters and how each is refused
Each v1 filter in the table MUST keep only the records it describes, every filter sent MUST apply together, and a
value that cannot be read is refused with the table's sentence as a 400 body (see APICONV-002). A number or a `true`
or `false` that cannot be read is ignored (see APICONV-010).

| Parameter | Accepts | Keeps | Refused with |
|---|---|---|---|
| `MinLevel`, `MaxLevel` | a number | charts at or above, at or below that level | - |
| `ChartType` | a type's name in any letter case; a number, or names joined by commas, are not refused but read as one type, so the filter can keep other charts or none | that type's charts | "ChartType is invalid, valid values: Single, Double, SinglePerformance, DoublePerformance, CoOp, HalfDouble" |
| `MinLetterGrade` | a grade as the site writes it (`SSS+`) or by its spelled-out name (`SSSPlus`), in any letter case | records whose score earns that grade or better under the mix's cutoffs; a record with no score is left out | "MinLetterGrade is invalid, valid values: " and every grade from F to SSS+ |
| `MinPlate` | a plate's name with or without its spaces, in any letter case (`Superb Game`, `superbgame`); a number or names joined by commas are not refused | records with that plate or a better one; a record with no plate is left out | "MinPlate is invalid, valid values: " and every plate from Rough Game to Perfect Game |
| `IsBroken` | `true` or `false` | broken records only, or passes only | - |

#### Scenario: a plate floor
- **GIVEN** PlayerTen's Phoenix records are an Extreme Game on Conflict S20, a Superb Game on District 1 D22 and a broken record with no plate
- **WHEN** their script calls `GET api/phoenixScores?MinPlate=Superb Game`
- **THEN** `results` holds the Extreme Game and the Superb Game records

### Requirement: SCOREAPI-014 How v1 sorts
`SortBy` MUST take one of `RecordedDate` (the default), `Score`, `LetterGrade`, `Plate`, `Level`, `Pumbility` and
`PumbilityPlus` in any letter case, and `SortDir` either `Desc` (the default) or `Asc` in any letter case; records with
no value to sort by MUST come last in either direction, and ties MUST fall newest first. Checks run `SortBy`,
`SortDir`, `ChartType`, `MinLetterGrade`, `MinPlate` and then `Mix`, and the first value refused answers.

| Refused | Body |
|---|---|
| `SortBy` | "SortBy is invalid, valid values: RecordedDate, Score, LetterGrade, Plate, Level, Pumbility, PumbilityPlus" |
| `SortDir` | "SortDir is invalid, valid values: Asc, Desc" |

#### Scenario: sorting by PUMBILITY
- **GIVEN** PlayerTen's Phoenix records are a 995,000 on District 1 D22, a 985,000 on Conflict S20 and a broken record with no score
- **WHEN** their script calls `GET api/phoenixScores?SortBy=Pumbility`
- **THEN** `results` lists District 1 D22, then Conflict S20, then the broken record

### Requirement: SCOREAPI-015 What a v1 score row carries
A v1 row MUST carry `plate` by its name, `letterGrade` as the site writes it under the mix's cutoffs, `score`,
`pumbility`, `pumbilityPlus`, `isBroken`, `recordedDate` (see BEST-011) and `chart`, the chart's `id`, `type`,
`shorthand`, `level`, `noteCount` and its `song`'s `name`, `type` and `imagePath`, written as a `GET api/charts` row
is (see CATALOG-015). `pumbility` MUST be the score's value under the mix's per-chart PUMBILITY formula (see
PMBCALC-001) with co-op charts priced, and `pumbilityPlus` its PUMBILITY+ value (see MOM-008), each pricing a record
with no plate as a Rough Game, rounded to two decimals, and null on a record with no score.

#### Scenario: a broken record with no score
- **GIVEN** PlayerTen holds a broken record with no score on District 1 D22
- **WHEN** their script calls `GET api/phoenixScores`
- **THEN** that row's `score`, `letterGrade`, `plate`, `pumbility` and `pumbilityPlus` are null and `isBroken` is true
