---
prefix: SPECTATE
claims:
  routes: [/Randomizer/Live/{Slug:guid}]
---
# Live Draw - following a draw from its spectate link

## Purpose

A draw the Chart Randomizer keeps has a spectate link: a signed-in player's own draw (see RAND-004) and each match a
tournament's staff draw (see TDRAW-004); a visitor who is not signed in draws on the page alone and gets none (see
RAND-001). The link opens `/Randomizer/Live/{Slug:guid}`, a read-only page that anyone holding the link can open
without signing in, so a venue screen, a stream or the players waiting their turn can watch the cards as staff draw,
protect and veto them. Each change shows on the page as it happens, and a tournament's matches appear as tabs.
Drawing, protecting and vetoing are the Chart Randomizer's own (see RAND-003, RAND-006), copying the link is its copy
menu's (see RAND-010), and the Push to Discord card that carries the link is the tournament draws spec's (see
TDRAW-015).

## Requirements

### Requirement: SPECTATE-001 A draw's spectate link
A draw's spectate link MUST be `/Randomizer/Live/<the draw's link id>`, the id fixed when the draw is first made and
never changed after, so the same link MUST follow the draw through every change in the table.

| The draw | Its spectate link |
|---|---|
| A player's own draw | one link for the player's one draw: every new draw they make, on any mix, replaces the cards under the same link |
| A tournament match | one link per match, made when the match is created; a redraw, a card change, `Clear vetoed`, an added chart and a rename all keep it |
| A deleted tournament match | its link no longer finds a draw (see SPECTATE-008) |
| A player's own draw when their account is purged | deleted with the account (see RAND-014), so its link no longer finds a draw |

#### Scenario: a redraw keeps the link
- **GIVEN** a tournament's staff copied the spectate link of the match "Round 1" and posted it
- **WHEN** they redraw Round 1's cards
- **THEN** the posted link still opens Round 1, showing the new cards

#### Scenario: a player's next draw
- **GIVEN** PlayerOne shared the spectate link of their own draw, which holds six Phoenix 2 charts
- **WHEN** they draw again on Phoenix
- **THEN** the same link shows the new Phoenix cards

### Requirement: SPECTATE-002 Anyone with the link watches, and nobody changes the draw from it
The page MUST open for anyone holding the link, signed in or not, and MUST NOT offer any way to change the draw: no
protect, veto, undo, redraw, add or delete.

#### Scenario: a visitor who is not signed in
- **GIVEN** a visitor who is not signed in has the spectate link of a match
- **WHEN** they open it
- **THEN** they see the match's cards
- **AND** the page has no control that changes a card

### Requirement: SPECTATE-003 The page's header
The page MUST open with a heading, a `LIVE` badge beside it and a count line under it, and MUST show the legend
`Held` and `Vetoed` at the end of the count line, its `<N>` counting the cards the page shows (see SPECTATE-004).

| Part | What it reads |
|---|---|
| Heading, a tournament match | the tournament's name, or `Live Draw` when the tournament's name cannot be read |
| Heading, a player's own draw | `Live Draw` |
| Count line, a tournament match | the match's name · the draw's mix · `<N> cards` |
| Count line, a player's own draw | the draw's mix · `<N> cards` |

#### Scenario: a match's header
- **GIVEN** the tournament "Example Cup" has a match "Grand Final" holding five Phoenix 2 cards
- **WHEN** a visitor opens Grand Final's spectate link
- **THEN** the heading reads "Example Cup" with the `LIVE` badge beside it
- **AND** the count line reads "Grand Final · Phoenix 2 · 5 cards"

### Requirement: SPECTATE-004 The cards, in draw order, with their state in place
The page MUST show the draw's cards as compact tiles in draw order, each with its song's jacket, its draw number, its
difficulty bubble and its song's name, a held card wearing the `Held` chip and a vetoed card the `Vetoed` chip in its
own place; a card whose chart is not in the draw's mix MUST be left out. Each tile's tooltip MUST read the song's name
and the chart's difficulty, followed by " — Held" or " — Vetoed" for a card in that state.

| Case | What the page shows |
|---|---|
| The draw is still loading | six empty placeholder tiles |
| The draw holds no cards | "No cards drawn yet — hang tight." |

#### Scenario: a veto stays in place
- **GIVEN** a match's cards are numbered 1 to 5 and card 4 has been vetoed
- **WHEN** a visitor opens the match's spectate link
- **THEN** card 4 is still fourth, wearing the `Vetoed` chip
- **AND** cards 1, 2, 3 and 5 show no chip

### Requirement: SPECTATE-005 A card opens the chart details dialog
Tapping a card MUST open the chart details dialog on that card's chart (see DETAILS-001), shown on the chart's own mix
(see DETAILS-002).

#### Scenario: a spectator looks up a chart
- **GIVEN** a match's card 2 is District 1 D21
- **WHEN** a visitor taps card 2
- **THEN** the chart details dialog opens on District 1 D21

### Requirement: SPECTATE-006 Every change to the draw shows as it happens
Each change in the table MUST show on an open page without the spectator reloading it.

| A change to the draw being watched | What the page shows next |
|---|---|
| A new draw on a player's own draw, or a redraw of a match | the new cards |
| A card protected, vetoed or set back | the card's new state, in its place |
| `Clear vetoed` | the vetoed cards gone and the rest renumbered |
| A chart added | the new card, numbered last |
| A match renamed | the new name in the count line and its tab |
| The match deleted | SPECTATE-008 |

#### Scenario: staff veto a card
- **GIVEN** a visitor has the spectate page of the match "Round 2" open
- **WHEN** a staff member vetoes card 3 on the randomizer
- **THEN** card 3 wears the `Vetoed` chip on the visitor's page without a reload

### Requirement: SPECTATE-007 A tournament's matches are tabs
When the match's tournament has more than one match, the page MUST show a tab for each, named for its match, most
recently changed first (a rename does not count as a change), the match on view filled in; picking another tab MUST
open that match's spectate link. The tabs MUST be refreshed whenever the match on view or another match listed in them
changes, and a match created after the page loaded MUST NOT appear in them until then or until the page is reloaded.
A tournament with one match, and a player's own draw, MUST show no tabs.

#### Scenario: following another match
- **GIVEN** the tournament "Example Cup" has the matches "Round 1" and "Round 2", and a visitor is watching Round 1
- **WHEN** they pick the `Round 2` tab
- **THEN** the page shows Round 2's cards under Round 2's spectate link
- **AND** the `Round 2` tab is the filled one

#### Scenario: a match created while the page is open
- **GIVEN** a visitor is watching Round 1 of a tournament whose only other match is Round 2
- **WHEN** staff create the match "Round 3"
- **THEN** the tabs still read Round 1 and Round 2

### Requirement: SPECTATE-008 A link that finds no draw
A link whose draw does not exist MUST show "This draw doesn't exist" and "Check the link, or ask whoever shared it for
a fresh one." on the page itself rather than the 404 page; but a spectator watching a match when it is deleted MUST be
moved to the spectate link of the most recently changed of the tournament's other matches, and shown that message only
when there is none.

#### Scenario: the match on view is deleted
- **GIVEN** a visitor is watching Round 1 of a tournament whose other matches are Round 2, changed last, and Round 3
- **WHEN** an organizer deletes Round 1
- **THEN** the visitor's page moves to Round 2's spectate link and shows its cards

#### Scenario: an old link
- **GIVEN** the match a link pointed at was deleted last week
- **WHEN** a visitor opens the link
- **THEN** the page shows "This draw doesn't exist"

### Requirement: SPECTATE-009 The page's words are in English in every language
The `LIVE` badge MUST read in the reader's language (see LANG-002), and every other word the page writes - `Live
Draw`, `<N> cards`, `Held`, `Vetoed`, the tooltips' state and the empty and missing-draw messages - MUST read in
English in every locale (see LANG-011); tournament, match, song and mix names MUST read as written.

#### Scenario: a Spanish reader
- **GIVEN** a visitor reads the site in Spanish, and a match holds five cards
- **WHEN** they open the match's spectate link
- **THEN** the badge reads "EN VIVO"
- **AND** the count line ends "5 cards"
