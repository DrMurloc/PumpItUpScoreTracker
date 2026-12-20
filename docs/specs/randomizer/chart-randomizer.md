---
prefix: RAND
claims:
  routes: [/ChartRandomizer]
---
# Chart Randomizer - draw charts, then protect and veto them

## Purpose

`/ChartRandomizer` draws a set of numbered chart cards for a set, a draft or a practice session. Anyone can draw
without signing in; a signed-in player keeps one draw on their account, with a spectate link and the settings they
last drew with. Each card can be protected or vetoed in place, vetoed cards cleared away, and charts added by hand.
How the settings pick charts (see DRAWSET-001), the saved settings library (see PRESET-001), the live draw a spectate
link opens (see SPECTATE-001) and a tournament's matches (see TDRAW-001) each have their own spec; this one covers the
draw on the page, its cards, what a player keeps and which of the page's words are translated (the rule itself is
LANG-011's).

## Requirements

### Requirement: RAND-001 Anyone may draw, and a visitor's draw lives on the page
`/ChartRandomizer` MUST open for anyone, signed in or not. A visitor who is not signed in MUST see "Log in to keep
your settings and draws — this draw only lives on this page." and MUST be able to draw and use every card action in
this spec, but their draw MUST be kept on the open page alone: it MUST be gone when the page is reloaded, and it MUST
NOT have a spectate link.

#### Scenario: a visitor reloads
- **GIVEN** a visitor who is not signed in has drawn seven cards and vetoed two
- **WHEN** they reload `/ChartRandomizer`
- **THEN** the page says "No draw yet"
- **AND** the copy menu is unavailable

### Requirement: RAND-002 A draw keeps the mix it was drawn on
Randomize MUST draw from the settings panel's Mix (see DRAWSET-002), never from the mix in view, and a draw's cards MUST
show on the mix it was drawn on: a signed-in player's kept draw (see RAND-004) MUST come back on its own mix, whatever
the mix in view or the panel's Mix when the page opens again.

#### Scenario: a player drawing on another mix
- **GIVEN** PlayerOne's settings panel is on XX, and their mix in view is Phoenix 2
- **WHEN** they press Randomize
- **THEN** the cards are XX charts
- **AND** the mix pill still reads "Phoenix 2"

### Requirement: RAND-003 Randomize draws a fresh set of numbered cards
Randomize MUST draw charts from the current settings (see DRAWSET-001) and MUST replace the cards with the drawn charts,
numbered from 1 in the order the draw lays them out (see DRAWSET-013, DRAWSET-017), none of them protected or vetoed.
When the draw holds fewer cards than Cards per draw (see DRAWSET-013), the page MUST say "Only {0} charts match your
filters" with the number drawn; when it holds none, the cards MUST stay as they were and the page MUST say "No charts
match your filters — open Settings and widen the range". With no cards yet, a player's own randomizer MUST say "No draw
yet" and "Set your level range in the settings, then hit Randomize." beside a Randomize button.

#### Scenario: settings that reach nothing
- **GIVEN** PlayerTwo's draw holds six cards, and their settings now reach no chart
- **WHEN** they press Randomize
- **THEN** the page says "No charts match your filters — open Settings and widen the range"
- **AND** the six cards stay, with their numbers and marks

#### Scenario: a short pool
- **GIVEN** PlayerThree asks for 7 cards from settings that reach 4 charts, with repeats off
- **WHEN** they press Randomize
- **THEN** the draw holds the 4 charts, numbered 1 to 4
- **AND** the page says "Only 4 charts match your filters"

### Requirement: RAND-004 A signed-in player keeps one draw
A signed-in player MUST hold at most one draw of their own, and it MUST be kept as the table says.

| What happens | The player's draw |
|---|---|
| they press Randomize | the new cards replace the old ones in the same draw, on the mix just drawn from, and its spectate link stays the same (see SPECTATE-001) |
| they protect, veto, undo, clear vetoed or add a chart | the change is kept at once |
| they open `/ChartRandomizer` again, on any device signed in to the account | the draw comes back with its cards, numbers and marks |
| a card's chart is no longer in the draw's mix | that card is not shown |

#### Scenario: the draw follows the player to another device
- **GIVEN** PlayerFour drew five cards on their phone and protected card 2
- **WHEN** they open `/ChartRandomizer` on their laptop, signed in to the same account
- **THEN** the same five cards show, in the same order
- **AND** card 2 is marked "Held"

#### Scenario: a redraw keeps the spectate link
- **GIVEN** PlayerFour has copied their draw's spectate link
- **WHEN** they press Randomize again
- **THEN** the draw holds new cards
- **AND** "Copy spectate link" copies the same link as before

### Requirement: RAND-005 A signed-in player's settings are remembered when they draw
Each time a signed-in player presses Randomize, or a match's Redraw in Full screen or in Manage tournament (see
TDRAW-009), the randomizer MUST remember its current settings and the panel's Mix on their account
(`ChartRandomizer__Config`, kept as ACCOUNT-014 says), whatever the draw then finds, as DRAWSET-003 says they travel,
and `/ChartRandomizer` MUST open with them from the next page load, a tournament's page included. Settings changed
without drawing, and a preset New match draws from, MUST NOT be remembered; a change to the mix in view MUST NOT change
the remembered mix; remembered settings that cannot be read MUST leave the page on its default settings (see
DRAWSET-004); and a visitor who is not signed in MUST NOT have settings remembered.

#### Scenario: an edit that was never drawn
- **GIVEN** PlayerFive last drew with singles 18 to 20, then moved the range to 21 to 23 without drawing
- **WHEN** they reload `/ChartRandomizer`
- **THEN** the settings read singles 18 to 20

### Requirement: RAND-006 Cards keep their number and place when marked
Every card MUST show its difficulty, its song name and its number in the draw, and in Comfortable and Compact its
jacket too. A card MUST be in one of the three states in the table, and protecting, vetoing or undoing a card MUST
NOT move any card or change any number.

| State | A Comfortable or Compact card | A Table row |
|---|---|---|
| none | the plain card | the plain row |
| protected | a border and glow in the mix's color, and "Held" on the card | the song name in the mix's color, and "Held" |
| vetoed | a red border, the jacket greyed, the song name struck through, and "Vetoed" on the card | the song name struck through, and "Vetoed" |

#### Scenario: vetoing the third card
- **GIVEN** a draw of five cards, none marked
- **WHEN** PlayerSix vetoes card 3
- **THEN** card 3 stays third, numbered 3, and reads "Vetoed"
- **AND** cards 4 and 5 keep their numbers

### Requirement: RAND-007 Each density marks cards its own way
The page MUST offer the three densities Comfortable, Compact and Table, Compact by default, and MUST mark cards as
the table says, Details opening the chart details dialog (see DETAILS-001, DETAILS-002). A signed-in player's density
MUST be remembered for the page (`Density__ChartRandomizer`); a visitor's MUST NOT be.

| Density | How a card is marked |
|---|---|
| Comfortable | an unmarked card offers Protect and Veto, a marked one Undo, and every card Details |
| Compact | tapping a card applies the action picked under "Tap a card to" - Protect, picked when the page opens, or Veto; tapping a card already marked with that action undoes it, and tapping a card marked the other way switches it |
| Table | one row per card with its number, difficulty, song name and "Held" or "Vetoed"; an unmarked row offers Details, Protect and Veto, a marked one Details and Undo |

#### Scenario: tapping in Compact
- **GIVEN** PlayerSeven is in Compact with "Tap a card to" on Veto, and card 4 is protected
- **WHEN** they tap card 4
- **THEN** card 4 reads "Vetoed"

#### Scenario: undoing in Compact
- **GIVEN** PlayerSeven is in Compact with "Tap a card to" on Protect, and card 2 is protected
- **WHEN** they tap card 2
- **THEN** card 2 is no longer marked

### Requirement: RAND-008 Clear vetoed removes the vetoed cards and renumbers the rest
While at least one card is vetoed, the page MUST offer "Clear vetoed" with the number of vetoed cards beside it.
Clear vetoed MUST remove every vetoed card and renumber the remaining cards from 1, keeping their order and their
marks.

#### Scenario: clearing two vetoes
- **GIVEN** a draw of five cards with cards 2 and 4 vetoed and card 5 protected
- **WHEN** PlayerEight presses "Clear vetoed (2)"
- **THEN** three cards remain, numbered 1 to 3: the old cards 1, 3 and 5
- **AND** card 3 is still "Held"

### Requirement: RAND-009 Add Chart puts a chart at the end of the draw
In Comfortable and Compact the cards MUST end with an Add Chart tile, which MUST open "Add a chart to the draw" with a
chart search over the settings panel's Mix (see DRAWSET-002), the way every chart picker searches (see SEARCH-006).
The picked chart MUST join the draw as its last card, numbered one past the highest number, unmarked, and the page MUST
say "{0} added to the draw" with the song's name. A chart already in the draw MUST be added again as a card of its own.

#### Scenario: adding a chart by hand
- **GIVEN** a draw of four cards numbered 1 to 4
- **WHEN** PlayerNine adds Gargoyle S19 from the Add Chart tile
- **THEN** Gargoyle S19 is card 5, unmarked
- **AND** the page says "Gargoyle added to the draw"

### Requirement: RAND-010 The copy menu copies the results and the spectate link
The copy menu MUST offer the items in the table, and MUST be unavailable while the page has no cards and no spectate
link.

| Item | When it is offered | What it copies |
|---|---|---|
| Copy draw results | while the draw has cards | one line per card in card order, the song name then its difficulty, a vetoed card's line wrapped in `~~`; then "Results copied to clipboard" |
| Copy spectate link | while the draw is kept: a signed-in player's own draw (see RAND-004) or a tournament's match | the draw's spectate link (see SPECTATE-001); then "Spectate link copied — it stays the same across redraws" |

#### Scenario: copying a draft's results
- **GIVEN** a draw of Gargoyle S19, then Nxde D22 vetoed
- **WHEN** PlayerTen picks "Copy draw results"
- **THEN** the clipboard holds "Gargoyle S19" and then "~~Nxde D22~~" on the next line

### Requirement: RAND-011 The Draw settings strip names what the settings ask for
Below the cards, the page MUST show "Draw settings" followed by one chip for each entry in the table that applies to
the current settings, in the table's order.

| Chip | When it shows |
|---|---|
| the mix's name | always |
| `S<lowest>–<highest>` | some singles level is on |
| `D<lowest>–<highest>` | some doubles level is on |
| `Co-Op ×<counts>` | some co-op player count is on |
| "No <song types>" | some, but not all, song types are off |
| "{0} cards" | always, with Cards per draw |
| "Repeats" | repeats are allowed |
| "Not Passed" or "Passed" | the pass filter is set |
| the letter grades, joined by `/` | a letter grade filter is set |

#### Scenario: a doubles practice set
- **GIVEN** PlayerEleven's settings are Phoenix 2, doubles 21 to 23, 5 cards, nothing else set
- **WHEN** they open `/ChartRandomizer`
- **THEN** the Draw settings strip reads "Phoenix 2", "D21–23" and "5 cards"

### Requirement: RAND-012 Only a tournament's staff and the maintainer change a match's cards
Protecting, vetoing, undoing, clearing vetoed cards and adding a chart on a tournament's match MUST be done only by
someone holding a role on that tournament - the Head TO, a TO or an Assistant - or by the maintainer, and MUST be
refused for anyone else. Who holds those roles is the tournaments' own rule (see TOURN-001), as is how a Head TO
brings helpers in with invite links (see TOURN-005).

| Who | Protect, veto, undo, clear vetoed, add a chart on a match |
|---|---|
| the Head TO, a TO or an Assistant of the tournament | yes |
| the maintainer | yes |
| anyone else | no |

#### Scenario: an Assistant runs the draft
- **GIVEN** PlayerTwelve is an Assistant on the tournament "Example Cup", whose match "Round 1" holds six cards
- **WHEN** PlayerTwelve vetoes card 2 of "Round 1"
- **THEN** card 2 of "Round 1" reads "Vetoed"

#### Scenario: a helper whose role was taken away
- **GIVEN** PlayerFifteen's Assistant role on "Example Cup" was removed while their phone had "Round 1" open
- **WHEN** PlayerFifteen vetoes card 2 of "Round 1" on that phone
- **THEN** card 2 of "Round 1" stays unmarked for everyone else watching the match

### Requirement: RAND-013 Run as tournament makes a tournament from the page
A signed-in player MUST be offered "Run as tournament" on their own randomizer, which takes a Tournament name and
Create, Create staying off while the name is blank. Create MUST make the tournament as TOURN-002 says, with the player
its Head TO, and MUST open `/ChartRandomizer?tournament=` with that tournament's id (see TDRAW-001). A visitor who is
not signed in MUST NOT be offered it.

#### Scenario: starting a small bracket
- **GIVEN** PlayerThirteen holds no tournament role
- **WHEN** they press "Run as tournament", enter "Example Weekly", and press Create
- **THEN** the randomizer opens for "Example Weekly", its header reading "Example Weekly"
- **AND** PlayerThirteen is its Head TO

### Requirement: RAND-014 The account purge takes a player's draw and leaves the tournaments' matches
When a player's account is purged, their draw and all its cards MUST be deleted with the rest of their randomizer
data (see PURGE-004), and the matches of a tournament they ran MUST NOT be deleted.

#### Scenario: a purged organizer
- **GIVEN** PlayerFourteen has a draw of their own and is Head TO of "Example Cup", which has two matches
- **WHEN** PlayerFourteen's account is purged
- **THEN** PlayerFourteen's draw is gone
- **AND** "Example Cup" still has both matches

### Requirement: RAND-015 Most of the Chart Randomizer reads in English in every locale
Every word the Chart Randomizer writes - on the page, in Full screen, in its settings drawer and settings panel and in
Manage tournament's Match and Settings sections - MUST read in English in every locale (see LANG-011), every message,
label, chip and hint the randomizer specs quote included, except the words in the table, which MUST read in the page's
language (see LANG-002). Song, chart, mix, tournament and match names MUST read as written.

| Where | Read in the page's language |
|---|---|
| the page | the title Chart Randomizer, "Tournament" for a tournament it cannot name, Comfortable, Compact, Table, Copy, Details, Undo, Run as tournament's Create, and Full screen's LIVE |
| the settings drawer | Tournament Settings, Save, Delete, Reset and Done |
| the settings panel | Mix, Singles, Doubles, Co-Op, the song types Arcade and Remix, the CoOp of a co-op weight row, Chart Type, Level, Add, Remove, Any, Passed, and the Channels and Added in rows (see CHANNEL-014, VERSION-008) |
| Manage tournament | Settings, Rename and Done |
| the Draw settings strip and a preset's summary | Passed |

#### Scenario: a Spanish reader opens the settings
- **GIVEN** a visitor who reads the site in Español (España) has `/ChartRandomizer` open
- **WHEN** they open its settings drawer
- **THEN** the Reset button reads "Restablecer"
- **AND** the panel's count row reads "Cards per draw"

### Requirement: RAND-016 On a phone the page docks its actions
Below 960 pixels wide, `/ChartRandomizer` MUST dock its actions in the bar above the bottom nav (see NAV-016), as the
table says. Its Copy menu MUST offer "Copy draw results", off while the draw holds no card, "Copy spectate link" once
the draw has a spectate link (see SPECTATE-001), and "Push to Discord" where the draw can be pushed (see TDRAW-014).

| The page | The bar holds |
|---|---|
| a draw in Full screen (see TDRAW-013) | "Clear vetoed ({n})", off while no card is vetoed, and "Redraw"; each reads "Tap again" at the first press and acts at the second |
| a tournament's draw, for its staff | "Manage tournament" (see TDRAW-007), "New match" and the Copy menu |
| a tournament's draw, for anyone else | the Copy menu |
| any other draw | "Edit settings", "Randomize" and the Copy menu |

#### Scenario: a draw on a phone
- **GIVEN** a visitor has `/ChartRandomizer` open on a screen 390 pixels wide, on no tournament
- **WHEN** the page opens
- **THEN** the bar above the bottom nav holds "Edit settings", "Randomize" and the Copy menu

#### Scenario: redrawing in Full screen
- **GIVEN** a tournament's staff member has its draw in Full screen, 390 pixels wide
- **WHEN** they press "Redraw" once
- **THEN** it reads "Tap again" and nothing is drawn yet
