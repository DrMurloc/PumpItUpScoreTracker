---
prefix: RANDAPI
claims:
  api: [GET api/charts/random, GET api/v2/charts/random]
  discord: [/piu random]
---
# Random charts - the API's random draws and /piu random

## Purpose

Charts can be drawn at random without opening the Chart Randomizer: a script or partner tool calls
`GET api/charts/random` (v1) or `GET api/v2/charts/random`, and anyone in a Discord server with the PIU Scores bot
runs `/piu random`. Each surface turns its own inputs into draw settings and draws once; a linked player can also draw
from one of their presets by name, which deals the preset's plan. This spec says what each surface accepts, what it
turns each input into, the order its checks run in and what it answers. How a draw picks charts from its settings (see
DRAWSET-001), how a plan's cards are dealt (see DRAWPLAN-001), the presets themselves (see PRESET-001), who may call
the API (see APIAUTH-001), the conventions every endpoint shares (see APICONV-001) and how a bot reply renders (see
BOT-017) have their own specs. Discord carries the command and shows the reply; its behavior is not described here.

## Requirements

### Requirement: RANDAPI-001 Three ways to draw, and what each draws when not told
`GET api/charts/random`, `GET api/v2/charts/random` and `/piu random` MUST each draw once from the charts of one mix
(see DRAWSET-001), with repeats off, and MUST answer the charts in a random order; `/piu random` with a preset MUST
draw as RANDAPI-011 says instead. When the filters reach fewer charts than the count asked for with repeats off, the
draw MUST answer every chart they reach, as DRAWSET-013 says. With an input left out, each surface MUST draw as the
table says.

| | `GET api/charts/random` | `GET api/v2/charts/random` | `/piu random` |
|---|---|---|---|
| Who may draw | a player's personal token (see APIAUTH-001) | a personal token or a tool key (see APIAUTH-001) | anyone in the channel; with `preset`, a player whose Discord account is linked (see BOT-004) |
| Mix | Phoenix (see APICONV-001) | none: `mix` is required (see APICONV-003) | Phoenix 2 |
| Count | 5 | 5 | 3, and at most 10 |
| Chart types | Singles and Doubles | every chart type the mix has except co-op | Singles |
| Levels | 1 to 29 | 1 to 29 | 1 to 29 |
| Song types | every one | every one | every one |
| Versions and channels | every one | every one | every one |

#### Scenario: a bare v1 call
- **GIVEN** a script holding PlayerOne's personal token
- **WHEN** it calls `GET api/charts/random` with no parameters
- **THEN** the answer holds 5 Phoenix singles or doubles, no chart twice

#### Scenario: asking for more than the filters reach
- **GIVEN** the Phoenix catalog holds 3 singles at level 26
- **WHEN** a tool calls `GET api/v2/charts/random?mix=Phoenix&chartTypes=Single&minLevel=26&maxLevel=26&count=10`
- **THEN** the draw holds those 3 charts, each once

### Requirement: RANDAPI-002 What the v1 query string becomes
`GET api/charts/random` MUST read its query parameters as the table says. A `ChartTypes` or `SongTypes` value MUST be
one name, matched in exactly its letter case, and several are given by repeating the parameter. A number MUST be read
as the name at that place in the type's list - `Single`, `Double`, `SinglePerformance`, `DoublePerformance`, `CoOp`,
`HalfDouble` for chart types from 0, `Arcade`, `ShortCut`, `FullSong`, `Remix` for song types from 0 - and a number past
the list MUST be accepted and add nothing; names joined by commas in one value MUST be read as one name rather than a
list, without a refusal (`Single,Double` reads as `Double`).

| Parameter | Becomes |
|---|---|
| `Mix` | the mix drawn from (see APICONV-001) |
| `Count` | how many charts to draw; below 1 is refused (see RANDAPI-004) |
| `ChartTypes` | the folders drawn from: `Single` the Singles folder, `Double` the Doubles folder, `CoOp` the co-op charts; a value that is none of these three, another chart type's name or no name at all, MUST be dropped without a refusal, and a request whose every value is dropped draws from no folder |
| `SongTypes` | the song cuts drawn from: `Arcade`, `ShortCut`, `FullSong`, `Remix`; any other name is refused (see RANDAPI-004) |
| `LevelMin`, `LevelMax` | the lowest and highest level drawn, 1 and 29 when left out; a co-op chart is in range when its player count is |
| `Bucket` | a minimum the draw must meet (see RANDAPI-003) |

#### Scenario: a chart type the endpoint does not know
- **GIVEN** a script holding PlayerOne's personal token
- **WHEN** it calls `GET api/charts/random?ChartTypes=Single&ChartTypes=Singles`
- **THEN** the answer holds singles only, with no refusal

#### Scenario: co-op outside the level range
- **GIVEN** the Phoenix catalog holds co-op charts for 2 to 5 players
- **WHEN** a script calls `GET api/charts/random?ChartTypes=CoOp&LevelMin=10`
- **THEN** the answer holds no chart

### Requirement: RANDAPI-003 What a v1 bucket asks for
Each `Bucket` value MUST be read as `<what>:<at least>`, `<at least>` a whole number of 1 or more, and MUST ask the draw
for at least that many charts of `<what>`, read as the table says; the minimums MUST be drawn before the rest of the
count, as DRAWSET-015 and DRAWSET-016 say, so buckets that add up to more than `Count` MUST draw more charts than
`Count`. A later bucket written the same way as an earlier one MUST replace it. A bucket MUST be refused with a 400
whose body is "`<bucket>` is an invalid bucket. Examples: 'Single:5', '22:3', 'D23:2', 'S21,S22,D23:4'" when
`<at least>` is missing, not a whole number or below 1, when it has more than one colon, or when no row reads its
`<what>`; a bucket with no colon at all MUST fail with the error page (see APICONV-005).

| `<what>` | Asks for | Within `ChartTypes` and the level range |
|---|---|---|
| a chart type's name, exactly: `Single`, `Double`, `SinglePerformance`, `DoublePerformance`, `CoOp`, `HalfDouble` | that type's folder: Singles for `Single` and `SinglePerformance`, Doubles for `Double`, `DoublePerformance` and `HalfDouble`, co-op for `CoOp` | yes |
| chart type names joined by commas (`Single,CoOp`) | one chart type's folder, read as RANDAPI-002 reads such a value (`Single,CoOp` reads as `CoOp`); names that read as no chart type (`SinglePerformance,CoOp`) fail with the error page (see APICONV-005) | yes |
| `0` to `5` | the chart type at that place in the first row, `0` `Single` to `5` `HalfDouble`; never a level | yes |
| any other number, `22` among them | the request fails with the error page (see APICONV-005) | - |
| one folder's shorthand in any letter case (`S19`, `d23`, `SP20`, `HD22`, `C3`, `CoOp4`) | that folder's charts; a co-op folder is a player count from 2 to 5, and any other count asks for nothing | no: the folder is drawn whatever they say |
| folders joined by commas (`S21,S22,D23`) | the charts of those folders together; a folder written as anything but `S`, `D` or `C` and its level (`SP21`, `HD22`, `CoOp3`) is accepted but adds nothing | no |

#### Scenario: a folder minimum outside the level range
- **GIVEN** the Phoenix catalog holds S19 charts and charts at every level from 20 up
- **WHEN** a script calls `GET api/charts/random?LevelMin=20&Bucket=S19:2`
- **THEN** the answer holds at least 2 S19 charts

#### Scenario: buckets past the count
- **GIVEN** the Phoenix catalog holds dozens of singles and doubles
- **WHEN** a script calls `GET api/charts/random?Count=5&Bucket=Single:4&Bucket=Double:3`
- **THEN** the answer holds 7 charts, at least 4 singles and at least 3 doubles

### Requirement: RANDAPI-004 The order v1 checks run in
`GET api/charts/random` MUST check its parameters in the order of the table and refuse the first that fails with a
400 whose body is the table's sentence (see APICONV-002), drawing nothing.

| Order | Checks | Refused with |
|---|---|---|
| 1 | `Mix` | "Mix is invalid, valid values: Phoenix, Phoenix2" (see APICONV-001) |
| 2 | every `SongTypes` value | "Invalid Song Type. Options are: Arcade,ShortCut,FullSong,Remix" |
| 3 | `Count` | "Invalid count, minimum is 1" |
| 4 | each `Bucket`, in the order sent | RANDAPI-003's sentence for that bucket |
| 5 | `LevelMin` from 1 to 29 | "Minimum Difficulty Level  must be between 1 and 29" |
| 6 | `LevelMax` from 1 to 29 | "Maximum Difficulty Level  must be between 1 and 29" |
| 7 | `LevelMin` no higher than `LevelMax`; equal is accepted | "Minimum Difficulty must be less than Maximum Difficulty" |

#### Scenario: two mistakes at once
- **GIVEN** a script holding PlayerOne's personal token
- **WHEN** it calls `GET api/charts/random?Count=0&LevelMin=40`
- **THEN** the answer is 400 with the body "Invalid count, minimum is 1"

### Requirement: RANDAPI-005 What the v2 query string becomes
`GET api/v2/charts/random` MUST read its query parameters as the table says. `chartTypes`, `songTypes` and `channel`
MUST be read as unions the way every v2 list parameter is (see APICONV-009); `bucket` MUST NOT be: a comma inside a
bucket joins folders, and several buckets are given by repeating the parameter.

| Parameter | Becomes |
|---|---|
| `mix` | the mix drawn from (see APICONV-003) |
| `count` | how many charts to draw; below 1 is refused (see RANDAPI-007) |
| `chartTypes` | the folders drawn from, any of the six chart types naming its folder: `Single` and `SinglePerformance` the Singles folder, `Double`, `DoublePerformance` and `HalfDouble` the Doubles folder, `CoOp` the co-op charts |
| `songTypes` | the song cuts drawn from |
| `minLevel`, `maxLevel` | the lowest and highest level drawn, 1 and 29 when left out; a co-op chart is in range when its player count is |
| `addedInVersion`, `addedByVersion`, `addedAfterVersion`, `addedAfter`, `debutedInVersion`, `debut` | the versions drawn from, kept as VERSION-005 says, an unknown name refused as VERSION-006 says, and a filter that leaves no version answered as VERSION-007 says |
| `channel` | the channels drawn from (see CHANNEL-008, CHANNEL-009) |
| `bucket` | a minimum the draw must meet (see RANDAPI-006) |

#### Scenario: half-doubles on Rise
- **GIVEN** Rise holds singles and half-doubles
- **WHEN** a tool calls `GET api/v2/charts/random?mix=Rise&chartTypes=HalfDouble`
- **THEN** the draw holds charts of the Doubles folder and no single

#### Scenario: a Rise draw with no chart types named
- **GIVEN** Rise holds 10 singles and 10 half-doubles
- **WHEN** a tool calls `GET api/v2/charts/random?mix=Rise&count=20`
- **THEN** the draw holds all 20, the singles and the half-doubles

### Requirement: RANDAPI-006 What a v2 bucket asks for
Each `bucket` value MUST be read as `<what>:<at least>`, `<at least>` a whole number of 1 or more, and MUST ask the draw
for at least that many charts of `<what>`, read as the table says in the order of its rows; an empty value MUST be
skipped. The minimums MUST be drawn before the rest of the count, as DRAWSET-015 and DRAWSET-016 say, so buckets that
add up to more than `count` MUST draw more charts than `count`, and a later bucket written the same way as an earlier
one MUST replace it. A bucket MUST be refused with the `invalid-bucket` problem (see RANDAPI-007) when it has no colon
or more than one, when `<at least>` is not a whole number of 1 or more, or when no row reads its `<what>`.

| `<what>` | Asks for | Within `chartTypes` and the level range |
|---|---|---|
| a level from 1 to 29 | charts at that level, and co-op charts for that many players | yes |
| `0` | the Singles folder | yes |
| a chart type's name in any letter case | that type's folder, as RANDAPI-005 maps it | yes |
| chart type names joined by commas (`Single,Double`) | one chart type's folder, not a list (`Single,Double` reads as `Double`); names that read as no chart type (`SinglePerformance,CoOp`) are refused | yes |
| one folder's shorthand in any letter case (`S19`, `d23`, `HD22`, `C3`) | that folder's charts; a co-op folder is a player count from 2 to 5, and any other count asks for nothing | no: the folder is drawn whatever they say |
| folders joined by commas (`S21,S22,D23`) | the charts of those folders together; a folder written as anything but `S`, `D` or `C` and its level (`SP21`, `HD22`, `CoOp3`) is accepted but adds nothing | no |

#### Scenario: a level minimum
- **GIVEN** Phoenix 2 holds more than three charts at level 22
- **WHEN** a tool calls `GET api/v2/charts/random?mix=Phoenix2&count=5&bucket=22:3`
- **THEN** the draw holds at least 3 charts at level 22

#### Scenario: a bucket with no count
- **GIVEN** a tool holding a valid tool key
- **WHEN** it calls `GET api/v2/charts/random?mix=Phoenix2&bucket=S20`
- **THEN** the answer is 400 with the `invalid-bucket` problem, titled "'S20' is not a valid bucket."

### Requirement: RANDAPI-007 The order v2 checks run in
`GET api/v2/charts/random` MUST check its parameters in the order of the table and refuse the first that fails with
the table's 400 problem document (see APICONV-004), drawing nothing; a version filter that leaves no version MUST be
answered with its empty draw at the place the table gives it (see VERSION-007).

| Order | Checks | Problem code | `title` | `detail` |
|---|---|---|---|---|
| 1 | `mix` | `mix-required` | see APICONV-004 | see APICONV-004 |
| 2 | `count` at least 1 | `invalid-count` | "count must be at least 1." | none |
| 3 | the version parameters | `invalid-version` | see VERSION-006 | see VERSION-006 |
| 4 | `channel` | `invalid-channel` | see CHANNEL-009 | see CHANNEL-009 |
| 5 | `chartTypes` | `invalid-chart-type` | see APICONV-009 | see APICONV-009 |
| 6 | `songTypes` | `invalid-song-type` | see APICONV-009 | see APICONV-009 |
| - | a version filter that leaves no version: the empty draw, before the checks below | - | - | - |
| 7 | each `bucket`, in the order sent | `invalid-bucket` | "'`<bucket>`' is not a valid bucket." | "Examples: 'Single:5', '22:3', 'D23:2', 'S21,S22,D23:4'" |
| 8 | `minLevel`, then `maxLevel`, from 1 to 29 | `invalid-level` | "A level parameter is out of range." | "Valid range: 1–29" |
| 9 | `minLevel` no higher than `maxLevel`; equal is accepted | `invalid-level` | "minLevel must not exceed maxLevel." | none |

#### Scenario: a bad count and a bad bucket
- **GIVEN** a tool holding a valid tool key
- **WHEN** it calls `GET api/v2/charts/random?mix=Phoenix&count=0&bucket=Single`
- **THEN** the answer is 400 with the `invalid-count` problem

#### Scenario: levels the wrong way round
- **GIVEN** a tool holding a valid tool key
- **WHEN** it calls `GET api/v2/charts/random?mix=Phoenix2&minLevel=24&maxLevel=20`
- **THEN** the answer is 400 with the `invalid-level` problem, titled "minLevel must not exceed maxLevel."

### Requirement: RANDAPI-008 What the two endpoints answer
The endpoints MUST answer a draw as the table says, each chart as the mix drawn from holds it, and a draw that reaches
no chart MUST answer the table's empty form.

| Endpoint | Answers | Empty draw |
|---|---|---|
| `GET api/charts/random` | a JSON array of the drawn charts with no envelope, each row carrying the fields `GET api/charts` gives a row (see CATALOG-015) | an empty array |
| `GET api/v2/charts/random` | a v2 list laid out as APICONV-006 gives it for this read, its `data` the drawn charts as v2 chart rows (see CATALOG-018): one page, `limit` and `total` the number drawn, `next` null | an empty `data`, `limit` and `total` 0 |

#### Scenario: two charts on v1
- **GIVEN** a Phoenix draw of Conflict S20 and District 1 D22
- **WHEN** a script calls `GET api/charts/random?Count=2`
- **THEN** the answer is an array of two rows, one with `shorthand` "S20" and one with "D22"

#### Scenario: four charts on v2
- **GIVEN** a Phoenix 2 draw of 4 charts
- **WHEN** a tool calls `GET api/v2/charts/random?mix=Phoenix2&count=4`
- **THEN** the answer's `data` holds 4 chart rows, `limit` and `total` are 4 and `next` is null

### Requirement: RANDAPI-009 What `/piu random`'s options become
`/piu random` MUST offer the options in the table, all optional, and MUST read them as the table says; with a
`preset` that is not blank, every other option MUST be ignored and the draw MUST be RANDAPI-011's. Without one, the
draw MUST take every song type, version and channel.

| Option | Offers | Becomes |
|---|---|---|
| `count` | a whole number from 1 to 10 | how many charts to draw, held to 1 to 10; 3 when left out |
| `type` | Singles, Doubles, Co-Op | Singles the Singles folder, Doubles the Doubles folder (half-doubles on Rise), Co-Op every co-op chart for 2 to 5 players; Singles when left out |
| `min-level`, `max-level` | a level from 1 to 29 | the lowest and highest level drawn for Singles and Doubles, 1 and 29 when left out, swapped when the lowest is above the highest; Co-Op ignores them |
| `mix` | Phoenix, Phoenix 2, Rise, Rise Arcade | the mix drawn from; Phoenix 2 when left out |
| `preset` | the invoker's presets, as RANDAPI-012 offers them | the preset to draw from instead (see RANDAPI-011) |

#### Scenario: levels typed the wrong way round
- **GIVEN** PlayerThree's Discord account is linked to no PIU Scores account
- **WHEN** PlayerThree runs `/piu random` with `min-level` 22 and `max-level` 18
- **THEN** the reply draws Phoenix 2 singles from level 18 to 22

#### Scenario: doubles on Rise
- **GIVEN** Rise holds more than three half-doubles from level 14 to 16
- **WHEN** a player runs `/piu random` with `mix` Rise, `type` Doubles, `min-level` 14 and `max-level` 16
- **THEN** the reply draws three Rise half-doubles from level 14 to 16

### Requirement: RANDAPI-010 What `/piu random` answers
`/piu random` MUST answer the channel (see BOT-004), in the reply's language (see BOT-007), with a card as the table
lays it out, the drawn charts in the draw's order, rendered as every card is (see BOT-017 to BOT-021); a draw that
reaches no chart MUST be answered "No charts matched those settings." instead.

| Part | Shows |
|---|---|
| the header | "Drew 1 chart" or "Drew {count} charts", over "{type} · levels {lowest}–{highest} · {mix}" for Singles and Doubles, or "Co-Op · {mix}" for Co-Op, {type} "Singles" or "Doubles" |
| each chart | beside its song's jacket, its difficulty bubble (see BOT-018), its song name linked to its id address (see CPAGE-005), and its video link (see VIDEO-005) |
| the footer | the mix's logo and "{mix} · PIU Scores", in the mix's accent color |

#### Scenario: an empty draw
- **GIVEN** no Phoenix 2 chart can be drawn from the options given
- **WHEN** a player runs `/piu random` with them
- **THEN** the channel sees "No charts matched those settings."

#### Scenario: three doubles
- **GIVEN** Phoenix 2 holds more than three doubles from level 20 to 22
- **WHEN** a player runs `/piu random` with `type` Doubles, `min-level` 20 and `max-level` 22
- **THEN** the card is headed "Drew 3 charts" over "Doubles · levels 20–22 · Phoenix 2"

### Requirement: RANDAPI-011 `/piu random` from a preset
With a `preset`, `/piu random` MUST deal the plan of the invoker's preset of that name once (see DRAWPLAN-001),
matched in any letter case with the spaces around it ignored, on the mix the preset was set on, with every bucket and
rule it holds. Where they have the name on several mixes, it MUST deal the one whose mix stands behind the name (see
RANDAPI-012), and the one on the newest of them when none does. A filter that asks about scores MUST ask about those
of the invoker's linked player. It MUST answer as the table says, in the reply's language (see BOT-007) except where
BOT-007 keeps a reply in English.

| Case | Reply |
|---|---|
| the invoker's Discord account is not linked | the English line telling them to connect Discord on their Account page (see BOT-015), and no draw |
| the invoker has no preset of that name | "You don't have a saved preset called "{name}"." |
| the plan deals no card | ""{name}" didn't match any charts right now." |
| a draw | RANDAPI-010's card, headed "Drew {count} — {saved name}", {count} every card dealt, over "Your saved randomizer settings", and listing at most the first 10 in the order of play |

#### Scenario: a preset with two buckets
- **GIVEN** PlayerOne's Discord account is linked, and their preset "Quarterfinals" deals 2 cards from D20 to D22 and 4 from S18 to S22, on Phoenix 2
- **WHEN** PlayerOne runs `/piu random` with `preset` "quarterfinals" and `mix` Phoenix
- **THEN** the channel sees six Phoenix 2 charts, two of them Doubles, in a random order
- **AND** the card is headed "Drew 6 — Quarterfinals"

#### Scenario: the older one of two
- **GIVEN** PlayerOne's Discord account is linked, and they have a preset "Finals" on Phoenix and another on Phoenix 2
- **WHEN** PlayerOne runs `/piu random` with `preset` "Finals (Phoenix)"
- **THEN** the channel sees Phoenix charts, dealt from the preset on Phoenix

#### Scenario: a preset that is not there
- **GIVEN** PlayerOne's Discord account is linked and they have no preset named "Bracket Warmup"
- **WHEN** PlayerOne runs `/piu random` with `preset` "Bracket Warmup"
- **THEN** the channel sees "You don't have a saved preset called "Bracket Warmup"."

#### Scenario: an unlinked player names a preset
- **GIVEN** PlayerFour's Discord account is linked to no PIU Scores account
- **WHEN** PlayerFour runs `/piu random` with `preset` "Bracket Warmup"
- **THEN** the reply tells PlayerFour to connect Discord on their Account page
- **AND** no chart is drawn

### Requirement: RANDAPI-012 The `preset` choices
While a player types into `/piu random`'s `preset`, the bot MUST offer the names of their presets, whichever mix each
is on, that contain what they typed, in any letter case with the spaces around it ignored, every one when nothing is
typed, in name order and at most 25 (see BOT-008). A name they have on several mixes MUST be offered once for each,
the newest first, with the mix behind it, such as "Finals (Phoenix 2)". A player whose Discord account is not linked
MUST be offered none.

#### Scenario: two of three match
- **GIVEN** PlayerOne's Discord account is linked and they saved "Bracket Warmup", "Brackets Finals" and "Stamina"
- **WHEN** PlayerOne types "brac" into `preset`
- **THEN** the choices are "Bracket Warmup" and "Brackets Finals"

#### Scenario: one name on two mixes
- **GIVEN** PlayerOne's Discord account is linked, and they have a preset "Finals" on Phoenix and another on Phoenix 2
- **WHEN** PlayerOne types "fin" into `preset`
- **THEN** the choices are "Finals (Phoenix 2)" and "Finals (Phoenix)", in that order
