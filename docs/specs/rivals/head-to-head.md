---
prefix: H2H
---
# You vs - comparing your scores with another player's on the charts you share

## Purpose

On another player's page a signed-in player sees You vs: their own records set against that player's on the mix in
view, chart by chart. Three tiles count the charts both of them hold and who is ahead on how many, a table lists those
charts with both results and the difference, and a switch adds the charts only one of them has played. The comparison
covers one Singles or Doubles folder at a time, or every chart either of them holds. The player page decides where
You vs appears and which folder it opens on (see PLAYER-012, PLAYER-013); who may see a player (see VISIBLE-002), what
a player's record on a chart holds (see BEST-001) and how a grade or plate is drawn (see THEME-011) have their own
specs.

## Requirements

### Requirement: H2H-001 You vs compares you with one other player you may see
You vs MUST compare the signed-in viewer with one other site player whom the viewer may see (see VISIBLE-002), on the
mix in view. For a visitor who is not signed in, for the viewer's own account, for an account that does not exist and
for a player the viewer may not see, there MUST be no comparison, and neither player's records MUST be read for one.

#### Scenario: a private stranger
- **GIVEN** PlayerTwo's profile is private, and PlayerOne shares no community with PlayerTwo and does not hold them as a rival
- **WHEN** a comparison of PlayerOne against PlayerTwo is asked for
- **THEN** there is no comparison
- **AND** neither player's records are read

#### Scenario: a private community member
- **GIVEN** PlayerTwo's profile is private, and PlayerOne shares the community Example Crew with them
- **WHEN** a comparison of PlayerOne against PlayerTwo is asked for
- **THEN** PlayerOne is compared with PlayerTwo

### Requirement: H2H-002 What counts as a result on a chart
A player MUST hold a result on a chart when their record on it on the mix in view is, as the table says, a result
that can be compared, by the mix's scoring model (see CATALOG-002); any other record MUST count as no result, never
as a loss.

| Mix | A result |
|---|---|
| Phoenix, Phoenix 2, Rise, Rise Arcade | a record that carries a score and is not broken |
| XX and every older mix | a record that is not broken, with its letter grade and its score when it has one |

#### Scenario: a break with no score
- **GIVEN** PlayerOne's Phoenix record on a D22 is a break with no score, and PlayerTwo's is a pass of 950,000
- **WHEN** PlayerOne compares themselves with PlayerTwo with Phoenix in view
- **THEN** the chart is one only PlayerTwo holds
- **AND** it counts toward neither `You ahead` nor `They ahead`

#### Scenario: a broken high score
- **GIVEN** PlayerOne's Phoenix record on an S21 is a broken 999,000, and PlayerTwo's is a pass of 800,000
- **WHEN** PlayerOne compares themselves with PlayerTwo with Phoenix in view
- **THEN** the chart is one only PlayerTwo holds

### Requirement: H2H-003 Which charts the comparison covers
The comparison MUST cover, as the table says, the charts at least one of the two players holds a result on, and a
chart neither of them holds a result on MUST NOT be a row. On XX and every older mix a folder MUST cover only the
charts of its first chart type: Single charts for Singles and Double charts for Doubles, leaving out Single
Performance, Double Performance and Half-Double charts.

| In view | The charts covered |
|---|---|
| `All Folders` | every chart on the mix that either player holds a result on, co-op charts included and ghost charts left out (see GHOST-002) |
| a Singles or Doubles folder | the mix's charts of that folder's type at that level that either player holds a result on |

#### Scenario: a folder narrows the comparison
- **GIVEN** PlayerOne and PlayerTwo both hold results on one S21 and one S22 on Phoenix
- **WHEN** PlayerOne picks the S21 folder
- **THEN** the comparison covers the S21 chart alone

### Requirement: H2H-004 Who is ahead on a chart
On a chart both players hold a result on, a player MUST be ahead as the table says, and when neither is ahead the
chart MUST count as shared but toward neither side.

| Mix | Ahead |
|---|---|
| Phoenix, Phoenix 2, Rise, Rise Arcade | the higher score; an equal score puts neither ahead |
| XX and every older mix | the higher score, a result with no score counting as 0; when the scores are equal, the higher letter grade; when both are equal, neither |

#### Scenario: two legacy grades and no numbers
- **GIVEN** PlayerOne's XX record on a D18 is a passing S with no score, and PlayerTwo's a passing A with no score
- **WHEN** PlayerOne compares themselves with PlayerTwo with XX in view
- **THEN** PlayerOne is ahead on that chart

#### Scenario: a typed number beats a missing one
- **GIVEN** PlayerOne's XX record on a D18 is a passing A with a score of 500,000, and PlayerTwo's a passing SSS with no score
- **WHEN** PlayerOne compares themselves with PlayerTwo with XX in view
- **THEN** PlayerOne is ahead on that chart

### Requirement: H2H-005 The header and the tiles
You vs MUST show a progress bar until the comparison is first read, and a folder change MUST keep the comparison in
view until the new one is read. It MUST then head itself "You" with the viewer's avatar, "vs", and the player's avatar
and name, followed by the tiles in the table's order, each a count of the charts in view; the last two MUST show only
while the unshared charts are shown (see H2H-007).

| Tile | Counts |
|---|---|
| `You ahead` | the shared charts the viewer is ahead on |
| `They ahead` | the shared charts the player is ahead on |
| `Shared` | the charts both hold a result on, the ones neither is ahead on included |
| `Only you` | the charts only the viewer holds a result on |
| `Only {name}`, the player's name | the charts only the player holds a result on |

#### Scenario: a tie is shared
- **GIVEN** PlayerOne and PlayerTwo hold three Phoenix 2 charts in the D22 folder: PlayerOne ahead on one, PlayerTwo on one, and the third an equal 990,000 each
- **WHEN** PlayerOne opens PlayerTwo's player page on that folder
- **THEN** the tiles read 1 `You ahead`, 1 `They ahead` and 3 `Shared`

### Requirement: H2H-006 The order the charts are listed in
The table MUST list, until a column is sorted, the shared charts first, the one the viewer trails by most at the top
and the one they lead by most at the bottom, then the charts only the player holds, highest score first, then the
charts only the viewer holds, highest score first. On XX and every older mix a missing score MUST order as 0 and the
letter grade MUST break an equal score in each of the three groups.

#### Scenario: deficit first, one-sided last
- **GIVEN** on Phoenix PlayerOne trails PlayerTwo by 50,000 on Redline, leads by 10,000 on Baroque Virus, PlayerTwo alone holds Meteo5cience (GADGET mix) and PlayerOne alone holds Ignis Fatuus
- **WHEN** PlayerOne shows the unshared charts
- **THEN** the table lists Redline, Baroque Virus, Meteo5cience (GADGET mix) and Ignis Fatuus, in that order

### Requirement: H2H-007 The switch that shows the unshared charts
When the charts in view include any that only one player holds a result on, You vs MUST offer a switch reading
"Show {n} unshared charts", n being the `Only you` and `Only {name}` counts together; when there are none it MUST NOT
offer the switch. The switch MUST be off each time the player page opens and MUST NOT be remembered. While it is off
the table MUST list only the shared charts; turning it on MUST add the unshared charts to the table and show the
`Only you` and `Only {name}` tiles, without reading the comparison again.

#### Scenario: off until asked
- **GIVEN** PlayerOne and PlayerTwo share one chart in the folder, and each holds one more alone
- **WHEN** PlayerOne opens PlayerTwo's player page
- **THEN** the table lists the one shared chart
- **AND** the switch reads "Show 2 unshared charts"

#### Scenario: nothing unshared
- **GIVEN** PlayerOne and PlayerTwo hold results on exactly the same charts in the folder
- **WHEN** PlayerOne opens PlayerTwo's player page
- **THEN** there is no switch

### Requirement: H2H-008 The table's columns
The table, headed `Shared charts` with "{n} charts" counting every row it lists, MUST show the columns below, 50 rows
to a page, and each column's header MUST sort the table by it. A side with no result MUST read "—", and a chart the
mix's catalog cannot name MUST read "Unknown chart". On a screen narrower than 600 pixels, or as tall as it is wide or
taller, the `Difference` column MUST NOT show, and at 760 pixels wide or narrower the song's name MUST NOT show.

| Column | Shows | Sorts by |
|---|---|---|
| `Chart` | the song's art, the chart's difficulty bubble and the song's name | the song's name |
| `You` | the viewer's result: on Phoenix, Phoenix 2, Rise and Rise Arcade the letter grade, plate and score; on XX and every older mix the letter grade | the viewer's score, no score lowest |
| the player's name | the player's result, drawn the same way | the player's score, no score lowest |
| `Difference` | the viewer's score less the player's, a whole number signed "+" when 0 or more and "−" below, blank unless both sides carry a score | the difference, blank lowest |

#### Scenario: the difference
- **GIVEN** PlayerOne's Phoenix 2 score on Redline is 981,204 and PlayerTwo's is 995,880
- **WHEN** PlayerOne opens PlayerTwo's player page on Redline's folder
- **THEN** Redline's `Difference` reads "−14,676"

### Requirement: H2H-009 Ahead is green, behind is red
You vs MUST color its numbers as the table says, in the green that marks a member of your communities on a board's
rows and the red that marks a rival (see VISIBLE-005); any other score MUST be muted, and an unshared chart's row and its two tiles MUST
be drawn muted.

| What | Green | Red |
|---|---|---|
| the tiles | `You ahead`'s count | `They ahead`'s count |
| a score, when both sides carry one | the viewer's, when it is higher than the player's | the player's, when it is higher than the viewer's |
| the `Difference`, when both sides carry a score | above 0 | 0 or below |

#### Scenario: behind on a chart
- **GIVEN** PlayerOne's Phoenix score on a D22 is 950,000 and PlayerTwo's is 970,000
- **WHEN** PlayerOne opens PlayerTwo's player page on the D22 folder
- **THEN** PlayerTwo's score and the `Difference` "−20,000" are red, and PlayerOne's score is muted

### Requirement: H2H-010 Nothing to compare yet
When the table would list no chart, You vs MUST say "Nothing to compare yet" and "Neither of you has scores on the
same charts yet." in its place, keeping the tiles and the folder picker.

#### Scenario: no shared chart
- **GIVEN** PlayerOne and PlayerTwo hold no result on the same chart in the D24 folder, and only PlayerTwo holds one there
- **WHEN** PlayerOne opens PlayerTwo's player page on that folder
- **THEN** You vs says "Nothing to compare yet"
- **AND** offers "Show 1 unshared charts"

### Requirement: H2H-011 Picking a folder
You vs MUST offer the mix's Singles and Doubles folders through a folder picker with no CoOp folder (see CATALOG-008,
CATALOG-009), and picking a folder or stepping to the next or previous one MUST compare the two players again on that
folder. While `All Folders` is in view the steps MUST NOT move, and once a folder is picked the comparison MUST stay
on a folder until the player page is opened again.

#### Scenario: stepping up a folder
- **GIVEN** PlayerOne's comparison with PlayerTwo is on the Phoenix 2 D22 folder
- **WHEN** PlayerOne steps to the next folder
- **THEN** the tiles and the table count the D23 folder

### Requirement: H2H-012 A chart opens from its cell
A chart's cell in the `Chart` column MUST answer a click, Enter or Space as one target, opening the chart (see
PLAYER-012); a chart the catalog cannot name MUST NOT open.

#### Scenario: by keyboard
- **GIVEN** PlayerOne's comparison lists Redline and the cell has focus
- **WHEN** PlayerOne presses Enter
- **THEN** Redline opens
