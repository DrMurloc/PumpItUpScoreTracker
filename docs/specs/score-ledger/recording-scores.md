---
prefix: RECORD
claims:
  api: [POST api/phoenixScores]
---
# Recording a score - the Record Score form and the v1 record API

## Purpose

A signed-in player types a score in one form, the Record Score form, wherever the site offers it: the chart page,
Record on a card of `/Charts`, and the Quick Record widget on the home page. In a chart's details they type it where
their score stands (see RECORD-014). A tool does the same for a player with `POST api/phoenixScores`, using that
player's personal token (see APIAUTH-001). A typed score is the player's own word: it replaces their record on the
chart, lower or not (see BEST-003), and it is announced the way every typed score is (see BATCH-003). Typing is one of
the ways scores reach PIU Scores (see IMPORT-002); importing from a PIUGAME account, uploading a spreadsheet,
uploading XX letter grades and the Plays API each have their own spec, as do what becomes a player's record on a
chart, a score's date, the grades and awards each mix hands out, saving while an official import runs (see
IMPORT-013), the Quick Record widget's own steps (see QUICKREC-004), Score History, and the API's credentials and
conventions. The tools that call the API are not described here.

## Requirements

### Requirement: RECORD-001 One form, wherever a player types a score
A player MUST type their record on a chart through the Record Score form, which MUST be offered where the table says
and nowhere else, only to a signed-in player, and MUST record to the mix that place shows. A chart's details dialog
has a form of its own, which sets the same record (see RECORD-014), and `/Charts` has that form as well, in a dialog
that names the mix, the song's jacket, the difficulty and the song, reached by Record on a chart's card in the
Comfortable look only, which records to the mix the chart is read on (see CHLIST-020). The Weekly Charts and Daily
Step record dialogs are not this form and do not set the player's record (see WEEKPAGE-022, DAILY-007).

| Where | How the form is reached | Records to |
|---|---|---|
| The chart page | the pencil beside "Your best" (see RECORD-009) | the chart page's mix |
| The home page | the Quick Record widget, after a chart is picked (see QUICKREC-004) | the widget's mix (see QUICKREC-002) |

#### Scenario: a visitor on the chart list
- **GIVEN** a visitor who is not signed in opens `/Charts` in the Comfortable density
- **WHEN** the chart cards render
- **THEN** no card has Record

#### Scenario: the Compact density
- **GIVEN** PlayerOne is signed in and has `/Charts` in the Compact density
- **WHEN** the charts render
- **THEN** no jacket has Record

### Requirement: RECORD-002 The form opens filled with the player's record
The form MUST open filled in with the player's current record on that chart and mix - its score, plate and whether it
is broken on a Phoenix-scored mix, its letter grade, whether it is broken and its score on an older mix - and empty
when they have no record there, so a save edits the record rather than starting from blank.

#### Scenario: an existing record
- **GIVEN** PlayerOne's Phoenix record on Kugutsu S25 is 981,200, Marvelous Game, passed
- **WHEN** they open the form on that chart
- **THEN** the score reads 981200 and the plate reads MG

### Requirement: RECORD-003 On a Phoenix-scored mix the form takes a score, a plate and broken
On Phoenix, Phoenix 2, Rise and Rise Arcade the form MUST take a score from 0 to 1,000,000, MUST show the letter grade
that score earns on the mix beside it once one is typed (see PSCALC-002), and MUST offer a Plate list of "Broken"
followed by the mix's awards by their shorthand (see PSCALC-003). Save MUST stay off until a score is given. What is
saved MUST follow the first table.

| The player | What the save sends |
|---|---|
| picks an award | a pass with that plate |
| leaves the plate empty or clears it | a pass with no plate |
| picks "Broken" | a broken run with no plate |
| clicks the letter grade beside the score | flips broken on or off and keeps the plate picked; a broken run keeps no plate once saved (see RECORD-005) |

| Mix | The Plate list after "Broken" |
|---|---|
| Phoenix, Phoenix 2, Rise Arcade | RG, FG, TG, MG, SG, EG, UG, PG |
| Rise | NM, FC, PG |

#### Scenario: picking Broken clears the plate
- **GIVEN** the form on a Phoenix chart reads 991,000 with the plate MG
- **WHEN** PlayerOne picks "Broken" in the Plate list and saves
- **THEN** a broken 991,000 with no plate is saved

#### Scenario: no score yet
- **GIVEN** PlayerOne has no record on a Phoenix 2 chart
- **WHEN** they open the form on it
- **THEN** Save is off until they type a score

### Requirement: RECORD-004 On an older mix the form takes a letter grade, and the score is optional
On every mix scored by letter grade (XX and the mixes before it) the form MUST lead with the grades SSS, SS, S and A as
pictures and a "…" menu holding B, C, D and F, and MUST take an optional score from 0 to 200,000,000 below them.
Tapping a grade MUST pick it as a pass, tapping the picked grade again MUST flip it between passed and broken, and
Save MUST stay off until a grade is picked. The form MUST offer no plate on these mixes.

#### Scenario: a broken SSS on XX
- **GIVEN** PlayerOne has no XX record on a chart
- **WHEN** they tap SSS, tap SSS again and save
- **THEN** a broken SSS with no score is saved as their XX record

### Requirement: RECORD-005 A typed score replaces the record, lower or not
A save from the form MUST make what was typed the player's record on that chart and mix, even when it is lower than the
record it replaces or is broken over a pass (see BEST-003), and MUST be dated the moment it is saved (see BEST-011).
The cases in the table MUST hold.

| Case | What is kept |
|---|---|
| a lower score, or a broken run over a pass | the typed result replaces the record |
| a broken run on a Phoenix-scored mix with a plate picked | the broken run, with no plate (see BEST-005) |
| a broken 0 on a Phoenix-scored mix | nothing: the record is unchanged, and the form still confirms the save (see BEST-006), or in Chart Details says that nothing changed (see RECORD-015) |
| exactly the record's score, plate and broken on a Phoenix-scored mix | nothing changes; the record keeps its date (see BEST-004) |
| exactly the record's grade, broken and score on an older mix | the record is written again, dated the moment of saving (see BEST-004) |
| an older mix's record saved with the score field empty | the record keeps no score |

#### Scenario: correcting a record downward
- **GIVEN** PlayerOne's Phoenix record on a chart is 950,000, Perfect Game
- **WHEN** they save 800,000 with the plate FG
- **THEN** their record on that chart is 800,000, Fair Game

### Requirement: RECORD-006 The form will not save on a mix that is importing
While an official import is running for the player on the form's mix, a save on a Phoenix-scored mix MUST save nothing
and MUST say "An import is running on this mix. Save again once it finishes."; an import on another mix MUST NOT stop
it. When a save may happen during an import is the official import's rule (see IMPORT-013); this is what the form
shows.

#### Scenario: an import on another mix
- **GIVEN** PlayerOne's Phoenix 2 import is running
- **WHEN** they save a Phoenix score from the form
- **THEN** the score is saved

### Requirement: RECORD-007 A failed save says so
When a save fails, the form MUST say "There was an error while recording the score", MUST keep what was typed, and
MUST let the player save again.

#### Scenario: the database stops answering
- **GIVEN** the database stops answering
- **WHEN** PlayerOne saves 912,345 from the form
- **THEN** the form says "There was an error while recording the score"
- **AND** the score field still reads 912345

### Requirement: RECORD-008 What each place shows after a save
After a save, each place MUST confirm it as the table says, whether or not the record changed.

| Where | After a save |
|---|---|
| The chart page | "Score recorded for {song}"; the panel goes back to "Your best", showing the saved record and the chart's Score History again |
| A chart's details dialog | what the save brought (see RECORD-015) |
| `/Charts` | the dialog closes, "Recorded {song} {difficulty}" shows, and the result shows the saved score, grade, plate and broken at once, as the form sent them, as the best on the mix it was saved to (see CHLIST-021) |
| The Quick Record widget | its own confirmation (see QUICKREC-005) |

#### Scenario: a quick record from the chart list
- **GIVEN** PlayerOne presses Record on the card of Kugutsu S25 on `/Charts`
- **WHEN** they save 987,654 with the plate SG
- **THEN** the dialog closes and "Recorded Kugutsu S25" shows
- **AND** Kugutsu's card shows 987,654 and SG

### Requirement: RECORD-009 The chart page's record panel
On the chart page a signed-in player MUST see a panel headed "Your best · {mix}" with a pencil that opens the form, the
heading reading "Record Score · {mix}" while it is open and the pencil becoming a close button; a visitor who is not
signed in MUST NOT see the panel. While the form is closed the panel MUST show what the table says, above the
player's Score History on the chart (see HISTORY-010), {N} being the whole days since the record's date, rounded down.

| The player's record on the chart | The panel shows |
|---|---|
| a Phoenix-scored record with a score | the score, colored and marked as the player's peers choose (see PEERS-014, PEERS-016), and "Recorded {N} days ago" |
| an older mix's record | the letter grade as a picture, broken or not, the score beside it when one was given, and "Recorded {N} days ago" |
| none, or a Phoenix-scored record with no score | "No score yet — record your first attempt and this lights up." and no age |

#### Scenario: no record yet
- **GIVEN** PlayerTwo is signed in and has no record on a Phoenix 2 chart
- **WHEN** they open the chart's page
- **THEN** the panel reads "Your best · Phoenix 2" and "No score yet — record your first attempt and this lights up."

#### Scenario: a legacy record
- **GIVEN** PlayerTwo's Prime 2 record on a chart is an S with the score 255,800
- **WHEN** they open the chart's page on Prime 2
- **THEN** the panel shows the S picture and 255,800

### Requirement: RECORD-010 `POST api/phoenixScores` records a score for the token's player
`POST api/phoenixScores` MUST record one score for the player whose personal token calls it (see APIAUTH-001), on the
chart of that mix whose song, type and level all match, reading its JSON body and query string as the table says.

| Field | Read as |
|---|---|
| `SongName` | the song, trimmed, in any letter case; missing, empty or only spaces is refused |
| `ChartType` | the chart's type, written exactly as `Single`, `Double`, `SinglePerformance`, `DoublePerformance`, `CoOp` or `HalfDouble`, letter case included; a whole number is read as that position in the list, from 0, and one past the list finds no chart; two names joined by a comma are read as one type rather than refused |
| `ChartLevel` | the chart's level, a whole number from 1 to 29 |
| `Plate` | missing or `null`: no plate; otherwise written exactly as `RoughGame`, `FairGame`, `TalentedGame`, `MarvelousGame`, `SuperbGame`, `ExtremeGame`, `UltimateGame` or `PerfectGame`, letter case included, or a whole number, which is not refused even past the list; two names joined by a comma are read as one plate rather than refused; an empty value is refused; dropped when `IsBroken` is true |
| `Score` | missing or `null`: a record with no score; otherwise a whole number from 0 to 1,000,000 |
| `IsBroken` | whether the run broke; missing is a pass |
| `Mix` | `Phoenix` when missing or blank, or `Phoenix2` (see APICONV-001) |
| `KeepBestStats` (query string) | `true` replaces the record only when the submission beats it (see RECORD-012); missing, `false`, or a value that is not `true` or `false` (see APICONV-010) replaces it |

#### Scenario: a Phoenix 2 score
- **GIVEN** PlayerOne's personal token, and Kugutsu S25 is in the Phoenix 2 catalog
- **WHEN** a tool posts `SongName` "kugutsu", `ChartType` "Single", `ChartLevel` 25, `Score` 987654, `Plate` "SuperbGame" and `Mix` "Phoenix2"
- **THEN** PlayerOne's Phoenix 2 record on Kugutsu S25 is 987,654, Superb Game

### Requirement: RECORD-011 The record API checks in a fixed order
`POST api/phoenixScores` MUST check its request in the order of the table and MUST answer the first check that fails
with its status and plain sentence (see APICONV-002), recording nothing. A body that is missing or is not JSON it can
read MUST NOT be refused this way: it fails (see APICONV-005).

| Order | Check | Answer when it fails |
|---|---|---|
| 1 | `SongName` is given | `400` "Song name is invalid" |
| 2 | `ChartLevel` is from 1 to 29 | `400` "Difficulty level is invalid" |
| 3 | `ChartType` is one it reads | `400` "Chart Type is Invalid" |
| 4 | `Plate`, when given, is one it reads | `400` "Plate is Invalid" |
| 5 | `Score`, when given, is from 0 to 1,000,000 | `400` "Score is invalid" |
| 6 | `Mix` is one it reads | `400` "Mix is invalid, valid values: Phoenix, Phoenix2" |
| 7 | the mix holds the chart | `404` "Chart not found" |
| 8 | no official import is running for the player on the mix (see IMPORT-013) | `409` "An import is running for this mix. Try again when it finishes." |

#### Scenario: a misspelled plate on a mix the tool also got wrong
- **GIVEN** a tool holds PlayerOne's personal token
- **WHEN** it posts a valid song, type and level with `Plate` "roughgame" and `Mix` "XX"
- **THEN** the answer is `400` "Plate is Invalid"

#### Scenario: a score while the player imports
- **GIVEN** PlayerOne's Phoenix 2 import is running
- **WHEN** their tool posts a valid Phoenix 2 score
- **THEN** the answer is `409` "An import is running for this mix. Try again when it finishes."
- **AND** nothing is recorded

### Requirement: RECORD-012 Without `KeepBestStats` the API replaces the record; with it the API only raises it
Without `KeepBestStats=true`, a recorded score MUST replace the player's record as a typed score does (see RECORD-005),
broken runs keeping no plate; with `KeepBestStats=true`, it MUST replace the record only when it beats it by the rule
that decides a player's record on a chart (see BEST-002), and otherwise MUST leave the record as it was.

#### Scenario: a lower score with KeepBestStats
- **GIVEN** PlayerOne's Phoenix record on a chart is 950,000, Fair Game
- **WHEN** their tool posts 900,000 with `Plate` "SuperbGame" and `KeepBestStats=true`
- **THEN** the record stays 950,000, Fair Game

#### Scenario: a lower score without KeepBestStats
- **GIVEN** PlayerOne's Phoenix record on a chart is 950,000, Fair Game
- **WHEN** their tool posts 900,000 with `Plate` "SuperbGame" and no `KeepBestStats`
- **THEN** the record is 900,000, Superb Game

### Requirement: RECORD-013 An accepted record call answers 200 with no body
A call that passes every check MUST be answered `200` with no body, whether or not the player's record changed.

#### Scenario: a score that changes nothing
- **GIVEN** PlayerOne's Phoenix record on a chart is 950,000, Fair Game
- **WHEN** their tool posts 900,000 with `KeepBestStats=true`
- **THEN** the answer is `200` with no body

### Requirement: RECORD-014 In Chart Details a player taps the plate they got
A signed-in player MUST find `Record` at the foot of a chart's details, wherever the dialog was opened. It MUST put the
form in the place of their score, on the dialog's mix, filled with their record there, and `Cancel` MUST put the score
back, asking first when a number was typed or a plate tapped, but not when a plate was only taken off. What a save sends
MUST follow the table, and RECORD-005 to RECORD-007 MUST hold for it. A save that fails MUST say so in the form with
what was typed still in it, or in a message once the dialog is closed or shows another chart.

| Mix | What there is to tap | Nothing tapped |
|---|---|---|
| Phoenix, Phoenix 2, Rise Arcade | RG, FG, TG, MG, SG, EG, UG, PG | a broken run; the button reads "Save as broken" |
| Rise | Passed, NM, FC, PG | a broken run; the button reads "Save as broken" |
| XX and the mixes before it | the letter grades from F to SSS; a second tap on the same one says it broke, a third takes that back | Save stays off; the score is optional |

On a Phoenix-scored mix Save MUST stay off until a score from 0 to 1,000,000 is typed, three digits MUST count as
thousands, so 991 saves 991,000, 1,000,000 MUST be a Perfect Game by itself, and no lower score can be one. A pass kept
without a plate MUST open with nothing tapped, except on Rise, where it MUST open on Passed. A save that would put a
broken run in the place of a pass MUST say "Replaces a pass" first.

#### Scenario: a pass
- **GIVEN** PlayerOne's best on a Phoenix 2 chart is 988,643, Marvelous Game
- **WHEN** they press `Record`, type 991,204, tap SG and save
- **THEN** their record is 991,204, Superb Game

#### Scenario: nothing tapped
- **GIVEN** PlayerOne has no record on a Phoenix 2 chart
- **WHEN** they press `Record`, type 845,000 and tap nothing
- **THEN** the button reads "Save as broken"
- **AND** pressed, their record is a broken 845,000

#### Scenario: a pass on Rise without a mark
- **GIVEN** PlayerTwo has the dialog open on Rise
- **WHEN** they type 930,000, tap Passed and save
- **THEN** their record is a pass of 930,000 with no mark

### Requirement: RECORD-015 What Chart Details shows after a save
After a save the dialog MUST show, in the score's place, the saved score with what the table says of it, and for a pass
what it's worth, the PUMBILITY it added or took away and what the next grade takes; a broken run MUST show none of
those. A goal that the player had pressed (see DETAILS-021) and a better score reached MUST lead: "What you aimed for".
A first Perfect Game on the chart MUST lead instead, whatever was aimed for: "Your first on this chart". `Share` MUST
hand on the chart page's address, and `Done` MUST go back to the score as it now stands, with everything about it - its
standing, the boards, the goals and `History` - as after the save.

| The save | It reads |
|---|---|
| a better pass | "+{points}", "was {score}" |
| a lower pass, or a broken run over a pass | "Replaced {score}" |
| the same score with another plate | "Same score, now with {plate}" |
| nothing that changes the record (see RECORD-005) | "Same as before. Nothing changed" |
| a first pass, or a broken run where there was no pass | nothing more |

#### Scenario: the goal reached
- **GIVEN** PlayerOne pressed SSS on a chart, with a best of 988,643
- **WHEN** they save 991,204
- **THEN** it leads with "What you aimed for", with 991,204, "+2,561" and "was 988,643"

#### Scenario: a correction downward
- **GIVEN** PlayerOne's best on a chart is 988,643
- **WHEN** they save 968,643 as a pass
- **THEN** it reads "Replaced 988,643", with the PUMBILITY it took away
