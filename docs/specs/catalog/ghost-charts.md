---
prefix: GHOST
---
# Ghost charts - charts that keep a score and count toward nothing

## Purpose

Some charts a game offers stand apart from its ordinary list. RISE's Skill Up mixes are one kind: each one plays four
short sections of other songs in one go, and opens only to a player who has cleared its Skill Up stage. The half-doubles
Phoenix 2 borrows from RISE are another: the arcade opens them to a player with a linked RISE account, and the official
site keeps no score of them. PIU Scores keeps such a chart as a ghost chart. A player's score on it is recorded, ranked on the chart and shown wherever that
player's scores are shown, and it moves nothing a player or a chart is measured by. A title can still ask for one (see
TITLE-023). This spec says what makes a chart a ghost, what ghosts stay out of and where they show. RISE's own Skill Up
mode is not described here.

## Requirements

### Requirement: GHOST-001 A chart is a ghost on one mix at a time
The catalog MUST say, for each mix that holds a chart, whether the chart is a ghost there, and a chart that is a ghost
on one mix MUST NOT be one on another unless that mix says so too. In every other way a ghost chart MUST be a chart of
its mix like any other: it has a song, a type and a level, and a note count and the version it was added in where the
catalog knows them (see CATALOG-005).

#### Scenario: a ghost on one mix, ordinary on another
- **GIVEN** a half-double that Rise holds as an ordinary chart and another mix holds as a ghost
- **WHEN** the two mixes' charts are read
- **THEN** it is an ordinary chart on Rise
- **AND** it is a ghost chart on the other mix

### Requirement: GHOST-002 A ghost chart counts toward nothing
A ghost chart MUST NOT be one of the charts, and a score on one MUST NOT be one of the scores, that anything in the
table is worked out from, drawn from or lists.

| Of | Left out of |
|---|---|
| a player's numbers | PUMBILITY and its pools, competitive level, total rating, clears, highest level and every average, every number NUMBERS-002 counts, and everything a recap counts (see DECK-002) |
| folders | a folder's size, its passes, its completion and level, its lamps and its debuts |
| a chart's place among others | tier lists, scoring levels and similar charts |
| picks and draws | suggested charts, weekly boards, the Daily Step, random charts and the Chart Randomizer |
| lists of a mix's charts | the chart list, a song's, an artist's and a mix's page and what changed on it, the tier list pages, a profile's folders, a comparison of two players, the sitemap and a version's chart counts |

#### Scenario: a pass that moves nothing
- **GIVEN** PlayerOne's hardest Rise pass is an S20, and Midnight Sonata S23 is a ghost chart on Rise
- **WHEN** they record a pass on Midnight Sonata S23
- **THEN** their PUMBILITY, competitive level, clears and highest level on Rise are what they were
- **AND** their S23 folder still holds no pass

#### Scenario: the weekly draw
- **GIVEN** Rise holds ghost charts at S20
- **WHEN** Rise's weekly board rotates
- **THEN** its S20 chart is not a ghost chart

### Requirement: GHOST-003 Where a ghost chart shows
A ghost chart MUST show in each place in the table the way any other chart does there. A chart page's links to the song's
other charts MUST join ghost charts to ghost charts and the rest to the rest, whether one song holds both kinds or two
songs share a name.

| Place | What of it shows |
|---|---|
| its chart page and its details, from a link or from any place here | the chart, its leaderboard, the player's records on it and the form to record one |
| the search box in the app bar, and the chart picker of the Quick Record widget | the chart, by its name and difficulty |
| `/Titles` | the chart a title names |
| the Sessions page and the session's Discord card | the scores the session holds on it |
| the score file a player downloads (see ACCOUNT-010) | the score they hold on it |
| the v2 API | as GHOST-005 says |

#### Scenario: found by name
- **GIVEN** Midnight Sonata S23 is a ghost chart on Rise, and a visitor's mix in view is Rise
- **WHEN** they type "midnight sonata" in the search box
- **THEN** Midnight Sonata is listed, with its S23

#### Scenario: one song with both kinds
- **GIVEN** Conflict holds an S20 and a D24 on Phoenix 2, and an HD21 and an HD18 that are ghost charts there
- **WHEN** a visitor opens Conflict HD21's page on Phoenix 2
- **THEN** it links to Conflict HD18 and to neither the S20 nor the D24

#### Scenario: two songs with one name
- **GIVEN** Rise holds the song Galactic Terminus at S18 and S20, and a ghost chart named Galactic Terminus at S19
- **WHEN** a visitor opens the ghost chart's page
- **THEN** it links to no other chart of Galactic Terminus

### Requirement: GHOST-004 A score on a ghost chart is recorded like any other
A play on a ghost chart MUST be taken everywhere a play on its mix is taken - the chart's own form, a score file and
the score APIs - and MUST be kept, journaled and ranked on the chart's leaderboard as a play on any other chart is.

#### Scenario: a play posted by a tool
- **GIVEN** Midnight Sonata S23 is a ghost chart on Rise
- **WHEN** a tool posts PlayerTwo's pass on "Midnight Sonata", `Single`, 23 to `POST api/v2/players/me/plays` for Rise
- **THEN** the play is recorded as PlayerTwo's best on that chart
- **AND** the chart's leaderboard lists it

### Requirement: GHOST-005 The v2 API lists ghost charts and marks them
`GET api/v2/charts`, `GET api/v2/charts/{chartId}`, `GET api/v2/songs` and `GET api/v2/players/{playerId}/scores` MUST
answer with ghost charts included, with nothing sent to ask for them. A chart row MUST carry `isGhost`, `true` on a
ghost chart and `false` on any other, and a score row on a ghost chart MUST carry a `pumbility` of `null`.

#### Scenario: a ghost on the chart list
- **GIVEN** Midnight Sonata S23 is a ghost chart on Rise
- **WHEN** a tool calls `GET api/v2/charts?mix=Rise`
- **THEN** its row reads `level` 23 and `isGhost` `true`

#### Scenario: a score that is worth nothing
- **GIVEN** PlayerThree's record on Midnight Sonata S23 is a pass at 962,000
- **WHEN** a tool calls `GET api/v2/players/{playerId}/scores?mix=Rise` for PlayerThree
- **THEN** the row on that chart reads `score` 962000 and `pumbility` `null`

### Requirement: GHOST-006 A score on a ghost chart earns no highlight of its own
A score on a ghost chart MUST ride its announcement and its stored session with no highlight, and MUST NOT be a big win.
A title that score completes MUST be announced, kept and shown the way any title is (see BIGWIN-004).

#### Scenario: a Perfect Game on a ghost chart
- **GIVEN** PlayerFour already holds the title Midnight Sonata S23 asks for, and nobody else has a Perfect Game on it
- **WHEN** their Perfect Game on it is announced
- **THEN** the score is on the session with no highlight
- **AND** the batch has no big win

#### Scenario: the first pass
- **GIVEN** PlayerFive has no record on Guitar Reverie S13
- **WHEN** their first pass on it is announced
- **THEN** the batch's one big win is the title `[DRILL & JACK S] LV.1`
