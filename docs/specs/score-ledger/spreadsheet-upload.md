---
prefix: SHEET
---
# Spreadsheet upload - a CSV of scores on the Import Scores page

## Purpose

A signed-in player on a Phoenix-scored mix - Phoenix, Phoenix 2, Rise or Rise Arcade - can bring scores in as a
spreadsheet on the Import Scores page: a CSV the console script wrote from their own best scores on the official PIU
site, a spreadsheet they keep themselves on the page's example, or the Account page's Download Scores file edited and
sent back. The page reads the file against the mix in view, shows what parsed and what failed, and saves on the
player's word: a passing row becomes the record on its chart even when it is lower, and a broken row can only raise
one. Rows that fail come back as a file, each with the reason it failed, to fix and upload again. This spec also says how every CSV download the site
writes this way is encoded. The console script runs on the official PIU site in the player's own browser tab; that
site's behavior is not described here. The official import, the Scores Watcher and the other ways a mix's scores
arrive (see IMPORT-002, IMPORT-004), the record a score becomes (see BEST-003), and the older mixes' letter-grade
upload (see XXUP-001) have their own specs.

## Requirements

### Requirement: SHEET-001 Where the spreadsheet upload is offered
The Import Scores page MUST offer the spreadsheet upload on the four Phoenix-scored mixes as the table says, each
place with a Download Example button before an Upload CSV button, and once a file is picked the upload's later steps
(see SHEET-006 and SHEET-009) MUST show in that same place.

| Mix in view | Where it is | What it holds before a file is picked |
|---|---|---|
| Phoenix, Phoenix 2 | "Manual import — console script + CSV", collapsed until opened, below the import form, captioned "For re-importing older scores" | four steps: "Choose which pages of your best scores to pull. Leave To page empty for all of them." with From page and To page; "Copy the script." with Copy Script; "While logged in on {0}, paste it into the browser console (F12) — it downloads a CSV of your scores. Ad blockers can break it.", naming the mix's own official site; "Upload the CSV here. A spreadsheet you keep yourself works too — download the example for its columns." with Download Example and Upload CSV |
| Rise, Rise Arcade | "Upload a spreadsheet", a column of the Import Scores card | "Fill one in yourself, one row per chart. A passing row becomes your score on that chart, even if it's lower.", "Columns: Song, Difficulty (S16, HD23, D20), Score, Plate (PG, FC or NM — the plate code on an arcade mix), IsBroken.", Download Example and Upload CSV |

#### Scenario: a Rise player's page
- **GIVEN** PlayerOne's mix in view is Rise
- **WHEN** they open the Import Scores page
- **THEN** the card's "Upload a spreadsheet" column offers Download Example and Upload CSV
- **AND** no console script is offered

### Requirement: SHEET-002 The columns a scores spreadsheet carries
An uploaded file MUST be read as CSV text whatever its type, its first row naming the columns, and MUST carry the
columns `Song`, `Difficulty`, `Score` and `Plate`, checked in that order; the first one missing MUST stop the upload
with a message, in English in every locale, before any row is read. `IsBroken` MUST be optional, and any other
column - `LetterGrade`, `RecordedDate`, the example's notes, the failures file's `Error` - MUST be ignored. A file
that begins with a byte-order mark MUST read the same as one that does not.

| Column missing | The message |
|---|---|
| `Song` | Spreadsheet is missing Song column |
| `Difficulty` | Spreadsheet is missing Difficulty column |
| `Score` | Spreadsheet is missing Score column |
| `Plate` | Spreadsheet is missing Plate column |

#### Scenario: a sheet with no Plate column
- **GIVEN** PlayerTwo's file has the columns Song, Difficulty and Score
- **WHEN** they upload it
- **THEN** the page says "Spreadsheet is missing Plate column"
- **AND** nothing is parsed

### Requirement: SHEET-003 How each row's cells are read
Each row MUST be read as the table says, against the mix in view: a row MUST fail at the first check it fails, in
the table's order, with that check's reason, and the rows after it MUST still be read.

| Cell | Read as | The row fails with |
|---|---|---|
| `Score` | blank: no score; a whole number from 0 to 1,000,000 written as digits, spaces around it ignored, with no grouping marks: that score | "Could not parse Score Column" |
| `IsBroken` | blank, or no such column: a pass; `true` or `false` in any capitals, spaces around it ignored: broken or not | "Could not parse IsBroken Column" |
| `Plate` on a broken row | ignored; the row carries no plate | - |
| `Plate` on a passing row, Phoenix, Phoenix 2 or Rise Arcade | a plate's shorthand (`PG` `UG` `EG` `SG` `MG` `TG` `FG` `RG`, see PSCALC-003) in any capitals, spaces around it ignored; blank is not accepted | "Could not parse Plate Column" |
| `Plate` on a passing row, Rise | `PG`, `FC` or `NM` in any capitals, or the plate code each is stored under (`PG`, `UG`, `SG`, see PSCALC-005); blank: a clear with no mark | "Could not parse Plate Column" |
| `Song` | corrected as SHEET-004 says, then found on the mix in view as SHEET-017 says; a quoted name may hold commas; blank is not accepted | "Could not parse Song Column" |
| `Difficulty` | a chart's difficulty shorthand, read as CATALOG-007 says; a co-op may also be written `CoOp`, `Co-Op` or `C` and then its player count, spaces and one `x` allowed between them, in any capitals: `CoOp x2`, `CO-OP x3`, `Co-Op 2`, `C x2` | "Could not parse Difficulty Column" |
| the chart | the chart of the song SHEET-017 finds, at that type and level, on the mix in view; no song found, or no such chart, is a failure | "Chart not found: {0} {1}", the song as SHEET-004 corrects it and the type and level as a shorthand: `S17`, `D24`, `CoOp2`, `HD20` |

#### Scenario: one unreadable cell
- **GIVEN** PlayerThree's file has a row for Arcana Force D20 whose IsBroken reads FALSO, and a second row that reads cleanly
- **WHEN** they upload it
- **THEN** the page counts one score parsed and one parse failure
- **AND** the failed row's reason is "Could not parse IsBroken Column"

#### Scenario: a blank plate on a Phoenix 2 pass
- **GIVEN** PlayerFour's mix in view is Phoenix 2 and their file has a passing row with an empty Plate
- **WHEN** they upload it
- **THEN** that row fails with "Could not parse Plate Column"

#### Scenario: a co-op written with an x
- **GIVEN** PlayerFour's mix in view is Phoenix 2, which holds a CO-OP x2 of `Dual Racing <RED vs BLUE>`
- **WHEN** they upload a file whose row for that song reads `CoOp x2` under Difficulty
- **THEN** the row is read as a score on that CO-OP x2

#### Scenario: a level the song does not have
- **GIVEN** PlayerFour's mix in view is Phoenix 2, which holds Conflict but no Conflict D9
- **WHEN** they upload a file whose row reads Conflict, D9
- **THEN** that row fails with "Chart not found: Conflict D9"

### Requirement: SHEET-004 Song names the upload corrects
Before a row's song is matched, its name MUST be corrected as the table says, ignoring capitals, so that spellings
older script files carry still find their song.

| A `Song` cell that | Is read as |
|---|---|
| starts with "Cross Ray (feat" | Cross Ray |
| contains "Amai Yuuwaku Dangerous" | Amai Yuuwaku Dangerous |
| starts with "Kasou Shinja" and does not contain "Short" | Kasou Shinja |
| starts with "Kasou Shinja" and contains "Short" | Kasou Shinja - SHORT CUT - |
| is "Witch Doctor Num1" | Witch Doctor #1 |
| ends with "End of a Dream" | Re:End of a Dream |

#### Scenario: an old script file
- **GIVEN** PlayerFive's file has a row whose Song reads "Witch Doctor Num1"
- **WHEN** they upload it on a mix that has Witch Doctor #1
- **THEN** the row is read as a score on Witch Doctor #1

### Requirement: SHEET-005 A file over 10 MB or one that cannot be read is refused
A file over 10 MB MUST be refused with "File cannot be larger than 10 MB" before it is read, and a file that fails
to read for any reason SHEET-002 and SHEET-003 do not name MUST be refused with "There was an unknown error while
parsing the file"; either way the upload MUST return to where it started with nothing parsed.

#### Scenario: an oversized file
- **GIVEN** PlayerSix picks a file of 12 MB
- **WHEN** the upload starts
- **THEN** the page says "File cannot be larger than 10 MB"
- **AND** Download Example and Upload CSV are offered again

### Requirement: SHEET-006 Nothing is saved until Save Scores
While a file is read the page MUST say "Spreadsheet is uploading and being processed..." with a Cancel button, and
once it is read MUST show "Scores Parsed" and "Parse Failures" with their counts, "Your file becomes your records,
even where it scores lower. Broken scores never lower a record. Saving can't be undone — stopping midway keeps
what's already saved.", and the buttons Save Scores, Download Failures when a row failed, and Cancel. Nothing MUST
be saved before Save Scores is pressed, and Cancel MUST return the upload to where it started.

#### Scenario: cancelling at the confirm step
- **GIVEN** PlayerSeven's file parsed 40 scores and 2 failures
- **WHEN** they press Cancel
- **THEN** none of the 40 scores is saved
- **AND** Download Example and Upload CSV are offered again

### Requirement: SHEET-007 A passing row becomes the record as written
On Save Scores, a passing row MUST become the player's record on its chart on the mix in view as the file gives it -
its score, or no score when the cell was blank, and its plate - even when that is lower than the record it replaces
or replaces a broken record (see BEST-003), and a passing row the record already equals in score, plate and pass
MUST be skipped (see BEST-004). Every row MUST be compared with the records as they stood when Save Scores was
pressed, and the rows kept MUST be saved in file order, so where several passing rows name one chart, the last of
them that differs from that record stands. Each saved row MUST be dated when it is saved (see BEST-011); no date in
the file is read.

#### Scenario: a lower score replaces the record
- **GIVEN** PlayerEight's Phoenix 2 record on Conflict S17 is 900,000 with a Fair Game
- **WHEN** they save a file whose Conflict S17 row is a pass of 880,000 with plate FG
- **THEN** their record on Conflict S17 is 880,000 with a Fair Game

#### Scenario: an unchanged row
- **GIVEN** PlayerEight's record on Conflict S17 is 880,000 with a Fair Game
- **WHEN** they save a file whose only row is Conflict S17, a pass of 880,000 with plate FG
- **THEN** the save counts 0 rows to save

### Requirement: SHEET-008 A broken row can only raise a record
On Save Scores, a broken row MUST be saved only while the player's choice to record broken scores as their best is
on (see BEST-008), and then only where the chart has no record or holds a lower broken one (see BEST-002): a broken
row MUST NOT lower a record and MUST NOT replace a pass. A broken row with a score of 0 MUST NOT be stored (see
BEST-006). A broken row left unsaved for any of these reasons MUST NOT be counted among the Parse Failures or
written to the failures file.

| The chart's record | A broken row of 702,300 |
|---|---|
| none | becomes the record, broken |
| broken, 426,227 | becomes the record, broken |
| broken, 702,300 | is skipped |
| broken, 944,503 | is skipped |
| a pass of any score | is skipped |

#### Scenario: the choice is off
- **GIVEN** PlayerNine's mix in view is Phoenix and their choice to record broken scores as their best is off
- **WHEN** they save a file with a passing row and a broken row on charts with no record
- **THEN** the passing row becomes a record
- **AND** the broken row is not saved

### Requirement: SHEET-009 Saving shows its progress and ends in one of three ways
Save Scores MUST save nothing while an official import is running for the player on the mix in view (see IMPORT-013),
saying "An import is running on this mix. Save again once it finishes." and staying on the confirm step; it MUST ask
once, when pressed, so an import that starts while rows save lets the save finish. While rows save the page MUST say
"Leaving or cancelling stops the upload; scores already saved stay." and "{saved}/{to save} Uploaded. {time left}
Remaining. {parse failures} Failed to record", the time left in minutes and seconds, or "-:--" until the first row is
saved, with a Cancel button. The saves MUST go in file order, into the player's stored session for spreadsheet uploads
(see UNDO-002), and the upload MUST end as the table says; however it ends, the rows already saved MUST stay saved,
and the page MUST then ask for the upload's saved scores to be announced without waiting out the batch's timer (see
BATCH-006).

| How it ends | What the page shows |
|---|---|
| every row to save saved, no row failed to parse | "All charts you uploaded were successfully updated!" and Restart |
| every row to save saved, some rows failed to parse | "Some rows couldn't be imported. Download the failures, fix them, and re-upload." with Download Failures and Restart |
| Cancel | the rows not yet reached are not saved, and the upload returns to where it started |
| a row fails to save | the rows after it are not saved, and the page shows the error bar (see PAGE-008) |

#### Scenario: cancelling part way
- **GIVEN** PlayerTen's save has written 30 of 120 rows
- **WHEN** they press Cancel
- **THEN** the 30 saved rows stay their records
- **AND** the other 90 rows are not saved

#### Scenario: an import already running
- **GIVEN** PlayerTen's Phoenix 2 import is running, and their file has parsed with Phoenix 2 in view
- **WHEN** they press Save Scores
- **THEN** the page says "An import is running on this mix. Save again once it finishes."
- **AND** no row is saved

### Requirement: SHEET-010 Download Failures hands back the rows that failed
Download Failures MUST download `failedUploads.csv` (see SHEET-016) with one row per failed row, in file order,
under the columns `Difficulty`, `Song`, `LetterGrade`, `IsBroken`, `Error`, `Score` and `Plate`: `Difficulty`,
`Song`, `Score` and `Plate` as the file had them, `Error` the reason SHEET-003 names, and `LetterGrade` and
`IsBroken` always empty.

#### Scenario: a song the mix does not have
- **GIVEN** PlayerEleven's upload failed one row, "Simon Says, EURODANCE!! (feat. Sara☆M)" D24, finding no chart
- **WHEN** they press Download Failures
- **THEN** `failedUploads.csv` holds that row with the song name intact and the Error "Chart not found: Simon Says, EURODANCE!! (feat. Sara☆M) D24"

### Requirement: SHEET-011 Download Example writes five rows the mix can upload as they are
Download Example MUST download `piu-scores-example-<mix>.csv`, the mix's name in lower case with its spaces as
hyphens, holding the columns `Song`, `Difficulty`, `Score`, `Plate`, `IsBroken` and a notes column headed "Notes
(not imported)" in the page's language, with the rows of the mix's set below. Each row MUST name a chart the mix in
view has, never one an earlier row took: that song's chart of the row's type at the level nearest the row's, else
any chart of that type at the nearest level, the lower level and then the song name breaking ties. A row whose type
the mix has no chart of MUST be left out, a mix without Doubles MUST take Half-Doubles in their place, and
`IsBroken` MUST read `TRUE` or `FALSE`.

| Set | Song | Type | Level | Score | Plate | IsBroken |
|---|---|---|---|---|---|---|
| Phoenix, Phoenix 2, Rise Arcade | BRAIN POWER | Single | 16 | 993512 | UG | FALSE |
| | Conflict | Single | 17 | 978220 | SG | FALSE |
| | Chinese restaurant | Single | 18 | 951004 | MG | FALSE |
| | Final Audition 2 | Double | 20 | 902750 | FG | FALSE |
| | Switronic | Double | 22 | 734560 | (empty) | TRUE |
| Rise | BRAIN POWER | Single | 16 | 1000000 | PG | FALSE |
| | Conflict | Single | 17 | 991250 | FC | FALSE |
| | Chinese restaurant | Single | 18 | 968400 | NM | FALSE |
| | Final Audition 2 | Half-Double | 20 | 921700 | (empty) | FALSE |
| | Switronic | Half-Double | 18 | 702300 | (empty) | TRUE |

#### Scenario: the example goes straight back in
- **GIVEN** PlayerTwelve's mix in view is Rise Arcade, which has all five example charts
- **WHEN** they upload the example they just downloaded, unchanged
- **THEN** the page counts five scores parsed and no parse failures

### Requirement: SHEET-012 Download Scores writes a file the upload reads back
On a Phoenix-scored mix, the Account page's Download Scores (see ACCOUNT-010) MUST download `scores.csv` (see
SHEET-016) with one row per record on the mix in view, ordered by level and then chart type, under the columns
`Difficulty`, `RecordedDate`, `Song`, `IsBroken`, `LetterGrade`, `Score` and `Plate`: the score as plain digits, the
plate as the mix's own shorthand, `IsBroken` as `True` or `False`, and the date in the page's language (see LANG-010).
Uploaded again unchanged, every record MUST read back as the same score, plate and pass, except a pass with no plate
on a mix that hands out plates, which fails as SHEET-003 says.

#### Scenario: a round trip on Phoenix 2
- **GIVEN** PlayerThirteen's Phoenix 2 records are 991,250 with an Ultimate Game on Conflict S17 and a broken 702,300 on Switronic S18
- **WHEN** they upload the `scores.csv` Download Scores gave them
- **THEN** the page reads Conflict S17 as 991250 with an Ultimate Game and Switronic S18 as broken

### Requirement: SHEET-013 Copy Script builds the console script for the mix's own site
On Phoenix and Phoenix 2, Copy Script MUST put on the clipboard a console script built for the mix in view's
official site and the pages chosen, saying "Copied to clipboard!". The script MUST read the player's best scores
from From page through To page, or through the last page when To page is empty, each page number taken as at least
1, and MUST stop or save as the table says, its alerts in English in every locale.

| When the script | It |
|---|---|
| runs on any site but the mix's own | alerts that it reads scores from the mix's own site, naming it and asking the player to open it, sign in and run the script there, and reads nothing |
| finds no scores on its first page | alerts "No scores found", asking the player to sign in on the mix's own site first and run it again |
| reads no score to save | alerts "No scores to save - {n} stage breaks and UCS charts were skipped." |
| reads at least one score | saves `piu-scores.csv`, beginning with a byte-order mark |

#### Scenario: pages 3 to 5
- **GIVEN** PlayerFourteen's mix in view is Phoenix 2, with From page 3 and To page 5
- **WHEN** they press Copy Script
- **THEN** the copied script reads pages 3, 4 and 5 of their best scores on the Phoenix 2 official site

### Requirement: SHEET-014 What the console script writes from each best score
The script MUST write the header `Song,Difficulty,Score,LetterGrade,Plate,IsBroken` and one row per best score as the
table says, MUST skip UCS charts and stage breaks, and MUST skip a card it cannot read, counting it in the
browser console, while the other cards are still written.

| From the official site's best score | Written as |
|---|---|
| the song name | `Song`, quoted |
| the stepball's chart type and level digits | `Difficulty`, the type in capitals then the level, `29` when no level digits are found |
| the score | `Score`, with its commas removed |
| the grade | `LetterGrade`, a plus grade's `_p` written `+` |
| the plate | `Plate`, its code; empty when there is no plate |
| whether a plate was awarded | `IsBroken`: `false` with a plate, `true` without |
| a UCS chart | skipped |
| no plate, and an empty grade or a score of 0 | skipped as a stage break |

#### Scenario: a finished fail and a stage break
- **GIVEN** PlayerFifteen's Phoenix 2 best scores hold KUGUTSU S25 failed with 706,197 and a grade, and STAGER S17 with no plate and no grade
- **WHEN** the script runs on their best scores
- **THEN** the file holds the row `"KUGUTSU",S25,706197,x_b,,true`
- **AND** it holds no STAGER row

### Requirement: SHEET-015 Uploading the script's file
A file the console script wrote MUST upload like any other scores spreadsheet (see SHEET-002 to SHEET-009), its
`LetterGrade` column ignored, so that its passing bests become records as written and its broken bests are saved
only as SHEET-008 allows.

#### Scenario: the script's file goes in
- **GIVEN** PlayerFifteen has no Phoenix 2 records and their choice to record broken scores as their best is on
- **AND** their script file holds Iolite Sky D21 at 995140 with plate mg, and KUGUTSU S25 broken at 706197
- **WHEN** they save it on Phoenix 2
- **THEN** their Iolite Sky D21 record is 995,140, a pass with a Marvelous Game
- **AND** their KUGUTSU S25 record is 706,197, broken

### Requirement: SHEET-016 How CSV downloads are written
The CSV files the table names MUST be UTF-8 beginning with a byte-order mark, so song names in any script open intact
in a spreadsheet program, and each MUST be written as the table says.

| File | Written as |
|---|---|
| Download Example (SHEET-011), Download Failures (SHEET-010) and Download Scores (SHEET-012) | a header row of its column names, then one row per record, quoting a value where it needs it |
| The letter-grade upload's example and failures files (see XXUP-014, XXUP-015) | a header row of its column names, then one row per record, quoting a value where it needs it |
| Export CSV (see EXPORT-012) | its own columns (see EXPORT-007), served as `text/csv; charset=utf-8` |
| The March of Murlocs Planner's Download CSV | as MOMPLAN-022 says: only a value holding a comma or a double quote is quoted |

#### Scenario: a title with a comma and Japanese characters
- **GIVEN** a failed row's song is "Simon Says, EURODANCE!! (feat. Sara☆M)"
- **WHEN** `failedUploads.csv` is downloaded and opened as UTF-8
- **THEN** the file begins with the byte-order mark and then the header
- **AND** the song name reads back whole in one cell

### Requirement: SHEET-017 How a row's song is found on the mix
A row's song MUST be found among the songs on the mix in view by its `Song` cell, corrected as SHEET-004 says, at the
first step of the table that finds one; a row no step finds a song for MUST fail as SHEET-003 says.

| Step | The song found |
|---|---|
| 1 | the song of that name, spaces around it ignored and in any capitals |
| 2 | the song an official import reads that name as: one of the official spellings PIU Scores lists against a catalog song, or a song's Korean name (see IMPMAP-006) |
| 3 | the one song whose name holds the same letters and digits in the same order, in any capitals, every space, punctuation mark and symbol aside; none when two or more songs on the mix do |

#### Scenario: a name missing its space
- **GIVEN** PlayerSixteen's mix in view is Phoenix 2, which holds a D18 of Yoropiku Pikuyoro ! and no other song with its letters
- **WHEN** they upload a file whose row reads "Yoropiku Pikuyoro!", D18
- **THEN** the row is read as a score on Yoropiku Pikuyoro ! D18

#### Scenario: a title as the official site writes it
- **GIVEN** the catalog holds `나쵸 비치` as the Korean name of `Nacho Beach`, and PlayerSixteen's mix in view is Phoenix 2, which holds a Nacho Beach S12
- **WHEN** they upload a file whose row reads `나쵸 비치`, S12
- **THEN** the row is read as a score on Nacho Beach S12

#### Scenario: two songs with the same letters
- **GIVEN** PlayerSixteen's mix in view holds two songs named "Night Run" and "Night-Run", each with an S10
- **WHEN** they upload a file whose row reads "NightRun", S10
- **THEN** that row fails with "Chart not found: NightRun S10"
