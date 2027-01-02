---
prefix: CHOOSE
---
# Choosing charts - the filter field and the level map

## Purpose

A player says which charts they want in one of two ways that write each other: in a field, as a filter such as
`level between S20-S22 and passed = false`, and on a map of all levels, where one stroke of a thumb says "S20 to S22".
This spec says what a player can count on from both, on every page that has them, and how a set of levels is said in a
line. What a filter can ask, what fits where in it and how many charts it finds is the language's, and the page brings
it along. What a page does with the charts is in that page's spec, the Chart Randomizer's (see RAND-020) or the chart
list's (see CHLIST-015), and what both parts look like and what can be set on them is on their pages in the storybook
(see STORY-002). One folder alone is picked with the folder picker, which is not described here.

## Requirements

### Requirement: CHOOSE-001 Every folder is a bar as tall as its charts
The level map MUST have a bar for every folder of its mix that has a chart, as tall as the folder has charts, filled
as far as the filters leave them, with the number that is left. Singles MUST grow up from the level numbers, Doubles
MUST hang down from them, and Co-op MUST stand beside them by its number of players. A row the mix doesn't have MUST
NOT be there, nor a level above its highest.

#### Scenario: Arcade songs alone
- **GIVEN** D21 has 137 charts on Phoenix 2, and 121 of them have an Arcade song
- **WHEN** the page's filter asks for Arcade songs alone
- **THEN** the bar of D21 is as tall as before, is filled to 121 of 137, and says 121

#### Scenario: a mix of its own
- **GIVEN** RISE has Singles and Half-Doubles, no Co-op, and nothing above level 28
- **WHEN** a page shows the map of RISE
- **THEN** it ends at 28 and has two rows, the lower one called Half-Doubles

### Requirement: CHOOSE-002 A stroke picks from where it began to where it is
A finger or a mouse that moves sideways over a row MUST light every folder from where it came down to where it is, in
place of what was lit in that row, and MUST leave the other rows as they are. What is lit, the number of charts and
the levels in words MUST follow it without the server, and the page MUST hear of it once, when it lifts. Held past the
last level in view, it MUST bring more levels along. A finger that moves up or down MUST scroll the page and pick
nothing, and a stroke that is broken off MUST change nothing.

#### Scenario: 20 to 22
- **GIVEN** S15 to S18 and D21 are lit
- **WHEN** a player strokes from S20 to S22 and lifts their finger
- **THEN** S20, S21, S22 and D21 are lit
- **AND** the page heard of it once

#### Scenario: only scrolling
- **GIVEN** a finger comes down on the bar of S20
- **WHEN** it moves up by 200 pixels
- **THEN** the page scrolls, and what was lit is still lit

#### Scenario: broken off
- **GIVEN** S15 to S18 are lit, and a stroke from S20 has come as far as S23
- **WHEN** the player presses Escape before they let go
- **THEN** S15 to S18 are lit again, and the page heard of nothing

### Requirement: CHOOSE-003 A press changes one thing, and something is always lit
A press on the map MUST do what the table says, at once. The last folder that is lit MUST stay lit.

| A press on | What it does |
|---|---|
| a bar | turns its folder on or off |
| a bar, with Shift held | lights everything from the bar pressed before to this one |
| a level's number | turns that level on in every row in use, or off where all of them have it |
| the name of a row that isn't in use | lights it at the levels of the others, and for Co-op at any number of players; where the page does without a level (see CHOOSE-004) and the others have none, the whole row |
| the name of a row in use | takes the row out |

#### Scenario: the same levels on both sides
- **GIVEN** S20 to S23 are lit and nothing else
- **WHEN** the player presses Doubles
- **THEN** D20 to D23 are lit as well

#### Scenario: the only one left
- **GIVEN** S20 is the only folder that is lit
- **WHEN** the player presses its bar
- **THEN** S20 is still lit

### Requirement: CHOOSE-004 Levels nobody chose make way
While the page only suggests levels, the first stroke or press on the map MUST take the place of all of them, in every
row. While the page asks for no level, every bar MUST be lit, or none where the page does without a level, as in the
filters of the chart list (see CHLIST-016), and after the first stroke or press only what it picked.

#### Scenario: a suggestion
- **GIVEN** a page suggests S15 to S18, and nobody has touched its map
- **WHEN** a player strokes from D20 to D21
- **THEN** D20 and D21 are lit, and no Single is

### Requirement: CHOOSE-005 What is lit out of sight is marked
Where the whole map has more levels than room, it MUST open on the ones that are lit. An arrow at each end MUST lead
on, and MUST have a mark while something is lit that way. Where Co-op has no room beside the levels, its name MUST
turn the map over to its bars, and Singles or Doubles MUST turn it back. The name of a row that is lit on the side
turned away MUST have a mark.

#### Scenario: Co-op on a phone
- **GIVEN** S20 to S22 are lit on a screen 390 pixels wide
- **WHEN** the player presses Co-op
- **THEN** the bars for 2 to 5 players stand in place of the levels, and nothing new is lit
- **AND** the name of Singles has a mark

### Requirement: CHOOSE-006 One row of bars where there is little room
Where a page has little room, the map MUST be one row of bars over the level numbers, for the rows in use alone and
without their numbers of charts. A stroke on it, the level numbers included, MUST pick as it does on the whole map,
and what it lights MUST stand over the thumb in words, with the number of charts. Where there is a desk's room, the
whole map MUST show.

#### Scenario: under a thumb
- **GIVEN** the row of bars on a phone shows Singles 12 to 21
- **WHEN** a player strokes from 16 to 18 and holds still
- **THEN** "S16 to S18" stands over the thumb, with the number of charts in them

### Requirement: CHOOSE-007 One card from each level, or odds
Where the page deals cards, the map MUST offer "1 each" and "Odds", one of them on at most, while 2 to 30 folders are
asked for, and not where all of them are lit because none is. "1 each" MUST put a 1 on every lit bar. "Odds" MUST make
each lit bar as tall as its share of the odds, MUST say the share, and MUST have a button for more and one for fewer
on it. One part fewer than one MUST turn the level off.

#### Scenario: a level that comes more often
- **GIVEN** S20, S21 and S22 are lit with the same odds
- **WHEN** the player presses more on S22 twice
- **THEN** S20 and S21 say 20%, and S22 says 60%

### Requirement: CHOOSE-008 Levels another group asks for are dashed
Where the page has several groups of charts, the folders that only another group asks for MUST have a dashed outline,
with that group's number of cards once, over the middle of them. They MUST take a stroke or a press like any other.

#### Scenario: two groups
- **GIVEN** a page takes 2 cards from D21 to D23 and 4 cards from S18 to S22
- **WHEN** the map shows the first group
- **THEN** D21 to D23 are lit, S18 to S22 are dashed, and one 4 stands over S20

### Requirement: CHOOSE-009 The map answers the keyboard
The bars MUST be one stop of the Tab key, on the first one that is lit, and MUST answer the keys in the table.

| Key | What it does |
|---|---|
| Left and Right | the folder beside it |
| Up and Down | the row above or below, at the nearest level |
| Home and End | the first and the last folder of the row |
| Space | a press on the bar |
| Shift with an arrow, Home or End | a stroke from where Shift was first held, which ends when Shift is let go |
| Escape | breaks the stroke off |

#### Scenario: a span without a mouse
- **GIVEN** S15 to S18 are lit, and the bar of S20 has the focus
- **WHEN** a player holds Shift, presses Right twice and lets go of Shift
- **THEN** S20, S21 and S22 are lit
- **AND** the page heard of it once

### Requirement: CHOOSE-010 A bar says what it holds and what was left out
A screen reader MUST hear of every bar its folder, how many charts are in it and whether it is lit. On a desk a mouse
that rests on a bar, and the focus on it, MUST show how many charts it holds, how many the filters left out and which
filters those are. On a phone nothing MUST open over the bars.

#### Scenario: sixteen charts are missing
- **GIVEN** D21 has 137 charts, and the filter "Arcade only" leaves 121 of them
- **WHEN** a mouse rests on its bar
- **THEN** a box says 121 charts, and that 16 of 137 are left out by "Arcade only"

### Requirement: CHOOSE-011 A set of levels is said as short as it can be
A set of levels in a line MUST show each stretch without a gap as its first and its last bubble with a line between
them, one that reaches the mix's highest level as its first bubble with a plus, and a whole row as its name. Of more
than four stretches it MUST show three and say how many more levels there are, and of no level it MUST say "any
level". A screen reader MUST hear the same in words, with every level in it.

#### Scenario: two stretches
- **GIVEN** the levels S18, S19 and S20, and every Double from D24 to Phoenix 2's highest
- **WHEN** they are said in a line
- **THEN** it shows S18, a line and S20, then D24 with a plus
- **AND** a screen reader hears "S18–S20 and D24+"

### Requirement: CHOOSE-012 A filter is text, in colors
A filter MUST be text in a field, with one color for each kind of word, and a level in the color of its side. A letter
MUST show as it is typed, before the server has seen it. What is still open at the end MUST be closed faintly behind
the last letter, and MUST NOT be called wrong for it. While nobody is in the field, a long filter MUST take three
lines at most.

#### Scenario: a quote that isn't closed yet
- **GIVEN** the field holds `song contains 'lo`
- **WHEN** the caret stands at its end
- **THEN** a faint quote stands behind it, and nothing is underlined

### Requirement: CHOOSE-013 A list says what fits at the caret
While somebody is in the field, a list MUST offer what fits at the caret, each row with what it means and, where a
press finishes something, with the number of charts there would be. A press on a row MUST write it at the caret and
MUST leave the rest of the filter as it is. The list MUST NOT cover the filter, the number of charts or what is wrong.
To a screen reader the field MUST be a text box with a list, and a row MUST be read with its number.

#### Scenario: a sign, then a level
- **GIVEN** the field holds `level ` and offers the signs
- **WHEN** a player presses `=` and then S20
- **THEN** the field holds `level = S20`
- **AND** the number of charts is the one that stood beside S20

### Requirement: CHOOSE-014 Enter takes the row that is lit, or runs the filter
Enter and Tab MUST take the row that is lit, and the arrow keys MUST light another. With none lit, Enter MUST run the
filter, as the field's button does: the list closes, the filter is written the way it is kept, and the page gets it. A
filter that isn't finished MUST NOT run, and the caret MUST go to where it goes on.

#### Scenario: nothing is lit
- **GIVEN** the field holds `level = S20`, the list is open and no row is lit
- **WHEN** the player presses Enter
- **THEN** the list closes, and the page gets `level = S20`

#### Scenario: half a condition
- **GIVEN** the field on a phone holds `level = S20 and passed `, and no row is lit
- **WHEN** the player presses the button at its foot
- **THEN** the field stays open, with the caret behind `passed` and a list of what comes next
- **AND** the page has got no new filter

### Requirement: CHOOSE-015 A quick hand never outruns the answers
Enter, Tab and a press on a button MUST count every letter that was typed before them, however late the server
answers, also a digit at the end. An answer to a text that isn't there any more MUST NOT show and MUST NOT write
anything.

#### Scenario: typed without a pause
- **GIVEN** a server that answers after 300 milliseconds
- **WHEN** a player types `bpm >= 180` and presses Enter at once
- **THEN** the filter that runs is `bpm >= 180`, and not `bpm >= 18`

### Requirement: CHOOSE-016 The list stands still while it is about the same
While the list is about the same thing, its rows MUST keep their places and it MUST stay where it was scrolled to,
also when a press has changed the numbers. In a list that takes several values a press MUST tick a row or take its
tick away, and the list MUST stay open.

#### Scenario: two skills
- **GIVEN** the field holds `skill in (`, and the list offers the skills
- **WHEN** a player presses Twists and then Runs
- **THEN** both are ticked where they stood, and the list is still open
- **AND** the numbers beside the others are new

### Requirement: CHOOSE-017 The field puts right what is finished
Once a space, a comma, a sign or a bracket ends something that can mean only one thing, the field MUST write it the
way it is kept. It MUST NOT do so in the middle of a word or after a step back, and MUST NOT touch what stands behind
the caret or what was typed since.

#### Scenario: levels the way players write them
- **GIVEN** the field is empty
- **WHEN** a player types `s20-22` and a space
- **THEN** the field holds `level between S20-S22` and the space

#### Scenario: somebody who types on
- **GIVEN** a server that answers after 300 milliseconds
- **WHEN** a player types `s20-22 and pas` without a pause
- **THEN** all of these letters are in the field, in this order

### Requirement: CHOOSE-018 One step back takes back one thing
The arrow for one step back and Ctrl+Z MUST take back one thing at a time: a row that was taken, what the field wrote
by itself, or what was typed. After a press that mended the filter or took something out of it, the field MUST say
what it did and offer to take it back.

#### Scenario: back from what the field wrote
- **GIVEN** a player typed `s20-22` and a space, and the field wrote `level between S20-S22`
- **WHEN** they take one step back
- **THEN** the field holds `s20-22` as they typed it, and doesn't write it anew

### Requirement: CHOOSE-019 What is wrong waits, and comes with what mends it
What is wrong MUST be said under the field, one thing at a time, with its letters underlined and with the presses that
mend it. While somebody writes, it MUST wait until they pause; on Enter, and once they have left the field, it MUST
show at once. The letters MUST stay as they were typed. While something isn't finished the number of charts MUST be
dimmed, because it counts only what is.

#### Scenario: a word that isn't there
- **GIVEN** a player has typed `level = S20 and mkae = 5` and leaves the field
- **WHEN** the field says that there is no `mkae`
- **THEN** `mkae` is underlined, the number is dimmed, and a button offers to take the condition out
- **AND** the text is as it was typed

### Requirement: CHOOSE-020 A press on a word changes that word
A press on a word MUST show what else can stand in its place, with the pieces of its condition as buttons and one that
takes the condition out. A press beside the words MUST show what can come next. The press that opens the field on a
phone MUST count as one beside the words, wherever it lands.

#### Scenario: S20 becomes S21
- **GIVEN** a player is in the field, and it holds `level = S20 and passed = false`
- **WHEN** they press `S20` in it and then S21 in the list
- **THEN** it holds `level = S21 and passed = false`

### Requirement: CHOOSE-021 Under a thumb the field lies over the page
On a phone, and on any touch screen held upright, the first press on the filter MUST lay the field over the page with
the keyboard up: the filter on top, then the number of charts and the filter in words, the level map as one row of
bars where the page has one, the list, and at the foot Close, one step back and the button. None of it MUST lie behind
the keyboard. For half a second after it came up, only the filter itself MUST take a press.

#### Scenario: a double press
- **GIVEN** a player presses the filter on a phone twice, a third of a second apart
- **WHEN** the second press lands on the button at the foot of what has just come up
- **THEN** the field is still open, and nothing was picked

### Requirement: CHOOSE-022 Whoever leaves takes along what is finished
Close, Back and Escape MUST lead from the field that lies over the page back to the page, and Back MUST NOT leave it.
What is finished of the filter MUST count, and an end that isn't finished MUST go, so that nothing half written is in
the way. A mistake further up MUST stay, and the field MUST say what it is. On a desk Escape MUST close the list
alone, and what was typed MUST stay.

#### Scenario: in the middle of a condition
- **GIVEN** the field lies over the page and holds `level = S20 and passed`
- **WHEN** the player presses the phone's Back
- **THEN** they are on the page, and the filter reads `level = S20`

### Requirement: CHOOSE-023 The list of all fields adds to a filter
"All fields" MUST open every field there is to ask about, in groups, with a search over them. A press on one MUST open
it in place, with what it holds, how many charts have it, and the signs and values to begin with. A press on one of
these MUST add it to the filter and MUST NOT replace what is there. The arrow back, Escape and Back MUST lead to the
list it was opened from.

#### Scenario: one more condition
- **GIVEN** the field holds `level = S20`, and the list of all fields is open at `bpm`
- **WHEN** a player presses `>=` there
- **THEN** the field holds `level = S20 and bpm >= `, and the list offers speeds

### Requirement: CHOOSE-024 Looking at a row shows what it would leave
While a mouse rests on a row, or the arrow keys have lit it, a level map beside the field MUST show what the filter
would leave with that row, and its number MUST be marked as only looked at. Afterwards both MUST be as they were.

#### Scenario: Twists, before they are taken
- **GIVEN** the field holds `level between S20-S22 and skill = `, and the map says 449 charts
- **WHEN** a mouse rests on Twists, which would leave 104
- **THEN** the map says 104, marked, and its bars are filled that far
- **AND** it says 449 again once the mouse has left the list

### Requirement: CHOOSE-025 A fold or a lost line takes nothing away
When a phone is folded, unfolded or turned, or a window changes its size, the filter, the caret, the open list and its
ticks MUST stay. While the connection is down the field MUST go on taking letters and the list MUST take no press, and
once it is back the list MUST fit what stands there (see LIB-014).

#### Scenario: unfolded with the list open
- **GIVEN** the field lies over the page on a phone's outer screen, with two of its skills ticked
- **WHEN** the phone is unfolded
- **THEN** the field, the list and both ticks are still there
