---
prefix: XXUP
claims:
  routes: [/UploadXXScores]
---
# Upload XX Scores - a spreadsheet of letter grades for older mixes

## Purpose

XX and every mix before it keep letter grades rather than Phoenix scores, and no official site still serves their
records, so a player who kept those grades in a spreadsheet brings them in on `/UploadXXScores`: one CSV of song,
difficulty, letter grade, broken and an optional score, read against the legacy mix the player picks. The page shows
what parsed and what failed, saves on the player's word, and hands the failed rows back as a file to fix and upload
again. By default a row can only raise a record; the player can switch that off and let the file replace their
records, and a row with no letter grade deletes the record on its chart. This is one of the ways scores come onto PIU
Scores: typing one in with the Record Score form, the spreadsheet upload for the Phoenix-scored mixes in Import
options or on Rise's Import Scores page, the official import from a PIUGAME account, and the Plays API each have their
own specs, as do the record a row becomes, how the site's CSV downloads are written and what changed for a chart
between two mixes (see MIXPAGE-004).

## Requirements

### Requirement: XXUP-001 A signed-in player uploads, from four places
`/UploadXXScores` MUST be open to every signed-in player, and a visitor who is not signed in MUST be sent to `/Login`
(see SIGNIN-008). A player MUST reach it from the menus on a legacy mix (see NAV-023, NAV-024), from the `Upload file`
button the menu's import shows there (see MENUIMP-002), from the `Upload file` button `/UploadPhoenixScores` shows on a
legacy mix (see CURMIX-009), and from the `Upload XX Scores` button under Your Data on `/Account`, which is there on
every mix (see ACCOUNT-010).

#### Scenario: a visitor follows a link to the page
- **GIVEN** a visitor is not signed in
- **WHEN** they open `/UploadXXScores`
- **THEN** they are sent to `/Login`

### Requirement: XXUP-002 The start screen
The page MUST open on a card headed "Upload XX Scores" that says, in three paragraphs, that some players already
keep their scores in spreadsheets, that uploading one may be faster than typing thousands of grades, and that rows
which fail can be downloaded with their reasons afterwards. Below them it MUST offer the `Mix` picker (see
XXUP-003) and the switch "Let this file replace my records", off when the page opens, captioned as the table says,
and it MUST end in the buttons Supported Formats, Download Example and Upload Scores.

| The switch | Its caption |
|---|---|
| off | "Only improvements are kept. Score and grade rise separately." |
| on | "Every row in the file wins, even where it is worse than what you have." |

#### Scenario: turning the switch on
- **GIVEN** PlayerOne has just opened `/UploadXXScores`
- **WHEN** they turn on "Let this file replace my records"
- **THEN** the caption reads "Every row in the file wins, even where it is worse than what you have."

### Requirement: XXUP-003 The scores land on the mix the player picks
The `Mix` picker MUST list, by their display names, the twenty-nine mixes that keep letter grades (see CATALOG-002),
newest first by the timeline of CATALOG-001, from XX down to The 1st Dance Floor, and MUST start on the mix in view
when that is one of them and on XX otherwise. Every row MUST be matched against the picked mix's catalog and saved as
a record on that mix alone (see BEST-001).

#### Scenario: the mix in view is Phoenix 2
- **GIVEN** PlayerTwo's mix in view is Phoenix 2
- **WHEN** they open `/UploadXXScores`
- **THEN** the `Mix` picker reads XX

#### Scenario: the mix in view is Prime
- **GIVEN** PlayerTwo's mix in view is Prime
- **WHEN** they upload a file and save it
- **THEN** its rows become Prime records
- **AND** their XX records are unchanged

### Requirement: XXUP-004 One CSV file of up to 10 MB
Upload Scores MUST open a file picker offering `.csv` and `.xlsx` files, and the page MUST read only a file the
browser reports as `text/csv`, in any letter case. A file refused as the table says MUST leave the page on its start
screen with nothing read.

| The file | What the page says |
|---|---|
| over 10 MB (10,000,000 bytes), whatever its type | "File cannot be larger than 10 MB", before it is read |
| any type but `text/csv`, an `.xlsx` workbook among them | "Invalid file type" followed by the type the browser reported |
| missing a column XXUP-005 requires | that column's message |
| unreadable for any other reason | "There was an unknown error while parsing the file" |

#### Scenario: a workbook
- **GIVEN** PlayerThree keeps their grades in an `.xlsx` workbook
- **WHEN** they pick it with Upload Scores
- **THEN** the page says "Invalid file type" with the workbook's type
- **AND** the start screen is shown again

### Requirement: XXUP-005 The columns and how each cell is read
A file MUST start with a header row naming its columns, in any order, each name spelled exactly as below with its
letter case, and columns with any other name MUST be ignored. Each cell MUST be read as the table says; values may
carry spaces around them.

| Column | Missing from the header | Read as | Blank |
|---|---|---|---|
| `Song` | refused: "Spreadsheet is missing Song column" | the song's name, after the corrections in XXUP-007 | the row fails |
| `Difficulty` | refused: "Spreadsheet is missing Difficulty column" | a difficulty shorthand, read as CATALOG-007 reads one, its level matched against the chart's level on the picked mix (see XXUP-008) | the row fails |
| `LetterGrade` | refused: "Spreadsheet is missing XXLetterGrade column" | `F`, `D`, `C`, `B`, `A`, `S`, `SS` or `SSS` (see PSCALC-003), in any letter case | the record on the row's chart is deleted (see XXUP-010) |
| `IsBroken` | refused: "There was an unknown error while parsing the file" | broken for `true` or `1`; a pass for `false` or any other whole number; letter case ignored | a pass |
| `Score` | refused: "There was an unknown error while parsing the file" | a whole number from 0 to 200,000,000, written without thousands separators | no score |

#### Scenario: the example's columns in another order
- **GIVEN** PlayerFour's file has the header `LetterGrade,Song,Score,IsBroken,Difficulty,Notes`
- **WHEN** they upload it
- **THEN** every row is read by its column names
- **AND** the `Notes` column is ignored

#### Scenario: a lowercase header
- **GIVEN** PlayerFour's file names its first column `song`
- **WHEN** they upload it
- **THEN** the page says "Spreadsheet is missing Song column"

### Requirement: XXUP-006 A row that cannot be read fails alone
A row whose cells cannot be read MUST be left out of the upload and listed among the failures with one reason, the
checks running in the order below, while every other row is still read.

| Checked | The row fails with |
|---|---|
| 1. `IsBroken` is not blank and is neither `true`, `false` nor a whole number | "Could not parse IsBroken Column" |
| 2. `Score` is not blank and is not a whole number from 0 to 200,000,000 | "Could not parse Score Column" |
| 3. `Song` is blank, `Difficulty` is not a chart type and level, or `LetterGrade` cannot be read as a grade | "Could not parse row" |

#### Scenario: a score written with commas
- **GIVEN** PlayerFive's file has a row on a D18 whose `Score` reads "1,250,000"
- **WHEN** they upload it
- **THEN** that row fails with "Could not parse Score Column"
- **AND** the file's other rows are parsed

### Requirement: XXUP-007 Song names the upload corrects
Before a row's song is matched, a `Song` cell that matches an entry of the page's correction list exactly - letter
case and inner spaces included, spaces around the name ignored - MUST be read as that entry's correct name. The
Supported Formats dialog's Song Names tab MUST list every entry of that list, From beside To, sorted by To, and the
upload MUST apply no correction the tab does not show. The list holds entries like these:

| From | To |
|---|---|
| Bethoven Virus | Beethoven Virus |
| Bad Apple | Bad Apple!! feat. Nomico |
| TQBFJOTLD | The Quick Brown Fox Jumps Over The Lazy Dog |
| Yog Sothoth Short Cut | Yog-Sothoth Short Cut |
| Re: End of a Dream | Re : End of a Dream |

#### Scenario: a misspelled title
- **GIVEN** PlayerSix's file has a row whose `Song` reads "Bethoven Virus"
- **WHEN** they upload it
- **THEN** the row is read as a grade on Beethoven Virus

#### Scenario: the same misspelling in lowercase
- **GIVEN** PlayerSix's file has a row whose `Song` reads "bethoven virus"
- **WHEN** they upload it
- **THEN** the name is not corrected, and the row fails when it is saved (see XXUP-008)

### Requirement: XXUP-008 A row is matched to a chart by song, type and level
At save, each row MUST be matched to the chart of the picked mix whose song name equals the row's, ignoring letter
case, and whose chart type and level equal the row's `Difficulty`; a row names no difficulty slot, so where two of
the mix's charts share a song, type and level the row MUST be saved on one of them. A row that matches no chart on
the picked mix MUST NOT be saved and MUST fail with "An unknown error occurred", as MUST a row whose save fails for
any other reason.

#### Scenario: a chart the mix never had
- **GIVEN** PlayerSeven picks The 1st Dance Floor, and their file has a row on Love Scenario S17
- **WHEN** they save the upload
- **THEN** that row fails with "An unknown error occurred"
- **AND** nothing is saved for it

### Requirement: XXUP-009 Nothing is saved until Save Scores
After a file is read, the page MUST show what it parsed and MUST NOT save anything until the player presses Save
Scores. That step MUST say "File type: Letter Grade CSV was detected.", the number of scores parsed and the number of
parse failures, and "Continuing will begin to save the uploaded scores over your existing records. You will not be
able to undo this. You will be able to stop the saving process, but it will not roll back uploads." It MUST offer
Cancel, which returns to the start screen; Show Scores, which swaps that text for a table of the parsed rows (Song,
Type, Level, XXLetterGrade, IsBroken) until Hide Scores; Save Scores; and Download Failures while any row failed to
parse.

#### Scenario: cancelling before saving
- **GIVEN** PlayerEight's file parsed 40 scores
- **WHEN** they press Cancel instead of Save Scores
- **THEN** the start screen is shown again
- **AND** none of their records has changed

### Requirement: XXUP-010 What a saved row does to the record
Save Scores MUST save the parsed rows one at a time, in the order the file lists them, each changing the record on
its chart as the table says; rows on the same chart therefore apply in turn, so with the switch on the last of them
stands. A record set this way MUST carry the time it was saved as its date (see BEST-011); with the switch on, a row
with a letter grade MUST be saved, and the record re-dated, even when it matches the record already.

| The row | "Let this file replace my records" off | On |
|---|---|---|
| has a letter grade | raises the grade and the score separately and never lowers either (see BEST-010) | replaces the record with the row as written: its grade, whether it is broken, and its score, a blank score leaving the record with none |
| has no letter grade | deletes the record on its chart | deletes the record on its chart |

#### Scenario: a correction downward
- **GIVEN** PlayerNine's Prime record on a D20 is an SS with a score of 2,100,000
- **WHEN** they save a row on that chart of A, broken, with no score, the switch on
- **THEN** their Prime record on it is a broken A with no score

#### Scenario: a blank grade with the switch off
- **GIVEN** PlayerNine has an XX record on Indestructible CoOp2
- **WHEN** they save a row on that chart with `LetterGrade` blank, the switch off
- **THEN** they have no XX record on that chart

### Requirement: XXUP-011 A saved change joins the player's play history
Each saved row that changes a record MUST add the record's new grade, broken and score to the player's play history
on that chart and mix, marked as coming from a spreadsheet upload. With the switch off, a row that changes nothing
(see BEST-010) MUST NOT add to it; with it on, every row with a letter grade MUST add an entry, even one that matches
the record; and a row that deletes a record MUST NOT add to it.

#### Scenario: a row that raises only the score
- **GIVEN** PlayerTen's XX record on a D18 is an S with a score of 1,190,000
- **WHEN** they save a row of A with a score of 1,250,000 on it, the switch off
- **THEN** their play history on that chart gains an entry of S with 1,250,000, from a spreadsheet upload

### Requirement: XXUP-012 Saving shows its progress and can be stopped
While saving, the page MUST say "If you leave this page or cancel, the upload will stop but you will not lose any
scores that have already been recorded from your upload." and show a progress bar with the line "{n}/{total}
Uploaded. {m:ss} Remaining. {failed} Failed to record", where {n} counts the rows tried so far, the one being saved
included, the time is an estimate from the pace so far, and the failures count every row that failed to parse or to
save. Cancel MUST stop the saving before the next row and return
to the start screen, and every row saved before it MUST stay saved.

#### Scenario: stopping halfway
- **GIVEN** PlayerEleven is saving a file of 200 rows and 100 are saved
- **WHEN** they press Cancel
- **THEN** the start screen is shown
- **AND** the 100 saved rows stay saved
- **AND** the rows still waiting stay unsaved

### Requirement: XXUP-013 How saving ends
When every row has been tried, the page MUST say "All charts you uploaded were successfully updated!" when no row
failed to parse or to save, and otherwise "You had a few charts that were not able to be downloaded. You can download
a CSV of the failures to make adjustments and try again." with Download Failures beside it; either way it MUST offer
Restart, which returns to the start screen.

#### Scenario: one row that matched nothing
- **GIVEN** every row of PlayerTwelve's file parsed, and one names a chart XX does not have
- **WHEN** the saving ends
- **THEN** the page says "You had a few charts that were not able to be downloaded. You can download a CSV of the failures to make adjustments and try again."
- **AND** Download Failures and Restart are offered

### Requirement: XXUP-014 Download Failures hands back the rows that failed
Download Failures MUST download `failedUploads.csv`, written as every CSV download is (see SHEET-016), with the
columns `Difficulty`, `Song`, `LetterGrade`, `IsBroken`, `Error`, `Score` and `Plate` and one row per failure, filled
as the table says, so the file can be fixed and uploaded again.

| Column | A row that failed to parse | A row that failed to save |
|---|---|---|
| `Difficulty`, `Song`, `LetterGrade` | the cells as the file wrote them | the chart's type shorthand and level, such as `S17`; the song name after XXUP-007's correction; the grade in capitals, blank for a row with none |
| `IsBroken` | the cell as the file wrote it | `True` or `False` |
| `Error` | the reason from XXUP-006, in English | the reason from XXUP-008, in the page's language |
| `Score` | the cell as the file wrote it | blank |
| `Plate` | blank | blank |

#### Scenario: a row with an unreadable broken flag
- **GIVEN** PlayerThirteen's file has a row whose `IsBroken` reads "maybe"
- **WHEN** they download the failures
- **THEN** the file holds that row's cells as written, with `Error` "Could not parse IsBroken Column"

### Requirement: XXUP-015 Download Example writes the same five rows on every mix
Download Example, on the start screen and on the Supported Formats dialog's CSV tab, MUST download `scoresExample.csv`,
written as every CSV download is (see SHEET-016), with the columns `Difficulty`, `Song`, `LetterGrade`, `IsBroken`
and `Score` in that order and the five rows below, whichever mix is picked; its `Score` column is blank.

| `Difficulty` | `Song` | `LetterGrade` | `IsBroken` |
|---|---|---|---|
| S17 | Love Scenario | SS | (blank) |
| D23 | Baroque Virus Remix | A | true |
| SP10 | Pumptris Quattro | SSS | 0 |
| CoOp2 | Indestructible | (blank) | (blank) |
| D25 | Gargoyle Full Song | F | FALSE |

#### Scenario: the example from the start screen
- **GIVEN** PlayerFourteen has just opened `/UploadXXScores`
- **WHEN** they press Download Example
- **THEN** `scoresExample.csv` downloads, without the Supported Formats dialog opening

### Requirement: XXUP-016 The Supported Formats dialog
Supported Formats MUST open a dialog with the tabs CSV, XLSX and Song Names and a Close button. The CSV tab MUST
say CSV is the suggested format, that the first row names the columns and that an empty letter grade removes the
score from the player's saved scores, beside a Download Example button. The XLSX tab MUST describe a workbook format,
with columns read by position, the difficulty taken from the worksheet name and two styles of grade, and link the
TRUE/FALSE Template and the Letter Grade Template in a new tab, although the upload refuses a workbook (see
XXUP-004). The Song Names tab MUST list the corrections (see XXUP-007).

#### Scenario: opening the dialog
- **GIVEN** PlayerFifteen is on the start screen
- **WHEN** they press Supported Formats
- **THEN** a dialog opens on its CSV tab, with the XLSX and Song Names tabs beside it
