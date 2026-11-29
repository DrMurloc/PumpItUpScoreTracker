---
prefix: PLAYAPI
claims:
  api: [POST api/v2/players/me/plays, POST api/v2/players/me/sittings/close]
---
# Plays API - plays a tool posts for a player, gathered into sittings

## Purpose

A tool holding a player's personal token posts the plays it saw that player make to `POST api/v2/players/me/plays`, on
any Phoenix-scored mix. It is how RISE scores arrive as they are played: RISE and Rise Arcade have no official site to
import from, and the PIU Scores Watcher, a separate Windows app (see IMPORT-004), reads each result screen and posts
it here; any other tool may post the same way, and the spreadsheet upload and the Record Score form take RISE scores
too (see SHEET-001, RECORD-001). Each request is checked whole, and one bad play refuses all of it. An accepted play
goes into the player's play history and raises their record where it beats it; on Rise and Rise Arcade a judged play
also enters that mix's Weekly Charts and Daily Step boards as it is recorded (see WEEKLY-025, DAILY-016).
The API gathers a player's plays into
**sittings**: a sitting is one stored session (see UNDO-001), which the site's sessions fold together with the
player's other stored sessions (see UNDO-004); a play joins a sitting by its own play time, and a sitting closes by
when plays last arrived. A sitting is announced once, when the tool closes it with
`POST api/v2/players/me/sittings/close` or when the mix's quiet window passes with nothing arriving. A judged pass
also fills in a chart's note count where PIU Scores has none. This spec says what the two endpoints take and refuse,
what an accepted play leaves behind, and how sittings open, close and are announced. Which credential may call them,
the problem document every refusal is, what makes a record, the score formula and the awards, what an announcement
sets off, and the other ways scores reach PIU Scores (see IMPORT-002) have their own specs; the PIU Scores Watcher and
any other tool are not described here.

## Requirements

### Requirement: PLAYAPI-001 A personal token posts its own player's plays on a Phoenix-scored mix
`POST api/v2/players/me/plays` MUST record plays for the personal token's own player alone, and a tool key MUST be
refused (see APIAUTH-005). It MUST take the mixes that keep a Phoenix score, five judgments and an award - Phoenix,
Phoenix 2, Rise and Rise Arcade - and refuse every other with the problem below. The body MUST be read as the table
says.

| Body field | Read as |
|---|---|
| `mix` | required: a mix's name as APICONV-003 reads it; a legacy mix (XX and older) is refused `legacy-mix` |
| `source` | required: the name of the tool that saw the plays, 1 to 28 characters, each an ASCII letter or digit, `.`, `_` or `-`; kept in the letter case sent |
| `plays` | required: 1 to 100 plays, each read as PLAYAPI-002 says |
| `recordBrokenAsBest` | optional: whether a broken play may become the record (see BEST-008); left out, the mix's default |
| any other field | ignored |

| Refusal | Status | `title` | `detail` |
|---|---|---|---|
| `body-required` | 400 | "A request body is required." - the body is missing, or is not JSON the endpoint can read as its fields | none |
| `legacy-mix` | 400 | "This mix is not Phoenix-scored." | the mix's name, then "keeps a letter grade, not five judgments and a 1,000,000-point score." |
| `source-required` | 400 | "The source names the tool that observed the plays." | "One to 28 letters, digits, '.', '_' or '-'." |
| `plays-required` | 400 | "Between one and 100 plays per request." | none |

#### Scenario: a Rise post from a capture tool
- **GIVEN** PlayerOne's personal token
- **WHEN** a tool posts one valid play with `mix` `Rise` and `source` `watcher-1.2`
- **THEN** the play is recorded for PlayerOne on Rise

#### Scenario: a source with a space in it
- **GIVEN** PlayerOne's personal token
- **WHEN** a tool posts a valid play with `source` `screen grab`
- **THEN** the answer is 400 with the problem type `source-required`
- **AND** nothing is recorded

### Requirement: PLAYAPI-002 What each play carries
Each play in `plays` MUST be read as the table says. A field left out MUST read as the table's default, and a play's
`perfects`, `greats`, `goods`, `bads`, `misses` and `maxCombo` MUST be read together (see PLAYAPI-005).

| Play field | Read as | Left out |
|---|---|---|
| `chartId` | the chart, by its id (see PLAYAPI-004) | the chart is named by `songName`, `chartType` and `level` |
| `songName`, `chartType`, `level` | the chart, by its song, type and level on the request's mix (see PLAYAPI-004) | used only without `chartId` |
| `perfects`, `greats`, `goods`, `bads`, `misses`, `maxCombo` | the judgments the play's result screen showed | none of the six: a play without judgments |
| `score` | the play's score, 0 to 1,000,000 | 0 |
| `isBroken` | whether the play broke | a pass |
| `award` | the award claimed, in the mix's shorthand in any letter case (see PLAYAPI-008, PLAYAPI-009) | no award claimed |
| `playedAt` | when the play happened, an instant with its offset (see PLAYAPI-011) | refused |

#### Scenario: a play read off a song list
- **GIVEN** PlayerTwo's personal token, and a tool that read only a chart's best score
- **WHEN** the tool posts that play with `chartId`, `score` 990000, `isBroken` false and `playedAt`, and no other field
- **THEN** the play is recorded as a pass of 990,000 with no judgments and no award

### Requirement: PLAYAPI-003 The checks run in a fixed order, and one refusal records nothing
A request MUST be checked in the order below, and the first check that fails MUST answer alone. A refusal MUST record
nothing from the request: no play, no record, no sitting and no note count, the plays that passed their own checks
included. The plays MUST be checked in the order sent, and a refusal that names a play MUST name it by its place in
`plays`, counting from 0, as "Play 0:", "Play 1:" and so on.

| Order | Check | Refusal |
|---|---|---|
| 1 | the credential is a tool key | `tool-has-no-self` (see APIAUTH-005) |
| 2 | the body is missing or cannot be read | `body-required` |
| 3 | `mix` is missing or names no mix | `mix-required` (see APICONV-003) |
| 4 | the mix is a legacy mix | `legacy-mix` |
| 5 | `source` | `source-required` |
| 6 | `plays` is missing, empty or longer than 100 | `plays-required` |
| 7 | each play in turn: its chart, its judgments, its score, its `playedAt`, its score against its judgments, its award | PLAYAPI-004 to PLAYAPI-011 |
| 8 | the player's official import is running on the mix | `import-running` (see PLAYAPI-012) |

#### Scenario: the second play is misread
- **GIVEN** PlayerThree's personal token
- **WHEN** a tool posts two plays, the first valid and the second with judgments that do not produce its score
- **THEN** the answer is 400 with the problem type `judgments-do-not-reconcile`, its detail starting "Play 1:"
- **AND** neither play is recorded

### Requirement: PLAYAPI-004 How a play names its chart
A play MUST name its chart on the request's mix as the table says, and a play whose chart the mix does not hold MUST
be refused `404` `not-found`, with the detail "Play" and its place, then "no chart matches on" and the mix's name.

| The play sends | The chart |
|---|---|
| `chartId` | the mix's chart with that id; `songName`, `chartType` and `level` are not read, even when the id matches nothing |
| no `chartId`; `songName`, `chartType` and `level` | the mix's chart whose song is named `songName` - in any letter case, the spaces around it ignored - whose type is `chartType`, a type's name in any letter case (`Single`, `Double`, `CoOp`, `HalfDouble` and the rest), and whose level is `level`, which on a co-op chart is its player count |
| no `chartId`, and any of the other three missing or blank | no chart: `not-found` |

#### Scenario: a chart by song, type and level
- **GIVEN** Phoenix 2 holds Conflict S20
- **WHEN** a tool posts a play on Phoenix 2 with `songName` "conflict", `chartType` "single" and `level` 20
- **THEN** the play is recorded on Conflict S20

#### Scenario: a level the song does not have
- **GIVEN** Phoenix 2 holds no Conflict S99
- **WHEN** a tool posts a play on Phoenix 2 with `songName` "Conflict", `chartType` "Single" and `level` 99
- **THEN** the answer is 404 with the problem type `not-found`

### Requirement: PLAYAPI-005 The judgments come all six or none
A play's five judgment counts and its `maxCombo` MUST be sent all six or not at all, and a count of 0 MUST be a count,
never its absence. A play MUST be refused as the table says.

| The play's judgments | Refusal |
|---|---|
| any of the six below 0 | `judgments-invalid`, "Play" and its place, then "judgment counts cannot be negative." |
| some of the six sent and some left out | `judgments-incomplete`, "The judgments are all six numbers or none of them.", its detail naming the play and saying perfects, greats, goods, bads, misses and maxCombo are sent together or left out together |
| all six sent, or none | not refused here |

#### Scenario: the counts without the combo
- **GIVEN** PlayerFour's personal token
- **WHEN** a tool posts a play with `perfects` 1000, `greats`, `goods`, `bads` and `misses` 0, and no `maxCombo`
- **THEN** the answer is 400 with the problem type `judgments-incomplete`

### Requirement: PLAYAPI-006 A judged play must reproduce its score
A play sent with its judgments MUST have a `score` within one point of what the Phoenix score formula gives for those
judgments (see PSCALC-001), and MUST be refused `judgments-do-not-reconcile`, "The
judgments do not produce the score.", otherwise. Judgments the formula cannot score - counts totalling no note or
10,000 or more, or a `maxCombo` above their total - MUST be refused the same way, whatever the score. A `score` below 0 or above
1,000,000 MUST be refused `score-invalid`, "Play" and its place, then "the score is not a Phoenix score.", before the
judgments are compared.

| The play's detail when refused | |
|---|---|
| the judgments score something else | the play, its counts as perfects/greats/goods/bads/misses, its max combo, and the score they give "not" the score sent |
| the formula cannot score them | the play, its counts and max combo, and that the counts total 1 to 9,999 notes and the combo stays within them |

#### Scenario: one point off still records
- **GIVEN** 1,000 Perfects with a max combo of 1,000, which the formula scores 1,000,000
- **WHEN** a tool posts that play with `score` 999999
- **THEN** the play is recorded

#### Scenario: a misread score
- **GIVEN** 900 Perfects and 100 Misses with a max combo of 900, which the formula scores 900,000
- **WHEN** a tool posts that play with `score` 1000000
- **THEN** the answer is 400 with the problem type `judgments-do-not-reconcile`

### Requirement: PLAYAPI-007 A play without judgments is taken as read, but a pass scores above zero
A play sent without judgments MUST be recorded with the `score` sent and no judgments, unchecked against any formula;
a pass sent that way with a `score` of 0 MUST be refused `score-invalid`, "Play" and its place, then "a pass without
judgments scores above zero.", since a `score` left out reads as 0. A broken play without judgments MUST NOT be
refused for a 0: it MUST be accepted, and then stored nowhere (see BEST-006).

#### Scenario: a pass with no score
- **GIVEN** PlayerFive's personal token
- **WHEN** a tool posts a pass with no judgments and `score` 0
- **THEN** the answer is 400 with the problem type `score-invalid`

### Requirement: PLAYAPI-008 A judged pass earns its award from its judgments
A judged pass MUST carry the award its judgments earn on the mix, by the rules of PSCALC-004 and PSCALC-005: on
Phoenix, Phoenix 2 and Rise Arcade the highest plate they earn, at worst a Rough Game; on Rise the highest mark they
earn - Perfect Game, Full Combo or No Miss - or none. A claimed `award` MUST match the earned one,
and MUST be refused as the table says otherwise; left out, the earned award MUST be recorded.

| The play's `award` | Answer |
|---|---|
| left out or blank | the earned award is recorded |
| the mix's shorthand for the earned award, in any letter case | recorded |
| an award the mix hands out, but not the one earned | `award-does-not-reconcile`, "The judgments do not earn the award.", the detail naming what the judgments earn and the award sent |
| anything the mix does not hand out (`TG` on Rise) | `award-invalid`, "Play" and its place, then "not an award", the mix's name, "hands out.", the detail listing the mix's shorthands |

#### Scenario: a Full Combo claimed as a Perfect Game
- **GIVEN** a Rise play of 990 Perfects and 10 Greats with the combo unbroken, which earns a Full Combo
- **WHEN** a tool posts it with `award` `PG`
- **THEN** the answer is 400 with the problem type `award-does-not-reconcile`

#### Scenario: the award left to the judgments
- **GIVEN** the same Rise play
- **WHEN** a tool posts it with no `award`
- **THEN** the play is recorded with a Full Combo

### Requirement: PLAYAPI-009 A pass without judgments keeps the award sent, if its score agrees
A pass sent without judgments MUST carry the award sent, read as PLAYAPI-008's table reads it, as long as its score
agrees with it: a `score` of 1,000,000 MUST be a Perfect Game, and no lower score MUST be one. A pass at 1,000,000 sent with
no award MUST be recorded as a Perfect Game; any other pass sent with no award MUST be recorded with none. A
disagreement MUST be refused `award-does-not-reconcile`, "The score does not earn the award.".

| Score | `award` | Answer |
|---|---|---|
| 1,000,000 | left out, or `PG` | a Perfect Game |
| 1,000,000 | any other award | refused, "1,000,000 is a Perfect Game, not" the award sent |
| below 1,000,000 | `PG` | refused, the score "is not a Perfect Game; only 1,000,000 is." |
| below 1,000,000 | any other award the mix hands out | that award |
| below 1,000,000 | left out | no award |

#### Scenario: a Full Combo nothing can check
- **GIVEN** PlayerSix's personal token
- **WHEN** a tool posts a Rise pass with no judgments, `score` 996020 and `award` `FC`
- **THEN** the play is recorded as a 996,020 Full Combo

### Requirement: PLAYAPI-010 A broken play carries no award
A play with `isBroken` true MUST be recorded with no award, and its `award` MUST NOT be read: whatever it says, it
MUST NOT refuse the play.

#### Scenario: a break sent with a plate
- **GIVEN** PlayerSix's personal token
- **WHEN** a tool posts a broken Phoenix 2 play with `award` `PG`
- **THEN** the play is recorded as broken, with no award

### Requirement: PLAYAPI-011 A play is dated when it happened, never ahead of now
Every play MUST carry `playedAt`, the time it was played, and it MUST be refused `played-at-invalid`, "Play" and its
place, then "playedAt must be when the play happened.", with the detail "An omitted or future play time cannot be
journaled.", when it is left out or is more than five minutes past the server's clock. Any earlier time MUST be
accepted, however long ago.

#### Scenario: a play from tomorrow
- **GIVEN** the server's clock reads 12:00 UTC on 2026-11-24
- **WHEN** a tool posts a play with `playedAt` 12:00 UTC on 2026-11-25
- **THEN** the answer is 400 with the problem type `played-at-invalid`

#### Scenario: a minute ahead
- **GIVEN** the server's clock reads 12:00 UTC on 2026-11-24
- **WHEN** a tool posts a play with `playedAt` 12:01 UTC on 2026-11-24
- **THEN** the play is recorded

### Requirement: PLAYAPI-012 No plays while an official import runs on the mix
A request that passes every other check MUST be refused `409` `import-running`, "An import is running for this mix.",
with the detail "The player's official import is saving scores on this mix. Nothing was recorded; send the plays again
once it finishes.", while the player's official import is running on the request's mix (see IMPORT-013), and MUST
record nothing. An import on another mix MUST NOT refuse it.

#### Scenario: an import on the other mix
- **GIVEN** PlayerSeven's official import is running on Phoenix 2
- **WHEN** a tool posts a valid Rise play for PlayerSeven
- **THEN** the play is recorded

#### Scenario: an import on the same mix
- **GIVEN** PlayerSeven's official import is running on Phoenix 2
- **WHEN** a tool posts a valid Phoenix 2 play for PlayerSeven
- **THEN** the answer is 409 with the problem type `import-running`
- **AND** nothing is recorded

### Requirement: PLAYAPI-013 An accepted request answers how many plays it took
An accepted request MUST answer `200` with a JSON body holding `recorded`, the number of plays in the request;
`mix`, the mix's name as `GET api/v2/mixes` lists it; and `scoringModel`, `phoenix`.

#### Scenario: two plays accepted
- **GIVEN** PlayerOne's personal token
- **WHEN** a tool posts two valid plays on Rise Arcade
- **THEN** the answer is 200 with `recorded` 2, `mix` `RiseArcade` and `scoringModel` `phoenix`

### Requirement: PLAYAPI-014 What an accepted play leaves behind
Every play of an accepted request MUST be handled as the table says, by the rules every way in follows (see BEST-002,
BEST-003). Each play MUST keep its request's `source` as `api:` followed by the name sent, and the same play sent
again - the same chart, mix and `playedAt` - MUST NOT add a second play to the player's play history (see
HISTORY-001).

| The play | What it does |
|---|---|
| a pass | keeps the best (see BEST-003): it becomes the record only where it beats it, dated by its `playedAt` (see BEST-011) |
| a broken play, with `recordBrokenAsBest` true, or left out on Phoenix 2 | keeps the best, as a pass does, and is never above a pass (see BEST-008) |
| a broken play, with `recordBrokenAsBest` false, or left out on Phoenix, Rise or Rise Arcade | changes no record |
| any play but a walk-off | kept in the player's play history under its sitting, with its judgments when it carried them |
| a walk-off | kept nowhere (see BEST-006) |

#### Scenario: a lower run is history, not a record
- **GIVEN** PlayerEight's Rise record on 4NT S22 is a passing 950,000
- **WHEN** a tool posts a passing 930,000 on that chart
- **THEN** the record stays 950,000
- **AND** the 930,000 is in PlayerEight's play history for that chart

#### Scenario: a retried request
- **GIVEN** a tool's request with three plays was answered 200, and the tool did not see the answer
- **WHEN** the tool sends the same request again
- **THEN** PlayerEight's play history still holds each of the three plays once

### Requirement: PLAYAPI-015 A judged pass fills in a chart's missing note count
Before any play of an accepted request is written, each chart on the request's mix with no note count MUST take the
total of the five counts of the first play in the request on that chart that is a judged pass with at least one
judgment that is not a Perfect, and that count MUST show from the next time the chart is read. A play without
judgments, a broken play and a Perfect Game MUST teach nothing, and a chart that already has a note count on the mix
MUST keep it (see CATALOG-010).

#### Scenario: the first judged pass on a new Rise chart
- **GIVEN** 4NT S22 has no note count on Rise
- **WHEN** a tool posts a Rise pass on it of 1,028 Perfects, 30 Greats, 12 Goods, 6 Bads and 2 Misses
- **THEN** 4NT S22's note count on Rise is 1,078

#### Scenario: a Perfect Game teaches nothing
- **GIVEN** Aragami S22 has no note count on Rise
- **WHEN** a tool posts a Rise Perfect Game on it of 1,356 Perfects
- **THEN** Aragami S22 still has no note count on Rise

### Requirement: PLAYAPI-016 Plays gather into sittings by when they were played
Each accepted play MUST join one sitting of the player's on the mix, chosen by its `playedAt` and the mix's window
below: a play within the window of an open sitting's plays, before them or after, MUST join it; a play within the
window of two open sittings MUST join the one whose plays are nearer; and a play within the window of none MUST start
a new sitting. The request's own plays MUST chain together the same way, and two open sittings MUST NOT be merged. An
open sitting is one not yet closed whose last arrival - the last time a request added plays to it, by the server's
clock - is within the mix's window of now. Requests for one player and mix MUST be taken one at a time, so two arriving
together share a sitting. A sitting MUST be one stored session of the player's (see UNDO-001), kept with the `source`
of the request that opened it, and plays from any tool MUST join it.

| Mix | Window |
|---|---|
| Phoenix, Phoenix 2 | 15 minutes |
| Rise, Rise Arcade | 4 hours |

#### Scenario: a Rise play two hours after the last
- **GIVEN** PlayerNine's open Rise sitting holds plays up to 18:00 UTC
- **WHEN** a tool posts a Rise play with `playedAt` 20:00 UTC that same day
- **THEN** the play joins that sitting

#### Scenario: a Phoenix 2 play twenty minutes after the last
- **GIVEN** PlayerNine's open Phoenix 2 sitting holds plays up to 18:00 UTC
- **WHEN** a tool posts a Phoenix 2 play with `playedAt` 18:20 UTC that same day
- **THEN** the play starts a new sitting

#### Scenario: a backlog sent late
- **GIVEN** PlayerNine has no open Rise sitting
- **WHEN** a tool posts Rise plays from 09:00 to 10:00 UTC and from 19:00 to 20:00 UTC in one request
- **THEN** the plays start two sittings, one for each stretch

### Requirement: PLAYAPI-017 A sitting closes once its window passes with nothing arriving
A sitting MUST close on its own once the mix's window (see PLAYAPI-016) has passed since its last arrival, by the
server's clock, and a request that adds plays to it MUST start that wait again. Once a sitting is closed, the next play
on the mix MUST start a new sitting however soon it arrives.

#### Scenario: a Rise sitting quiet for an hour
- **GIVEN** PlayerTen's Rise sitting last took plays an hour ago
- **WHEN** an hour passes with no play arriving
- **THEN** the sitting is still open

#### Scenario: a Phoenix 2 sitting quiet for fifteen minutes
- **GIVEN** PlayerTen's Phoenix 2 sitting, which raised a record, last took plays at 21:00 UTC
- **WHEN** 21:15 UTC passes with no play arriving
- **THEN** the sitting closes and is announced (see PLAYAPI-019)

### Requirement: PLAYAPI-018 `POST api/v2/players/me/sittings/close` closes every open sitting now
`POST api/v2/players/me/sittings/close`, with a body of `mix` alone, MUST close at once every sitting of the personal
token's player on that mix that is not yet closed, whenever its last arrival was, and MUST answer `204` with no body,
whether or not one was open. It MUST be checked in the order below, the first failure answering alone and closing
nothing; it MUST NOT be refused while an official import runs. It closes what is open when it arrives, so a tool that
sends it after the next session's first play closes that session too.

| Order | Check | Refusal |
|---|---|---|
| 1 | the credential is a tool key | `tool-has-no-self` (see APIAUTH-005) |
| 2 | the body is missing | `body-required` |
| 3 | `mix` is missing or names no mix | `mix-required` (see APICONV-003) |
| 4 | the mix is a legacy mix | `legacy-mix` (see PLAYAPI-001) |

#### Scenario: the tool ends a Rise session
- **GIVEN** PlayerEleven has an open Rise sitting, which raised a record, that last took plays ten minutes ago
- **WHEN** the tool sends `POST api/v2/players/me/sittings/close` with `mix` `Rise`
- **THEN** the answer is 204
- **AND** the sitting closes and is announced without waiting out its 4 hours

#### Scenario: nothing open
- **GIVEN** PlayerEleven has no open Rise sitting
- **WHEN** the tool sends `POST api/v2/players/me/sittings/close` with `mix` `Rise`
- **THEN** the answer is 204 and nothing is announced

### Requirement: PLAYAPI-019 A sitting is announced once, and a late one posts no card
A closing sitting MUST be announced once, from its plays in the player's play history: its New Passes and Upscores go
out as a replayed session's do (see BATCH-002, BATCH-011), and a sitting that changed no record MUST announce nothing.
A sitting already announced MUST NOT be announced again, by any later close. When a sitting's last play was more than
a day before it closes, by the server's clock, its announcement MUST carry everything but the Discord session card.
Plays through this endpoint MUST NOT wait in the two-minute batch typed scores wait in.

#### Scenario: a week-old backlog
- **GIVEN** a tool posts PlayerTwelve's Rise plays from a week ago, two of them new passes
- **WHEN** their sitting closes
- **THEN** the two new passes are announced
- **AND** no Discord session card is posted for it

#### Scenario: a second close
- **GIVEN** PlayerTwelve's Rise sitting closed and was announced a minute ago
- **WHEN** the tool sends `POST api/v2/players/me/sittings/close` with `mix` `Rise` again
- **THEN** nothing is announced

### Requirement: PLAYAPI-020 A close a restart lost is made by the five-minute run
Each run of the sweep that `flush-overdue-score-batches` starts, on its schedule or by hand (see BATCH-012,
BATCH-013), MUST close the sittings not yet closed whose last arrival was the mix's window and five minutes or more
before it - the ones whose own close a restart lost - oldest arrival first, up to 25 for the 15-minute mixes and 25 for
the 4-hour mixes in one run, leaving the rest for the next. Until such a run or the tool's close (see PLAYAPI-018)
reaches it, such a sitting MUST stay unannounced, and as its window has passed, a new play MUST start a sitting of its
own (see PLAYAPI-016).

#### Scenario: a deploy in the middle of a sitting
- **GIVEN** PlayerThirteen's Phoenix 2 sitting, which raised a record, last took plays at 21:00 UTC, and the site restarted at 21:05 UTC
- **WHEN** `flush-overdue-score-batches` runs at 21:25 UTC
- **THEN** the sitting closes and is announced once
