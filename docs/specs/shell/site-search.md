---
prefix: SEARCH
---
# Site search - finding a chart or a player from the app bar

## Purpose

Every page with the app bar carries one search box, "Find a chart or player". It finds the charts of the mix in view,
the players on PIU Scores the viewer may see, and the board players of that mix on the official boards, and picking a
row opens its page. Anonymous visitors and signed-in players search alike; what differs is which players they may see.
This spec also owns how a chart-name search matches and orders, which every chart picker on the site uses as well.
Which charts a mix holds (see CATALOG-004), who may see a player (see VISIBLE-002), which board players a search finds
(see OPLAYER-004) and how a board tag is shown (see OPLAYER-002) are stated elsewhere, as are the sheet that holds the
box on a phone (see NAV-015) and the 404 page's "Find a chart", which opens it (see PAGE-010).

## Requirements

### Requirement: SEARCH-001 One search box on every page, in the app bar or a sheet
Every page that carries the app bar (see NAV-001) MUST carry one search box with the placeholder "Find a chart or
player": in the app bar on a screen 960 px wide or more, and in the search sheet the bottom nav's Search opens on a
narrower one (see NAV-015). Both MUST be the same search, reading the mix in view (see CURMIX-007), and the box MUST
be there only once the page's live connection is up (see PAGE-003).

#### Scenario: searching on a phone
- **GIVEN** a visitor on a 390 px wide phone is viewing Rise, and the page's live connection is up
- **WHEN** they type "gar" in the search sheet's box
- **THEN** the charts listed are Rise's

### Requirement: SEARCH-002 Three sections in a fixed order, each capped and labelled
The list MUST show up to three sections in this order, each under its label, and a section with no rows MUST NOT show
its label. A label row MUST NOT be selectable, by pointer or by the arrow keys.

| Section | Label | Rows at most | What it finds |
|---|---|---|---|
| Charts | `Charts` | 8 | the charts of the mix in view (see CATALOG-004), matched and ordered as SEARCH-004 and SEARCH-005 say |
| Site players | `Players` | 4 | the players the viewer may see, as SEARCH-007 says |
| Board players | `Board players` | 4 | the board players of the mix in view, as SEARCH-009 says |

#### Scenario: a term with no board players
- **GIVEN** the mix in view is Phoenix 2, twelve of its charts and two visible players contain "ro", and no board player's tag does
- **WHEN** a player types "ro"
- **THEN** the list shows `Charts` with 8 charts, then `Players` with 2 players
- **AND** no `Board players` label is shown

### Requirement: SEARCH-003 A blank box lists charts only
A box that is empty, or holds only spaces, MUST list the first 8 charts of the mix in view in the order SEARCH-005
gives a blank term, and MUST NOT look up or list any player, site or board.

#### Scenario: opening the box before typing
- **GIVEN** the mix in view is Phoenix 2
- **WHEN** a visitor puts the cursor in the empty box
- **THEN** the list shows the `Charts` section with the mix's first 8 charts by song name
- **AND** no `Players` or `Board players` section is shown

### Requirement: SEARCH-004 A chart matches on its song name and difficulty
A chart MUST be searched by its display name, the song name, a space and the chart's difficulty as the site writes it
(`Gargoyle D22`; on a legacy mix that names difficulty slots, the slot and level, such as `Hard 6`). A chart MUST match
when its display name contains the term, letter case ignored, after the term's leading and trailing spaces are
dropped. A term that ends in a space and a difficulty shorthand MUST be read as that difficulty, as the table says, and
MUST then match only charts of that type and level whose display name contains the rest of the term. Two charts with
the same display name on a mix, letter case ignored, MUST be listed once.

| The term ends in | Read as |
|---|---|
| a space, then `S`, `D` or `C` (either case) and a level from 1 to 29 (`gargoyle d22`, ` S19`) | that difficulty: Single, Double or Co-Op at that level, the Co-Op level being its player count |
| a space and the shorthand alone (` d22`) | every chart of that difficulty on the mix |
| a shorthand with no space before it (`d22`), or a shorthand followed by a space | plain text matched against the display name |
| a level outside 1 to 29, or a longer shorthand (`SP`, `DP`, `HD`) | plain text matched against the display name |

#### Scenario: narrowing to a difficulty
- **GIVEN** the mix holds Gargoyle S19, Gargoyle D22, Gargoyle - FULL SONG - D22 and Rock the house D22
- **WHEN** a player types "gargoyle d22"
- **THEN** the charts listed are Gargoyle D22, then Gargoyle - FULL SONG - D22

#### Scenario: a shorthand alone lists the folder
- **GIVEN** the same four charts
- **WHEN** a player types " d22"
- **THEN** the charts listed are Gargoyle D22, Gargoyle - FULL SONG - D22, then Rock the house D22

### Requirement: SEARCH-005 An exact song name leads, then type, then level
Matching charts MUST be ordered with the charts whose song name equals the term, letter case ignored, first, and the
rest after them by song name; within either group, and between charts of the same song, by chart type in the order
Single, Double, Single Performance, Double Performance, Co-Op, Half-Double, then by level, lowest first. A blank term
MUST list the whole catalog of the mix by song name, then type, then level.

#### Scenario: the exact song first
- **GIVEN** the mix holds Gargoyle S19, Gargoyle D22, Gargoyle - FULL SONG - D22 and Rock the house D22
- **WHEN** a player types "gargoyle"
- **THEN** the charts listed are Gargoyle S19, Gargoyle D22, then Gargoyle - FULL SONG - D22

### Requirement: SEARCH-006 Every chart picker searches the same way
Every chart picker on the site MUST match and order charts as SEARCH-004 and SEARCH-005 say, over the charts the
picker offers, and MUST list at most 15 of them. The pickers are the Quick Record widget, March of Murlocs recording,
the Chart Randomizer's add-a-chart box and the maintainer's PIU Center alias page.

#### Scenario: the Chart Randomizer's add box
- **GIVEN** a player on the Chart Randomizer of a mix holding Gargoyle S19 and Gargoyle D22
- **WHEN** they type "gargoyle s19" in "Search by song name…"
- **THEN** the one suggestion is Gargoyle S19

### Requirement: SEARCH-007 A player matches on site name or game tag, best match first
The `Players` section MUST search only the players the viewer may see (see VISIBLE-002), and MUST find a player whose
site name or game tag contains the term, letter case ignored, after the term's leading and trailing spaces are
dropped, with no minimum length: one character finds a player named with that character alone, an emoji included.
Matches MUST be ordered by the rungs below, and alphabetically by site name within a rung.

| Rung | The term is |
|---|---|
| 1 | the player's site name |
| 2 | the player's game tag |
| 3 | the start of the site name |
| 4 | the start of the game tag |
| 5 | anywhere in the site name or game tag |

#### Scenario: a one-letter player
- **GIVEN** public players named Andy, Ed, Dave, D and Bob
- **WHEN** a visitor types "d"
- **THEN** the `Players` section lists D, Dave, Andy, then Ed

#### Scenario: a match on the game tag
- **GIVEN** a public player named Zed whose game tag is ROXY#3, and a public player named Roxanne
- **WHEN** a visitor types "roxy"
- **THEN** the `Players` section lists Zed only

### Requirement: SEARCH-008 A player row shows who it is and how they relate to you
A `Players` row MUST show the player's avatar and site name, their game tag beside it when the tag differs from the
name (letter case ignored), and "You" when the row is the viewer. The row MUST carry the mark a site player's row
carries (see VISIBLE-005).

#### Scenario: a game tag that is the name
- **GIVEN** a public player named Roxy whose game tag is ROXY
- **WHEN** a visitor's search lists them
- **THEN** the row shows Roxy and no game tag

### Requirement: SEARCH-009 A board player row shows the tag's name and its link
The `Board players` section MUST list the board players of the mix in view that a search finds (see OPLAYER-004), and
a mix with none lists no section. A row MUST show the tag's avatar, or the site's default avatar when the tag has
none, the tag's name (see OPLAYER-002) with the `#` and digits beside it, and "You" when the tag is linked to the
viewer's account. A board tag linked to a public account MUST carry the mark "Linked to a site account". A linked
tag's row MUST be marked on its account's bases the way SEARCH-008 marks a player row, and an unlinked tag's row MUST
NOT be marked. The two sections MUST never be merged: a player found as a site player and through a board tag linked
to them keeps a row in each.

#### Scenario: a linked board tag
- **GIVEN** the public player Roxy, who shares the community Example Crew with the viewer, is linked to the board tag ROXY#4471
- **WHEN** the viewer types "ro" with Phoenix 2 in view
- **THEN** the `Board players` row reads ROXY with #4471 beside it and carries "Linked to a site account"
- **AND** the row is marked as a member of a community the viewer shares

### Requirement: SEARCH-010 Picking a row opens its page
Picking a row MUST open the row's page in a full page load, as the table says; picking a label row MUST do nothing.

| Row | Opens |
|---|---|
| a chart | the chart's page at its address on the mix in view, which redirects to the canonical address when that is another (see CPAGE-001, CPAGE-004) |
| a site player | `/Player/{id}`, the player's page |
| a board player | `/OfficialLeaderboards/Players?player=<tag>`, the official Players page for that tag, the tag URL-escaped (`ROXY%234471`) |

#### Scenario: picking a board player
- **GIVEN** a search lists the board tag ROXY#4471
- **WHEN** the visitor picks it
- **THEN** the page `/OfficialLeaderboards/Players?player=ROXY%234471` loads

### Requirement: SEARCH-011 The search runs once typing pauses
A search MUST run once 250 ms pass with no new keystroke. One that runs while the charts of the mix in view are still
loading MUST wait for them, and MUST NOT answer as if the mix had none. A player or board lookup abandoned because the
next character arrived MUST end quietly, listing no players for its term, and MUST NOT surface as an error.

#### Scenario: typing on
- **GIVEN** a player has typed "ro" and its player lookup is still running
- **WHEN** they type "x"
- **THEN** the "ro" lookup ends listing no players
- **AND** no error is shown

#### Scenario: typing before the charts have loaded
- **GIVEN** a page has just opened, the mix in view holds Gargoyle D22, and the search box is still loading the mix's charts
- **WHEN** a player types "gargoyle"
- **THEN** once the charts have loaded, the list shows Gargoyle D22 without another keystroke

### Requirement: SEARCH-012 The browser holds pages and songs, and only the server knows people
What the search answers by itself MUST come from two files the browser keeps: the songs and charts of the mix in view,
and the pages, tier list folders and communities everyone may read (see CMTY-006), for the page's language, the mix and
whether the viewer is signed in. The files MUST NOT hold a player, a board player, a Private community or anything
about the viewer. Players MUST be asked of the server, which MUST answer with the players that viewer may see (see
VISIBLE-002) and the board players of the mix (see OPLAYER-004), and nobody else. What was typed MUST NOT be part of an
address, be written to a log or reach the analytics every page loads (see PAGE-018). How often a visitor may ask has a
limit.

#### Scenario: a private player and a private community
- **GIVEN** PlayerOne's profile is private, and they are the creator of Example Crew, a Private community
- **WHEN** a visitor who is not signed in opens a page and reads everything the search has loaded
- **THEN** neither PlayerOne nor Example Crew is in it
- **AND** asking the server for "PlayerOne" finds nobody
