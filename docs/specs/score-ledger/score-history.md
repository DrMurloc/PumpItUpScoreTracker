---
prefix: HISTORY
---
# Score history - every play recorded on a player's charts

## Purpose

A player's play history keeps every play PIU Scores sees on their charts, whether or not it became their record: the
plays an official import reads from the official PIU site, plays a tool posts, the stage breaks, and the scores a
player types or uploads. Each play keeps its score, plate and judgments where its source carried them, a max combo
solved from them, and, for a stage break, what ended it. Judgments are kept from 2026-07-17 on, and every play from
2026-07-30 on: before that day only the plays that became a record were kept, so a count of plays over older dates
comes out too low. A signed-in player reads their own as the Score History on a
chart; the Sessions page (see SESSION-017, VISIBLE-003), the API's journal read (see SCOREAPI-006), the step chart's
markers (see STEPS-015) and a chart's Lowest Passing board (see CHARTLB-017) read the same plays under their own
specs. This spec states which plays are kept and how, how a play is classified and numbered, what ended a stage break,
the Score History list, and the maintainer's two backfills. What becomes a record (see BEST-002), a score's date (see
BEST-011), stored sessions (see UNDO-001) and deleting a player's history (see BEST-013) have their own specs; the
official PIU site's behavior is not described here.

## Requirements

### Requirement: HISTORY-001 Every play is kept once, by player, mix, chart and play time
A player's play history MUST hold one play for each player, mix, chart and play time, and each way in MUST add plays
as the table says. A play that arrives again with the same player, mix, chart and time MUST NOT be kept twice (see
HISTORY-002 and HISTORY-003). A walk-off MUST NOT be kept (see BEST-006).

| Way in | The plays it keeps | A play's time |
|---|---|---|
| An official import, from the official site's recent plays | every play read there that carries a time, whether or not it became the record, stage breaks included; a play with no time is not kept | the play's time on the official site |
| An official import, from the best list | each record the import raises; each stage break the best list shows with a date, with no score and no judgments | the record's date (see BEST-011); a stage break's date on the list |
| `POST api/v2/players/me/plays` | every play posted, and each one that becomes the record | the play's `playedAt` |
| The Record Score form, `POST api/phoenixScores` and the spreadsheet upload | each save that changes the record, one that lowers it included; a save that changes nothing keeps nothing | the time of the save |
| The Record Score form on a mix scored by letter grade | every save that gives a letter grade, changed or not | the time of the save |
| Upload XX Scores | each row that changes the record; with "Let this file replace my records" on, every row with a letter grade (see XXUP-011) | the time of the save |

#### Scenario: a losing play from the recent plays
- **GIVEN** PlayerOne's Phoenix 2 record on a D22 is a passing 931,000
- **WHEN** an official import reads a passing 905,000 on that chart from their recent plays, played at 20:14 UTC
- **THEN** their record stays 931,000
- **AND** their play history holds the 905,000 at 20:14 UTC, not as a record

#### Scenario: the same window imported twice
- **GIVEN** PlayerOne's official import kept twelve plays from their recent plays
- **WHEN** they import again before playing anything new
- **THEN** their play history still holds those twelve plays once each

### Requirement: HISTORY-002 A record lands on its own play, never on another
A record whose time matches a kept play with the same result - the same score, broken or not, stage break or not -
MUST mark that play as the record, and give it the record's stored session when it had none, rather than keep a
second play. When a different play already holds that time, that play MUST stay exactly as it was, and the record
MUST be kept as a play at the time of the save instead. A play marked as a record MUST stay marked whatever arrives
for it later.

#### Scenario: a best card still dated by the first attempt
- **GIVEN** PlayerTwo's play history holds a broken 812,000 that never became their record, on a Phoenix 2 D21 at 20:15 UTC on 2026-11-02, and the best list now shows a passing 905,000 on that chart still dated 20:15 UTC on 2026-11-02, and their recent plays no longer hold that pass
- **WHEN** an official import at 18:00 UTC on 2026-11-23 saves the 905,000 as their record
- **THEN** the broken 812,000 is unchanged and not a record
- **AND** their play history holds the passing 905,000 at 18:00 UTC on 2026-11-23, as the record

#### Scenario: the play behind a new record
- **GIVEN** an official import reads a passing 948,000 on an S20 from PlayerTwo's recent plays at 21:02 UTC
- **WHEN** the same import saves 948,000 dated 21:02 UTC as their record on it
- **THEN** their play history holds one play on that chart at 21:02 UTC, marked as the record

### Requirement: HISTORY-003 The judged copy of a play fills in the one without
When a play already kept arrives again with judgments it lacks, the judgments, their max combo and, for a stage
break, what ended it MUST be added to the kept play, but only when both are stage breaks or neither is; otherwise
the kept play MUST stay as it was. Of two copies of one play arriving together, the one with judgments MUST be the
one kept.

#### Scenario: a stage break from both lists
- **GIVEN** PlayerThree's play history holds a stage break on a Phoenix 2 S23 from the best list, with no judgments
- **WHEN** an official import reads the same stage break, at the same time, from their recent plays judged 610 Perfect, 40 Great, 8 Good, 3 Bad and 30 Miss
- **THEN** the kept stage break carries those judgments
- **AND** what ended it is worked out from them

#### Scenario: a stage break never fills a pass
- **GIVEN** PlayerThree's play history holds a passing record on a Phoenix 2 D20 with no judgments, at the time the best list dates it
- **WHEN** an official import reads a judged stage break on that chart at the same time
- **THEN** the passing record keeps no judgments and no stage break ending

### Requirement: HISTORY-004 What a kept play holds
Every kept play MUST hold its way in and its stored session (see UNDO-001 and UNDO-003), and MUST hold the rest as the
table says for its kind.

| Kept | A pass | A broken run that finished | A stage break | A play on a mix scored by letter grade |
|---|---|---|---|---|
| Score | its score | its score | none | the mix's own score, when one was given |
| Plate or grade | its plate | no plate | no plate | its letter grade, broken or not |
| Broken | no | yes | yes | as saved |
| Judgments | as HISTORY-005 says | as HISTORY-005 says | as HISTORY-005 says | none |
| Max combo | as HISTORY-006 says | as HISTORY-006 says | none | none |
| What ended it | nothing | nothing | as HISTORY-007 says | nothing |
| A record | when it was kept as the record or became one (see HISTORY-002) | the same | never (see BEST-007) | always |

#### Scenario: a stage break is kept without a score
- **GIVEN** the official site shows PlayerFour's stage break on a Phoenix 2 D24 with a running score of 655,723
- **WHEN** an official import keeps it
- **THEN** the kept play is broken, a stage break, with no score and no plate
- **AND** it is not a record

### Requirement: HISTORY-005 Judgments are kept as the source carried them
A kept play's judgments - its Perfect, Great, Good, Bad and Miss counts - and a record's MUST be the ones its source
carried for that one play, and none when its source carried none; a record that changes MUST NOT keep the judgments
of the play it replaced. A judged play whose counts do not add up to the chart's note count on its mix (see
CATALOG-010) MUST be kept exactly as it arrived.

#### Scenario: a new record without judgments
- **GIVEN** PlayerFive's record on an S21 is a 951,000 imported with its judgments
- **WHEN** they type 962,000 on it in the Record Score form
- **THEN** the record is 962,000 with no judgments
- **AND** the kept 962,000 has no judgments

#### Scenario: counts the catalog disagrees with
- **GIVEN** Phoenix 2 holds 1,000 notes for a D23
- **WHEN** an official import brings a pass on it whose judgments add up to 998
- **THEN** the pass is kept and saved with those judgments as they arrived

### Requirement: HISTORY-006 Max combo is solved from the score
A play's max combo MUST be the combo that, in the Phoenix score formula (see PSCALC-001), turns its judgments into its score, rounded
to the nearest whole combo, half away from zero; it MUST be stored with the judgments, on the kept play and on the
record alike, and a combo a source sent MUST be replaced by the solved one. The note count it is solved against, and
when there is none, MUST be as the table says.

| The play | Max combo |
|---|---|
| no judgments, or no score - a stage break | none |
| its counts add up to the chart's note count on its mix | the solved combo |
| the chart has no note count on its mix, and the play is a pass | the combo solved against the play's own count total |
| the chart has no note count on its mix, and the play is broken | none |
| its counts do not add up to the chart's note count | none |
| the solved combo comes out below 0 or above the note count | none |

#### Scenario: a combo solved on import
- **GIVEN** Phoenix 2 holds 1,000 notes for a D22
- **WHEN** an official import brings PlayerSix's pass on it scoring 967,647, judged 950 Perfect, 30 Great, 10 Good, 5 Bad and 5 Miss
- **THEN** the kept pass carries a max combo of 400

#### Scenario: a broken run on a chart with no note count
- **GIVEN** Phoenix 2 holds no note count for a D25
- **WHEN** an official import brings PlayerSix's broken run on it that finished the chart, with its judgments
- **THEN** the kept run carries its judgments and no max combo

### Requirement: HISTORY-007 What ended a stage break
A stage break MUST carry one ending, worked out from its judgments, its chart's level and note count on its mix, the
lifebar model (see LIFECALC-001 and LIFECALC-002), the plates' allowances (see PSCALC-004) and the mix's grade floors
(see PSCALC-002), taking the first row of the first table
that fits. A Stage Pass MUST then name the targets the second table gives, a plate, a grade, both or neither. The
ending is worked out when the stage break is kept and again whenever HISTORY-008 or HISTORY-014 re-solves it.

| The stage break | What ended it |
|---|---|
| on a co-op chart, or with no judgments | nothing is claimed |
| 51 Misses or more | a walk-off |
| its chart's level is not known | nothing is claimed |
| its judgments, in the order worst for life and counting every Perfect as a Great, could have emptied the lifebar | the lifebar: nothing more is claimed |
| no order of its judgments could have emptied the lifebar | a Stage Pass command |

| Stage Pass target | Named when |
|---|---|
| a plate | the run broke it by exactly one judgment - one past the plate's allowance - and the highest such plate is the one named |
| a grade | from A up, a grade whose floor the run's best reachable score - every note left Perfect, with the longest combo still possible - could have fallen under on its last judgment; where several could, the nearest above the run's best reachable score with its Bads and Misses spread evenly through it, or the highest when that score clears them all; never without a note count, nor when the run judged more notes than the count |

#### Scenario: a run ended on its first Great
- **GIVEN** Phoenix 2 holds 1,119 notes for an S20
- **WHEN** PlayerSeven's stage break on it judged 859 Perfect and 1 Great is kept
- **THEN** it was ended by a Stage Pass naming Perfect Game and no grade

#### Scenario: a walk-off
- **GIVEN** PlayerSeven's stage break on a D21 judged 120 Perfect, 10 Great, 2 Good, 1 Bad and 51 Miss
- **WHEN** it is kept
- **THEN** it was ended by a walk-off

#### Scenario: a co-op stage break
- **GIVEN** a stage break on a 2-player co-op chart judged 7 Perfect and nothing else
- **WHEN** it is kept
- **THEN** nothing is claimed about what ended it

### Requirement: HISTORY-008 A session's replays of a chart share one command
A player's judged stage breaks on one chart in one stored session MUST be solved together, oldest first. When two or
more of them were ended by a Stage Pass that names a target, the targets every such run fits MUST name all of them:
the highest plate every one broke by exactly one judgment, and the grade every one could have fallen under - where
several fit, the one most of the runs' even-spread estimates pick, the higher on a tie. When no target fits them all,
each MUST keep its own answer; a Stage Pass run that names nothing on its own MUST keep its answer and MUST NOT count
against the others. Each judged stage break kept into a stored session MUST re-solve that chart's stage breaks in
the session, changing only the ones whose ending moves. A stage break with no stored session MUST be solved alone
when it is kept.

#### Scenario: a replay settles the first run
- **GIVEN** PlayerEight's first Phoenix 2 stage break on a D23 tonight fits both SSS+ and SSS as its grade
- **WHEN** their second stage break on that chart in the same stored session fits only SSS+
- **THEN** both stage breaks name SSS+

### Requirement: HISTORY-009 How a stage break reads on a play
On a play the Sessions page lists (see SESSION-017), a stage break MUST show no score, grade or plate, and MUST read
as the table says for what ended it. {N} MUST be the notes the run judged over the chart's note count on its mix, as a
whole percent rounded half away from zero and never above 100, and unknown when the stage break has no judgments or
the chart has no note count; a walk-off's {N} MUST count its judged notes less 51, never fewer than 1.

| What ended it | The play reads |
|---|---|
| a Stage Pass naming a plate, a grade or both | the game's command art for each target named, explained as "Pass {target} ended this stage", then "{N}% in" when {N} is known |
| a walk-off | "Walk off · {N}% in", or "Walk off" when {N} is unknown |
| a Stage Pass naming nothing, on a Single or Single Performance chart | "Stage break · likely a Pass command on the other pad" |
| a Stage Pass naming nothing, on any other chart | "Stage break · couldn't determine what caused stage break" |
| the lifebar, or nothing claimed | "Stage break · {N}% in", or "Stage break" when {N} is unknown |

#### Scenario: a Stage Pass with nothing to name
- **GIVEN** PlayerNine's stage break on a Phoenix 2 S17 judged 7 Perfect and was ended by a Stage Pass naming nothing
- **WHEN** PlayerNine opens the session it belongs to
- **THEN** the play reads "Stage break · likely a Pass command on the other pad"

#### Scenario: a lifebar break halfway in
- **GIVEN** PlayerNine's stage break on a 1,100-note D21 judged 520 notes and was ended by the lifebar
- **WHEN** PlayerNine opens the session it belongs to
- **THEN** the play reads "Stage break · 47% in"

### Requirement: HISTORY-010 The Score History on a chart
A signed-in player MUST see their own Score History on a chart on the chart page under their record (see RECORD-009),
and in the chart details dialog as HISTORY-016 says; a visitor who is not signed in MUST NOT see one, and it MUST show
only the signed-in player's own plays. It MUST list every play in the player's history on that chart in every mix that
shares its id (see CATALOG-005), oldest first, each as the table says, and MUST NOT show plates. With no plays the
chart page MUST show nothing there. A play kept by a save from the form beside it MUST appear in the list as soon as
it is saved.

| The play | It shows |
|---|---|
| every play | its date as yyyy-MM-dd and its mix's name |
| a play on a Phoenix-scored mix, with a score | the score with thousands separators, and the letter grade it earns on the play's own mix, marked broken when broken |
| a play on a Phoenix-scored mix with no score that is not a stage break | "—" |
| a stage break | "Stage break · {N}% in" when the play's mix is the mix the page shows and {N} is known - the notes it judged over the chart's note count there, rounded as HISTORY-009 says, a walk-off's not reduced - else "Stage break"; no grade |
| a play on a mix scored by letter grade | the mix's own score with thousands separators, or "—", and its letter grade, marked broken when broken; no grade when none was kept |

#### Scenario: a chart played on two mixes
- **GIVEN** PlayerTen passed a returning song's D20 on Phoenix with 912,000 in 2026-03, then stage broke it once and passed it with 935,000 on Phoenix 2
- **WHEN** PlayerTen opens that chart's page on Phoenix 2
- **THEN** it lists the Phoenix 912,000, the Phoenix 2 stage break, then the Phoenix 2 935,000
- **AND** each shows its date and its mix's name

#### Scenario: nothing played yet
- **GIVEN** PlayerTen has no plays on an S18
- **WHEN** they open its page
- **THEN** no Score History shows under their record

### Requirement: HISTORY-011 How a play is classified
A play MUST be classified against the plays on the same chart in the same mix that were records and came before it,
plays on other mixes never counting, as the first fitting row of the table says. Every play MUST also carry its
previous best: the best passing score among those earlier records, or none. A New Pass on a chart that has a passing
record on another mix in the play history, or a passing XX record, MUST be marked "Passed in other mixes".

| The play | Classified |
|---|---|
| not a record | Played |
| a broken record | Break |
| a record with no passing record before it | New Pass |
| a record with no score | Played |
| a record above the previous best, or equal to it with a better plate than any earlier passing record's, or one whose earlier passing records have no score | Upscore |
| any other record | Played |

#### Scenario: a first pass on Phoenix 2 after Phoenix
- **GIVEN** PlayerEleven's Phoenix record on a returning D21 is a passing 960,000, and they have no Phoenix 2 plays on it
- **WHEN** their first Phoenix 2 pass on it, 930,000, becomes the record
- **THEN** that play is a New Pass marked "Passed in other mixes"

#### Scenario: a higher fail is not the bar
- **GIVEN** PlayerEleven's Phoenix 2 records on an S22 are a broken 960,000 and then a passing 900,000
- **WHEN** a passing 930,000 becomes their record on it
- **THEN** that play is an Upscore with a previous best of 900,000

### Requirement: HISTORY-012 A play's number and the attempts before a clear
A play's number MUST be how many plays on its chart in its mix the history holds up to and including its time -
records, plays that never became one, and stage breaks alike - and a play the Sessions page lists (see SESSION-017)
MUST say that number from its fifth play on, as the try it was or as "Attempt {N}". For a New Pass in a stored
session, the attempts before the clear (see HILITE-011) MUST be the plays on that chart in that session before its
first pass with a score, and there MUST be none when that pass was the session's first play of the chart.

#### Scenario: the fifth attempt
- **GIVEN** PlayerTwelve's history holds four Phoenix 2 plays on a D24, one of them a stage break
- **WHEN** their next play on it is kept
- **THEN** that play's number is 5
- **AND** the Sessions page says that it was the 5th

#### Scenario: a clear after three tries
- **GIVEN** in one stored session PlayerTwelve stage broke an S23 twice and finished it broken once
- **WHEN** their next play on it in that session is their first pass
- **THEN** the pass counts three attempts before the clear

### Requirement: HISTORY-014 Backfill stage break causes re-solves every judged stage break
Backfill stage break causes on the admin home (see ADMIN-013) MUST work out again what ended every stage break that
carries judgments on Phoenix and Phoenix 2, one player at a time, as HISTORY-007 says, those already solved
included: a stored session's stage breaks on one chart MUST be solved together as HISTORY-008 says, and stage breaks
with no stored session MUST be solved together by chart and calendar day. It MUST change nothing but what ended them.

#### Scenario: a day's breaks from before stored sessions
- **GIVEN** PlayerTwo has two judged Phoenix stage breaks on one S20 on the same day, with no stored session
- **WHEN** the maintainer chooses Backfill stage break causes
- **THEN** the two are solved together, as replays of one command

### Requirement: HISTORY-015 Backfill max combos fills in the ones that are missing
Backfill max combos on the admin home (see ADMIN-013) MUST solve the max combo, as HISTORY-006 says, of every all-time
record and every kept play on every Phoenix-scored mix that carries judgments and has none, and MUST change nothing
else: a max combo that is there stays as it is, and so does a seasonal personal best. It MUST read the records and plays
a small stretch at a time and save each max combo on its own, and MUST rest after each stretch as long as the stretch
took, so that other work gets through. One that a restart or an error cuts off MUST keep what it saved, and choosing it
again MUST fill in what is still missing.

#### Scenario: a corrected note count
- **GIVEN** PlayerOne's kept D22 pass scoring 967,647 was judged 950 Perfect, 30 Great, 10 Good, 5 Bad and 5 Miss and has no max combo, because Phoenix 2 then held 1,010 notes for the chart, and the count has since been corrected to 1,000
- **WHEN** the maintainer chooses Backfill max combos
- **THEN** the kept pass carries a max combo of 400

#### Scenario: cut off halfway
- **GIVEN** a restart cut Backfill max combos off when it had filled in 900 of 1,900 missing max combos
- **WHEN** the maintainer chooses it again
- **THEN** the other 1,000 are filled in
- **AND** the first 900 are as they were

### Requirement: HISTORY-016 The Score History in Chart Details
The chart details dialog's `History` tab (see DETAILS-007) MUST list the same plays HISTORY-010 lists, newest first,
each with how long ago it was, or its day once a week has passed, its mix, its score with the grade and the plate it
earned, and against the best the player had on that mix before it: how many points better or worse, "New pass" for the
first pass, and nothing for a broken run or a stage break. On a mix scored by letter grade the list MUST NOT hold the
plays against the best before them. Where there's more than one play, the one that is the player's best on the mix the
dialog shows MUST be tagged "Best". A stage break MUST read as HISTORY-010 says. A score saved in the dialog MUST be at
the top as soon as it's saved.

#### Scenario: a better score
- **GIVEN** PlayerTen passed a D20 on Phoenix 2 with 912,000 in March and with 935,000 in May
- **WHEN** they open its `History` tab
- **THEN** May's play is first, tagged "Best", with +23,000
- **AND** March's reads "New pass"

#### Scenario: nothing on this mix
- **GIVEN** PlayerTen played a returning song's S18 on Phoenix only
- **WHEN** they open its details on Phoenix 2
- **THEN** `History` is there and lists the Phoenix plays
