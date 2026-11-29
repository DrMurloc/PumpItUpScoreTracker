---
prefix: IMPMAP
claims:
  events: [ScoreImportCompletedEvent, DailyStepScoreObservedEvent, OfficialPlayerLinkedEvent]
---
# Imported scores - what an official import reads and keeps

## Purpose

An official import signs in to a player's PIUGAME account on the official PIU site and reads it: the account page,
the game ID page, the best-score list, the recent plays and, on Phoenix 2, the PUMBILITY page. An Import and check
or a deep scan reads more. This spec holds the decision tables for what each of those pages becomes in PIU Scores -
record candidates, kept plays, note counts, titles, the game tag and avatar, the board tag an account is linked to,
and the cards it cannot match, listed for the maintainer - and the events an import publishes for the boards and challenges that react to it. When an import may start
(see IMPORT-010), the Import Scores page and what PIU Scores does with a PIUGAME password are the official import's
own spec; which score wins a record, how plays are kept and how an import is announced are the personal-bests,
score-history and score-batches specs. The official site's own behavior is not described here.

## Requirements

### Requirement: IMPMAP-001 What an official import reads, in order
An official import MUST take the steps the table gives, in its order, for the game card it was started for (see
IMPMAP-002), and MUST finish each step's writes before it reads the next page, so an import that ends part-way keeps
what its earlier steps wrote.

| Step | What it reads | What it writes or publishes |
|---|---|---|
| 1 | the account page | ends the import when the account cannot be read (see IMPMAP-003); otherwise links the board tag and publishes `OfficialPlayerLinkedEvent` (see IMPMAP-005) |
| 2 | on Phoenix 2 only, the game ID page | each game card it lists is connected to the importing account's PIUGAME sign-in unless another account already holds it (see SIGNMETH-013) |
| 3 | - | the player's PIUGAME session is handed to the tools that receive it (see PGSESS-001); a tool that fails never ends the import |
| 4 | - | the game tag and the avatar read in step 1 are saved on the account (see AVATAR-003) |
| 5 | on Phoenix only, the best list's page count | - |
| 6 | the game ID page, switching to the card started for where it is not the active one (see IMPMAP-002), the account page again, then the best list, as far as IMPMAP-009 says | the best-list cards that match no chart, listed under Missing charts (see IMPMAP-018) |
| 7 | the recent plays | note counts the mix does not hold yet (see IMPMAP-012), and the recent plays that match no chart, listed under Missing charts |
| 8 | on Phoenix 2 only, the PUMBILITY page | a PUMBILITY badge image PIU Scores does not hold yet (see IMPMAP-015) |
| 9 | - | `DailyStepScoreObservedEvent` for each of today's Daily Step charts played (see IMPMAP-014), then `ScoreImportCompletedEvent` (see IMPMAP-013) |
| 10 | - | the plays the import read are kept in play history (see HISTORY-001), then each record candidate (see IMPMAP-008, IMPMAP-011) is saved where BEST-002 ranks it above the player's record |
| 11 | on Import and check or a deep scan, the pages IMPMAP-016 gives | each record that pass raises, and the cards it read that match no chart, listed under Missing charts |
| 12 | - | on Phoenix, the page count read in step 5 is saved as the player's `PreviousPageCount` |
| 13 | - | one announcement of what the import changed (see BATCH-007) |

#### Scenario: the game tag outlives a failure later in the import
- **GIVEN** PlayerOne's game tag on PIU Scores is `NOVA#ONE`, and their Phoenix 2 account page now shows `NOVA #TWO`
- **WHEN** their Phoenix 2 import reads the account page and then fails on the best list
- **THEN** their game tag is `NOVA #TWO`
- **AND** the board tag `NOVA#TWO` is linked to their account

### Requirement: IMPMAP-002 Which game card an import reads
An import MUST read the game card the table gives for the way it was started. Where the import names a card, PIU Scores
MUST ask the official site to make it the account's active card before it reads the account page, and MUST NOT switch
it back afterward. The import's stored session MUST carry the game tag and card it
was started for (see UNDO-001).

| Started from | The card read |
|---|---|
| Import Scores, its Score check, or the Import Scores widget, with a card picked | that card |
| the same, with no card picked | the account's active card, as it stands; no card is switched |
| `POST api/phoenixScores/import`, with a `GameTag` | the card whose game tag is that, letter case and the spaces around it aside; when the account has none, nothing is imported and the request is refused (see IMPORT-020) |
| `POST api/phoenixScores/import`, with no `GameTag` | the first card the account's game ID page lists |

#### Scenario: importing a second card
- **GIVEN** PlayerTwo's PIUGAME account holds the cards `NOVA#ONE`, which is active, and `NOVA#THREE`
- **WHEN** they import `NOVA#THREE` from Import Scores
- **THEN** the import reads `NOVA#THREE`'s scores
- **AND** `NOVA#THREE` is the account's active card on the official site afterward

### Requirement: IMPMAP-003 The account page decides whether the import goes on
An import MUST read the account page before any score, and MUST end there, reading and writing nothing more, when the
page shows what the first row of the table that fits it says; an import started from Import Scores, its Score check or
the Import Scores widget MUST then report the table's message as its error (see IMPORT-011).

| The account page shows | The import |
|---|---|
| no title list, and the official site's sign-in form | ends: "Invalid Login Information" |
| no title list | ends: "No game profile is associated with this account yet." |
| a title list, and no profile picture in the official site's picture form | ends as a failure inside PIU Scores (see IMPHIST-002) |
| a title list but no profile name | ends: "No game profile is associated with this account yet." |
| a title list, a profile name and a profile picture | goes on, reading the fields the next table gives |

| Account page field | Becomes |
|---|---|
| the profile name | the game tag saved on the account (see AVATAR-003), and the board tag linked as IMPMAP-005 says |
| the profile picture | the avatar the import found, copied once into PIU Scores' own avatar store, Phoenix 2 pictures kept apart from Phoenix ones; a song picture in its place is no avatar (see AVATAR-003) |
| each title the list marks as held | a title the import reports, named as IMPMAP-004 says |
| each title not marked as held | dropped |

#### Scenario: a PIUGAME login with no game profile yet
- **GIVEN** PlayerThree's PIUGAME login is accepted, a game card is kept on their account, and their Phoenix 2 account page shows no title list
- **WHEN** they start a Phoenix 2 import from Import Scores
- **THEN** the import's error reads "No game profile is associated with this account yet."
- **AND** no board tag is linked and no score is read

### Requirement: IMPMAP-004 How an imported title is named
A title the account page marks as held MUST be reported under the name the page gives it, and a title whose name
contains `GAMER`, or is `LOVERS`, MUST carry the color the page marks it with, as the table says. The titles reported
MUST ride the import's announcement (see BATCH-007), and what they mean is TITLE-012's.

| The page's color mark | The name reported |
|---|---|
| `col1` | the name, then ` (Platinum)` |
| `col2` | the name, then ` (Gold)` |
| `col3` | the name, then ` (Silver)` |
| `col4` | the name, then ` (Bronze)` |
| any other, or none | the name alone |

#### Scenario: a colored gamer title
- **GIVEN** PlayerFour's account page marks `PERFECT GAMER` as held with the `col3` mark
- **WHEN** their official import reads the account page
- **THEN** it reports the title `PERFECT GAMER (Silver)`

### Requirement: IMPMAP-005 The board tag an account is linked to
Every official import that reads an account page MUST link the profile name, with every space removed, as a board tag
on the import's mix to the importing account, creating the tag when the boards have not shown it and taking it from
any other account that held it, so the account that last imported a tag holds it. A link MUST NOT be removed when a
later import reads a different profile name, so an account can hold several tags on a mix; where it does, the tag
shown as the account's MUST be the one most recently seen on the boards (see SWEEP-010), a tag first created by a
link counting as seen then. Each such import MUST publish `OfficialPlayerLinkedEvent` with the mix, the tag as stored
and the account, re-links of a tag the account already held included. The supplemented roll-up links tags too, as the table says (see SUPPL-006).

| Linked by | Which tag | Over another account's link |
|---|---|---|
| an official import | the profile name, spaces removed | replaces it |
| the supplemented roll-up | a public account's game tag, spaces removed | never; it links only a tag no account holds |

#### Scenario: a tag changes hands
- **GIVEN** the Phoenix 2 board tag `NOVA#ONE` is linked to PlayerFive's account
- **WHEN** PlayerSix's Phoenix 2 import reads `NOVA #ONE` as their profile name
- **THEN** `NOVA#ONE` is linked to PlayerSix's account
- **AND** no longer to PlayerFive's

### Requirement: IMPMAP-006 How a card is matched to a chart
Every card an import reads from the best list, the recent plays or a re-read MUST be matched to a chart on the
import's mix by its song name, chart type and level. A card's song name MUST be read from the card's text as the table
says, in its order; where the name so read names no song on the import's mix, the card MUST be matched again with its
song name read the same way from its title as the card's markup spells it, HTML-decoded. A card that matches no chart
either way MUST be dropped without an error, and listed under Missing charts (see IMPMAP-018).

| The song name on the card | Read as |
|---|---|
| spaces at either end | removed |
| one of the official spellings PIU Scores lists against a catalog song, for example `Re：End of a Dream` | that song's catalog name |
| a song's Korean name the catalog holds | that song's English name, from a copy of the Korean names kept up to 24 hours |
| any other name | as it stands |
| letter case | ignored when matching |

#### Scenario: a Korean title
- **GIVEN** the catalog holds `나쵸 비치` as the Korean name of `Nacho Beach`, and Phoenix 2 holds a Nacho Beach S12
- **WHEN** an import reads a best-list card for `나쵸 비치` S12
- **THEN** the card is read as Nacho Beach S12

#### Scenario: a title the card's text cuts short
- **GIVEN** Phoenix 2 holds a CO-OP x2 of `Dual Racing <RED vs BLUE>` and no song named `Dual Racing`
- **AND** PlayerEight's best-list card for that CO-OP x2 spells its title `Dual Racing <RED vs BLUE>` in its markup with the brackets unescaped, so the card's text reads `Dual Racing`
- **WHEN** their import reads the card
- **THEN** the card is read as the CO-OP x2 of `Dual Racing <RED vs BLUE>`

### Requirement: IMPMAP-007 The best list's two layouts
The best list MUST be read in whichever of the two layouts the page carries, whatever the mix, and each field MUST be
read as the table says.

| Field | The classic layout | The dated layout |
|---|---|---|
| How it is told apart | the page carries the classic best-score list | any other page |
| Song name | the card's song name | the card's song name |
| Chart type | the type art: `c` CO-OP, `s` Single, `d` Double; UCS art and any other one-letter art dropped; art in any other form read as Single Performance | the same |
| Level | the level's digit art; none readable reads as 29 | the same |
| Score | the card's score | the number in the score cell |
| Plate | the plate art | the plate art; no plate art anywhere on the card means a broken card |
| Stage break | never | a broken card whose grade slot is empty |
| Date | none | the card's date, written `yyyy-MM-dd HH:mm:ss (GMT+N)`, at that hour offset; any other form is no date |
| A card that cannot be read | dropped when its type, level, score or plate cannot be read; a card missing a part of the list's markup (its song name, type art, level art, score cell or plate cell) ends the import | dropped |

#### Scenario: a stage break on the dated layout
- **GIVEN** PlayerSeven's dated best list shows a D24 card with no plate art, an empty grade slot and the number 683,059
- **WHEN** their import reads it
- **THEN** the card is read as a broken stage break on that D24, dated as printed

### Requirement: IMPMAP-008 What a best-list card becomes
Each best-list card MUST become what the first row that fits it says, and only a record candidate MUST go on toward
the record (see IMPMAP-011 and BEST-002).

| The card | Becomes |
|---|---|
| matches no chart (see IMPMAP-006) | nothing; it is listed under Missing charts instead (see IMPMAP-018) |
| broken, scoring 0 | nothing: a walk-off (see BEST-006) |
| a stage break | never a record (see BEST-007); with a date, a play kept with no score and no judgments (see HISTORY-001) |
| broken, where "Record broken scores as your best" does not apply (see BEST-008) | nothing |
| on a chart a card already read in this import gave a candidate | replaces that candidate, unless the earlier card's date is the same as or later than its own |
| anything else | a record candidate: its score, its plate - none when broken - whether it is broken, and its date |

#### Scenario: a broken card while the choice is off
- **GIVEN** "Record broken scores as your best" does not apply to PlayerEight, who holds no record on a Phoenix 2 S20
- **WHEN** their import reads a broken, finished 812,000 on that S20 from the best list
- **THEN** no record is written on that S20

### Requirement: IMPMAP-009 How far an import reads the best list
An import MUST read the best list as far as the table says, by whether the list's first page holds a card with a date,
whatever the mix. Where an undated first page is read on Phoenix, the page count saved as `PreviousPageCount` by the
player's last Phoenix import that finished saving MUST set how many pages are read before the up-score search.

| The best list's first page | Pages read |
|---|---|
| holds a dated card | from page 1, until a page holds no card not already read in this import (same song, type, level, score and date), or 5 pages in a row hold no new work, or 1,000 pages are read; new work is a card on a chart of the mix that is neither a walk-off nor a stage break and that BEST-002 ranks above the record the player held when the import began |
| holds no dated card, on Phoenix, with a page count saved | pages 1 through the page count now, less the saved count, plus 1; then each next page until 4 pages in a row hold no up-score or the list ends, an up-score being a card on a chart of the mix that the player holds no record on or holds a lower score on |
| holds no dated card, otherwise - a first Phoenix import, a saved count that is not a number, or any other mix | every page |

#### Scenario: an up-score buried under charts already held
- **GIVEN** pages 1 to 3 of PlayerNine's dated best list hold only charts they already hold at the same score, and page 4 holds a raised score on an S21
- **WHEN** their import reads the best list
- **THEN** page 4 is read
- **AND** the raised S21 score is a record candidate

#### Scenario: a long run of nothing new
- **GIVEN** pages 1 to 5 of PlayerNine's dated best list hold nothing new, and page 6 holds a chart they never recorded
- **WHEN** their import reads the best list
- **THEN** page 6 is not read

### Requirement: IMPMAP-010 The recent plays
Each card on the recent plays MUST be read as the table says.

| Field | Read as |
|---|---|
| Song name, chart type and level | as on the best list (see IMPMAP-007), the card then matched to a chart (see IMPMAP-006) |
| Plate art anywhere on the card | the play passed; no plate art means the play is broken |
| `STAGE BREAK` where the score would be, or an empty grade slot, on a broken card | a stage break, with no score |
| Score | the printed score |
| `PERFECT`, `GREAT`, `GOOD`, `BAD`, `MISS` | the play's judgments |
| Plate of a passing play | the plate its judgments earn (see PSCALC-004); a broken play has none |
| Date | as on the dated best list; any other form is no date |
| A broken card with no Perfect, Great, Good or Bad | dropped: a walk-off (see BEST-006) |
| A card that cannot be read | dropped, the rest of the list still read |

#### Scenario: a passing play's plate
- **GIVEN** PlayerTen's recent plays show a passing S19 with 560 Perfect, 30 Great, 5 Good, 2 Bad and 3 Miss
- **WHEN** their import reads it
- **THEN** the play is a pass carrying the plate those judgments earn
- **AND** its judgments are 560, 30, 5, 2 and 3

### Requirement: IMPMAP-011 What the recent plays add to the record candidates
A chart's best recent play MUST be the play BEST-002 ranks first among its recent plays that are not stage breaks, and
it MUST change the chart's record candidate as the table says; a recent play MUST NOT otherwise change a candidate.
Each candidate MUST then take the judgments of the newest recent play on its chart with the same score and the same
broken flag, where one exists, and that play's time, when it has one, as its date (see BEST-011).

| The chart's best list candidate | Its best recent play | The candidate |
|---|---|---|
| none | any, where "Record broken scores as your best" applies (see BEST-008) | the best recent play |
| none | any, where it does not apply, a pass included | none |
| broken | one BEST-002 ranks above the candidate | the best recent play |
| broken | one it does not rank above | unchanged |
| a pass | any | unchanged |

#### Scenario: a better finished fail than the frozen card
- **GIVEN** PlayerOne's best list shows a broken 702,000 on a D23, and the broken choice applies
- **WHEN** their import reads a broken, finished 781,000 on that D23 among their recent plays
- **THEN** the D23's record candidate is the broken 781,000, carrying that play's judgments and time

### Requirement: IMPMAP-012 A note count from the recent plays
For each chart in the recent plays whose mix holds no note count, an import MUST take the total of the judgments of the
first passing play the recent plays list on that chart as the chart's note count on that mix (see CATALOG-010), a
Perfect Game included; a chart with no passing play MUST be left without one, for a later import.

#### Scenario: a break never teaches a count
- **GIVEN** Phoenix 2 holds no note count for an S17, and PlayerTwo's recent plays on it are one broken run judging 315 notes and one pass judging 1,000
- **WHEN** their import reads the recent plays
- **THEN** Phoenix 2's note count for that S17 is 1,000

### Requirement: IMPMAP-013 `ScoreImportCompletedEvent` carries each chart's best recent play
After the recent plays are read and before any score is saved, each official import MUST publish one
`ScoreImportCompletedEvent` as the table says, with one entry for each chart in the recent plays that has a best recent
play (see IMPMAP-011), whether or not that play becomes the record and whatever "Record broken scores as your best"
says; a chart whose recent plays are all stage breaks MUST have no entry, and an import with no entries MUST still
publish the event. The best list MUST NOT add an entry. What the weekly board does with it is WEEKLY-006's, and what
auto-submit does QUAL-015's.

| Field | Value |
|---|---|
| `EventId` | new for each event |
| `OccurredAt` | the server's clock when it is published |
| `SchemaVersion` | `1` |
| `Source` | `officialImport` |
| `UserId`, `Mix` | the importing account and the import's mix |
| `Scores` | one entry per chart, as above |
| an entry's `ChartId`, `Score`, `IsBroken` | the chart and its best recent play's score and broken flag |
| an entry's `Plate` | the best recent play's plate name, such as `FairGame`; none when it is broken |

#### Scenario: a losing pass is still reported
- **GIVEN** PlayerThree's record on a Phoenix 2 S21 is a passing 960,000, and their recent plays on it hold one passing 930,000
- **WHEN** their import publishes `ScoreImportCompletedEvent`
- **THEN** its S21 entry is a passing 930,000
- **AND** their record stays 960,000

### Requirement: IMPMAP-014 `DailyStepScoreObservedEvent` for today's Daily Step charts
For each chart in the recent plays that is one of the mix's current Daily Step charts and has a best recent play (see
IMPMAP-011), an import MUST publish one `DailyStepScoreObservedEvent` as the table says. What the Daily Step does with
it is DAILY-006's.

| Field | Value |
|---|---|
| `UserId`, `Mix`, `ChartId` | the importing account, the import's mix and the chart |
| `BestScore`, `BestPlate`, `BestIsBroken` | the best recent play's score, plate name (none when broken) and broken flag |
| `LowestPassScore`, `LowestPassPlate` | the lowest-scoring passing recent play's score and plate name; both none when no recent play on the chart passed |

#### Scenario: a Daily Step chart played three times
- **GIVEN** today's Phoenix 2 Daily Step chart is an S8, and PlayerFour's recent plays on it are a passing 980,000, a passing 690,000 and a broken 540,000
- **WHEN** their import reads the recent plays
- **THEN** it publishes one `DailyStepScoreObservedEvent` with `BestScore` 980,000 and `LowestPassScore` 690,000

### Requirement: IMPMAP-015 The PUMBILITY page on Phoenix 2
Each Phoenix 2 import MUST read the account's PUMBILITY page after the recent plays, and an Import and check on any mix
MUST read it again for its count (see CHECK-008). Where a Phoenix 2 PUMBILITY page shows a badge whose number PIU
Scores holds no image for, PIU Scores MUST copy the badge image the page shows into its own store under that number,
once, for the level ladder to show (see TITLE-005); a page with no badge MUST copy nothing. A failure copying the badge
MUST NOT end the import or the check, and a failure reading the page MUST NOT end a Phoenix 2 import, though it ends an
Import and check's count like any other failed read (see IMPMAP-017).

#### Scenario: a badge seen for the first time
- **GIVEN** PIU Scores holds no image for PUMBILITY badge 12
- **WHEN** PlayerFive's Phoenix 2 import reads a PUMBILITY page showing badge 12
- **THEN** PIU Scores holds badge 12's image from then on

### Requirement: IMPMAP-016 What Import and check and a deep scan read beyond an import
An Import and check and a deep scan MUST first run a whole import (see IMPMAP-001), then read further into the same
stored session, walking the best list as the table says. A walk MUST read page by page from the first until a page
holds no card not already read in that walk, and MUST NOT read more than 400 pages. Every card they read MUST be
matched and turned into a candidate as IMPMAP-006 and IMPMAP-008 say, under the same "Record broken scores as your
best" as the import, and saved where BEST-002 ranks it above the record; a stage break they read MUST NOT be kept as a
play, and their candidates MUST NOT take judgments or times from the recent plays. What a check counts, which levels
it marks to be re-read and how many deep scans a player has are the score check's own rules (see CHECK-005, CHECK-008
to CHECK-010).

| Kind | Then reads |
|---|---|
| Import and check | its count (see CHECK-008), then one walk of the best list filtered to each level the count marks (see CHECK-011) |
| Deep scan | one walk of the whole best list, with no count (see CHECK-012) |

#### Scenario: a score the import's window missed
- **GIVEN** PlayerSix's dated best list holds a raised D25 score on page 9, pages 3 to 7 hold nothing new, and the D25 is not among their recent plays
- **WHEN** they run a deep scan
- **THEN** the deep scan reads page 9
- **AND** the raised D25 score becomes their record, dated as the card is

### Requirement: IMPMAP-017 When the official site does not answer
Each request an import sends to the official site MUST be tried up to four times, waiting between tries as a weekly
run does (see SWEEP-008), an error answer to a page request counting as a failure, and a cancelled import MUST NOT
retry. A request that still fails MUST end the import, keeping what its earlier steps wrote (see IMPMAP-001),
announcing what it saved (see BATCH-009) and telling the player as IMPHIST-002 says; a failure handing the session to
tools (see PGSESS-001), or reading the PUMBILITY page on a Phoenix 2 import (see IMPMAP-015), MUST NOT end it.

#### Scenario: one dropped connection
- **GIVEN** the official site drops PlayerSeven's first request for their recent plays and answers the second
- **WHEN** their import reads the recent plays
- **THEN** the import goes on with the recent plays the second answer lists

### Requirement: IMPMAP-018 A card that matches no chart is listed under Missing charts
Every card an official import, an Import and check or a deep scan reads from the best list, the recent plays or a
re-read that matches no chart (see IMPMAP-006) MUST be listed under Missing charts for the import's mix (see
SWEEP-020), by its title exactly as the card's markup spells it - not decoded, trimmed or mapped to a catalog name -
and its chart type and level as read (see IMPMAP-007). Listing a card MUST NOT end the import or show the player an
error.

#### Scenario: a chart the catalog does not hold yet
- **GIVEN** the catalog holds no Phoenix 2 D24 of "District 1"
- **WHEN** PlayerEight's Phoenix 2 import reads a District 1 D24 among their recent plays
- **THEN** Missing charts on `/Admin/OfficialLeaderboards` lists a Phoenix 2 D24 of "District 1"
- **AND** the import reads on and shows PlayerEight no error

#### Scenario: the title as the official site sent it
- **GIVEN** the catalog holds `나쵸 비치` as the Korean name of `Nacho Beach`, and Phoenix 2 holds no Nacho Beach D25
- **WHEN** PlayerNine's deep scan reads a best-list card for `나쵸 비치` D25
- **THEN** Missing charts lists a Phoenix 2 D25 of `나쵸 비치`, not of Nacho Beach
