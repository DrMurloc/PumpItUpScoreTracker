---
prefix: SPECTATE
claims:
  routes: [/Randomizer/Live/{Slug:guid}]
---
# Live Draw - following somebody's draw from its spectate link

## Purpose

The draw a signed-in player keeps on the Chart Randomizer (see RAND-004) has a spectate link; a visitor who is not
signed in draws on the page alone and gets none (see RAND-001). The link opens `/Randomizer/Live/{Slug:guid}`, a
read-only page that anyone holding the link can open without signing in, so a venue screen, a stream or the players
waiting their turn can watch the cards as they are drawn, protected and vetoed. Each change shows on the page as it
happens. Drawing, protecting and vetoing are the Chart Randomizer's own (see RAND-022, RAND-030), and copying the link
is its menu's (see RAND-028). A tournament's matches are watched on the tournament's own page (see TDRAW-017); this
page only leads there.

## Requirements

### Requirement: SPECTATE-001 A draw's spectate link
The spectate link of a player's draw MUST be `/Randomizer/Live/<the draw's link id>`, the id fixed when the draw is
first made and never changed after, so the same link MUST follow the draw through every change in the table.

| What happens | The spectate link |
|---|---|
| Every new draw the player makes, on any mix, and every change to its cards | the same link, with the cards as they lie now |
| A match over it, started or ended | the same link |
| The player's account is purged | the draw is deleted with it (see RAND-014), so its link no longer finds one |

#### Scenario: a player's next draw
- **GIVEN** PlayerOne shared the spectate link of their own draw, which holds six Phoenix 2 charts
- **WHEN** they draw again on Phoenix
- **THEN** the same link shows the new Phoenix cards

### Requirement: SPECTATE-002 Anyone with the link watches, and nobody changes the draw from it
The page MUST open for anyone holding the link, signed in or not, and MUST NOT offer any way to change the draw: no
protect, veto, undo, draw, swap, add or delete.

#### Scenario: a visitor who is not signed in
- **GIVEN** a visitor who is not signed in has the spectate link of PlayerOne's draw
- **WHEN** they open it
- **THEN** they see the draw's cards
- **AND** the page has no control that changes a card

### Requirement: SPECTATE-003 The page's header
The page MUST open with a heading, a `LIVE` badge beside it, a count line under it whose `<N>` counts the cards the
page shows (see SPECTATE-004), and who is playing where somebody has said so.

| Part | What it reads |
|---|---|
| Heading | the name of the draw's match (see RAND-030), or `Live Draw` when there is no match or it has no name |
| Count line | the draw's mix · `<N> cards` |
| Who is playing | the players' names, as they were typed: "PlayerTwo vs PlayerThree" |

#### Scenario: a match's header
- **GIVEN** PlayerOne's draw holds five Phoenix 2 cards, and they started the match "Grand Final" over it, "PlayerTwo" against "PlayerThree"
- **WHEN** a visitor opens the draw's spectate link
- **THEN** the heading reads "Grand Final" with the `LIVE` badge beside it, and "PlayerTwo vs PlayerThree" stands under it
- **AND** the count line reads "Phoenix 2 · 5 cards"

### Requirement: SPECTATE-004 The cards, in draw order, with their state in place
The page MUST show the draw's cards as match mode shows them in Compact (see RAND-006, RAND-007), in the order of play
and as large as the screen holds all of them, each with its level, its song's name and its mark in its own place.
Vetoed charts that were cleared MUST stand under the others, named after "Vetoed" (see RAND-031). A card whose chart
is not in the draw's mix MUST be left out.

| Case | What the page shows |
|---|---|
| The draw is still loading | six empty places in the shape of cards |
| The draw holds no cards | "No cards drawn yet — hang tight." |

#### Scenario: a veto stays in place
- **GIVEN** a match has five cards, and the fourth has been vetoed
- **WHEN** a visitor opens the match's spectate link
- **THEN** the fourth card is still fourth, grey with a cross
- **AND** the other four have no sign on them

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
| A new draw | the new cards |
| A card protected or vetoed, or its mark taken back | the card's new state, in its place |
| Vetoes cleared, or one of the charts restored | the vetoed charts under the others; the restored one back in its place |
| A card swapped, added, taken out or moved | the cards as they lie now |
| A match started or ended | the new heading and who is playing |

#### Scenario: a veto while somebody watches
- **GIVEN** a visitor has the spectate page of PlayerOne's draw open
- **WHEN** PlayerOne vetoes card 3 in match mode
- **THEN** card 3 turns grey with a cross on the visitor's page without a reload

### Requirement: SPECTATE-011 A tournament match's link leads to the tournament's page
A spectate link that was made for a tournament's match MUST lead whoever opens it to that match on its tournament's
page (see TDRAW-021), and Back in the browser MUST then go to where they came from.

#### Scenario: a link from last month's chat
- **GIVEN** PlayerSix was sent a spectate link that was made for Example Cup's match "Round 1"
- **WHEN** they open it
- **THEN** Example Cup's page opens with "Round 1" large

### Requirement: SPECTATE-008 A link that finds no draw
A link whose draw does not exist MUST show "This draw doesn't exist" and "Check the link, or ask whoever shared it for
a fresh one." on the page itself rather than the 404 page.

#### Scenario: an old link
- **GIVEN** the tournament match a link pointed at was deleted last week
- **WHEN** a visitor opens the link
- **THEN** the page shows "This draw doesn't exist"

### Requirement: SPECTATE-010 The page's words are in the reader's language
Every word the page writes - the `LIVE` badge, `Live Draw`, `<N> cards`, "Vetoed", the marks as a screen reader says
them and the empty and missing-draw messages - MUST read in the reader's language (see LANG-002); match, player, song
and mix names MUST read as written.

#### Scenario: a Spanish reader
- **GIVEN** a visitor reads the site in Spanish, and a match holds five cards
- **WHEN** they open the match's spectate link
- **THEN** the badge reads "EN VIVO"
- **AND** the count line ends "5 cartas"
