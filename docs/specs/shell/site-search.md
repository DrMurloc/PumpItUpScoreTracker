---
prefix: SEARCH
---
# Site search - finding a page, a chart, a community or a player from any page

## Purpose

One box finds anything on the site: its pages, the folders of the tier lists, the songs and charts of the mix in view,
songs that only other mixes had, artists, mixes, communities and players. It stands in the app bar with the mix pill
in it, or on a phone at the top of the menu's sheet, and shows what it finds in the panel it shares with the menu (see
NAV-026, NAV-029), and where the player was last before anything is typed (see RECENT-001). Everything but the players
is answered in the browser, on the keystroke. Visitors and signed-in players search alike; what differs is which
players they may see, and which of a page's rows say "Sign in". This spec also owns how the chart pickers on the site
match and order charts (see SEARCH-006), which is not how the search does. Which charts a mix holds (see CATALOG-004),
who may see a player (see VISIBLE-002), which board players a search finds (see OPLAYER-004), what the menu holds (see
NAV-023) and the 404 page's "Find a chart", which opens the search (see PAGE-010), are stated elsewhere. So that the
maintainer sees how often the search has no answer, searches are counted by the day, and nothing of them is kept (see
SEARCH-027).

## Requirements

### Requirement: SEARCH-004 A chart picker finds a chart by its song name and difficulty
A chart picker (see SEARCH-006) MUST search a chart by its display name, the song name, a space and the chart's
difficulty as the site writes it (`Gargoyle D22`; on a legacy mix that names difficulty slots, the slot and level, such
as `Hard 6`). A chart MUST match when its display name contains the term, letter case ignored, after the term's leading
and trailing spaces are dropped. A term that ends in a space and a difficulty shorthand MUST be read as that
difficulty, as the table says, and MUST then match only charts of that type and level whose display name contains the
rest of the term. Two charts with the same display name on a mix, letter case ignored, MUST be listed once.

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
The charts SEARCH-004 finds MUST be ordered with those whose song name equals the term, letter case ignored, first, and
the rest after them by song name; within either group, and between charts of the same song, by chart type in the order
Single, Double, Single Performance, Double Performance, Co-Op, Half-Double, then by level, lowest first. A blank term
MUST list the whole catalog of the mix by song name, then type, then level.

#### Scenario: the exact song first
- **GIVEN** the mix holds Gargoyle S19, Gargoyle D22, Gargoyle - FULL SONG - D22 and Rock the house D22
- **WHEN** a player types "gargoyle"
- **THEN** the charts listed are Gargoyle S19, Gargoyle D22, then Gargoyle - FULL SONG - D22

### Requirement: SEARCH-006 Every chart picker searches the same way
Every chart picker on the site MUST match and order charts as SEARCH-004 and SEARCH-005 say, over the charts the
picker offers, and MUST list at most 15 of them. The pickers are the Quick Record widget, March of Murlocs recording
and the maintainer's PIU Center alias page. Add a chart on the Chart Randomizer finds songs instead (see RAND-025).

#### Scenario: a chart for Quick Record
- **GIVEN** a player's Quick Record widget is on a mix holding Gargoyle S19 and Gargoyle D22
- **WHEN** they type "gargoyle s19" in "Search by song name…"
- **THEN** the one suggestion is Gargoyle S19

### Requirement: SEARCH-007 A player matches on site name or game tag, best match first
A search for site players MUST find only players the viewer may see (see VISIBLE-002), and MUST find a player whose
site name or game tag contains the term, letter case ignored, after the term's leading and trailing spaces are dropped,
with no minimum length: one character finds a player named with that character alone, an emoji included. Matches MUST
be ordered by the rungs below, and alphabetically by site name within a rung.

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
- **THEN** the players found are D, Dave, Andy, then Ed, in that order

#### Scenario: a match on the game tag
- **GIVEN** a public player named Zed whose game tag is ROXY#3, and a public player named Roxanne
- **WHEN** a visitor types "roxy"
- **THEN** the one player found is Zed

### Requirement: SEARCH-012 The browser holds pages and songs, and only the server knows people
What the search answers by itself MUST come from files the browser keeps: the songs and charts of the mix in view; the
pages, tier list folders and communities everyone may read (see CMTY-006), for the page's language, the mix and
whether the viewer is signed in; and what the mix in view doesn't have, the songs of other mixes, the artists and the
mixes (see SEARCH-029). The last MUST be asked for with the first letter somebody types and not before, and kept for a
day. The files MUST NOT hold a player, a board player, a Private community or anything about the viewer. Players MUST
be asked of the server, which MUST answer with the players that viewer may see (see VISIBLE-002) and the board players
of the mix (see OPLAYER-004), and nobody else. What was typed MUST NOT be part of an address, be written to a log or
reach the analytics every page loads (see PAGE-018); only "See all {n}" and "See {n} on All Mixes" open a page with it
in its address (see SEARCH-019, SEARCH-029). How often a visitor may ask has a limit.

#### Scenario: a private player and a private community
- **GIVEN** PlayerOne's profile is private, and they are the creator of Example Crew, a Private community
- **WHEN** a visitor who is not signed in opens a page and reads everything the search has loaded
- **THEN** neither PlayerOne nor Example Crew is in it
- **AND** asking the server for "PlayerOne" finds nobody

#### Scenario: nobody types
- **GIVEN** a visitor on a phone opens a page and reads it
- **WHEN** they leave it without typing in the search box
- **THEN** their browser hasn't loaded the songs of other mixes

### Requirement: SEARCH-013 One search box, in the app bar or in the sheet
Every page that carries the app bar (see NAV-001) MUST carry one search box, reading "Find a page, chart or player"
while it is empty and standing where the table says. Once something is typed it MUST show an ✕, "Empty the box". It
MUST search the mix in view (see CURMIX-007), find the same on every screen, and answer before the page's live
connection is up and while it is down (see PAGE-003).

| Screen | The search box |
|---|---|
| 960 pixels and up | in the app bar, with the mix pill at its start (see CURMIX-001) and, while the panel is closed, the keys that open it, "Ctrl K", at its end |
| below 960 pixels | at the top of the sheet the bottom nav's Menu opens (see NAV-029) |

#### Scenario: typing on a page that has just opened
- **GIVEN** a visitor on a desktop is viewing Rise, and the page's live connection is not up yet
- **WHEN** they type "gar" in the search box
- **THEN** the songs listed are Rise's

### Requirement: SEARCH-014 An empty box offers pages to start with
While the box is empty, or holds only spaces, the panel MUST show the recent pages and folders (see RECENT-001,
RECENT-002). With fewer than two recent pages it MUST also list, under "Start here", the first six of the pages below
that the mix in view has (see NAV-004), less one that is a recent page already, and then "Try a song, an artist, a
mix, or a level like D22", whose D22 is a button that types it. It MUST NOT list a chart or a player.

| Viewer | The pages, in order |
|---|---|
| a signed-in player | the mix's importer (see NAV-024), PUMBILITY, Tier Lists, Weekly Charts, Titles, Communities, Charts |
| a visitor who has not signed in | Tier Lists, Weekly Charts, Charts, the Official Rankings, PUMBILITY Calculator, the mix's importer |

#### Scenario: a player on XX
- **GIVEN** PlayerOne is signed in and viewing XX, and has opened no other page in this browser
- **WHEN** they open the panel
- **THEN** "Start here" lists Upload XX Scores, Tier Lists, Titles, Communities and Charts

#### Scenario: two recent pages are enough
- **GIVEN** PlayerOne's recent pages are Titles and Rivals
- **WHEN** they open the panel on `/Charts`
- **THEN** "Recent pages" lists both, and "Start here" is not shown

### Requirement: SEARCH-015 The answer first, then sections in a fixed order
What is typed MUST be answered with the rows of the table, in this order, a section without rows leaving out its
heading. The answer MUST be the best match of all, as SEARCH-016 ranks them, when that is better than a match inside a
word; between equals it MUST be the first of a tier list folder, a page of the menu or one that belongs to no other
page, a song, an artist or a step artist with something on the mix in view, a community, any other page, and a mix. A
song the mix in view doesn't have MUST NOT be the answer (see SEARCH-029). Players come later than the rest (see
SEARCH-022), so a player MUST be the answer only when there is no other and no mix to switch to. The answer MUST NOT
be listed again below, and a page that is the answer MUST show its one line. A section whose best match is inside a
word MUST hold two rows at most and stand after the others. A section with nothing of the mix in view MUST stand after
"Charts" even then. Every row but the players' MUST follow each keystroke at once.

| Order | Heading | Rows at most | What it holds |
|---|---|---|---|
| 1 | none | one for each | the mixes to switch to (see SEARCH-023) |
| 2 | none | 1 | the answer |
| 3 | none | 2; 3 when what is typed starts with a number or with "co" | tier list folders (see SEARCH-018) |
| 4 | "Pages" | 2 | pages (see SEARCH-017) |
| 5 | "Charts" | 4 | songs of the mix in view (see SEARCH-019) |
| 6 | "On other mixes" | 5; 3 when three songs or more of the mix in view fit | songs it doesn't have (see SEARCH-029) |
| 7 | "Song Artists" | 3 | people who made songs (see SEARCH-029) |
| 8 | "Step Artists" | 2 | people who made steps (see SEARCH-029) |
| 9 | "Mixes" | 2 | mixes (see SEARCH-029) |
| 10 | "Communities" | 2 | communities (see SEARCH-021) |
| 11 | "Players" | 3 | site players and board players (see SEARCH-022) |

#### Scenario: a page as the answer
- **GIVEN** PlayerOne is signed in and viewing Phoenix 2
- **WHEN** they type "pumb"
- **THEN** the answer is PUMBILITY, with "What to play next to raise your PUMBILITY" under its name
- **AND** "Pages" lists PUMBILITY Calculator and PUMBILITY Breakdown

#### Scenario: a player comes late
- **GIVEN** a visitor is viewing Phoenix 2, which holds the song Twist of Fate (feat. Ruriling), and a public player is named TWISTR
- **WHEN** they type "twis"
- **THEN** the answer is Twist of Fate (feat. Ruriling) at once, and stays it when "Players" lists TWISTR

#### Scenario: a match inside a word
- **GIVEN** a visitor is viewing Phoenix 2, which holds the song Le Nozze di Figaro ~Celebrazione Remix~
- **WHEN** they type "braz"
- **THEN** the answer is the community Brazil
- **AND** "Charts", after it, lists Le Nozze di Figaro ~Celebrazione Remix~

### Requirement: SEARCH-016 How what is typed matches a name
A name MUST match what is typed by the first line of the table that fits, a lower line being a worse match. Capitals,
accents, spaces and signs MUST NOT count, hiragana and katakana MUST find each other, and a Korean syllable typed
halfway MUST find the whole one. In every language a page's English name MUST match as well as the one the page shows.

| Line | What is typed is |
|---|---|
| 1 | the whole name |
| 2 | the start of the name |
| 3 | the start of a later word in it |
| 4 | several words, each the start of a word in the name, in any order |
| 5 | inside a word, three letters or more, or two in Japanese; four for an artist or a step artist |

#### Scenario: typing the way people do
- **GIVEN** a visitor is viewing Phoenix 2, with the page in the language the example names
- **WHEN** they type what the example gives
- **THEN** the answer is the one beside it

| Typed | Page's language | The answer |
|---|---|---|
| full gargoyle | English | Gargoyle - FULL SONG - |
| allegro piu | English | Allegro Più Mosso |
| 가고ㅇ | English | Gargoyle, whose Korean name is 가고일 |
| らいふ | 日本語 | Lifebar Calculator, called ライフバー計算 there |
| tier list | Português | Tier Lists, called Faixas de dificuldade there |

### Requirement: SEARCH-017 The search finds every page, and what is inside one
The search MUST find the pages of the menu (see NAV-023), the other pages a player can open, and the parts of a page
worth going to on their own, such as Planner under March of Murlocs or Ways to sign in under Account, each only on the
mixes that have it. A page MUST be found as the table says; between equals the menu's pages MUST come first, then
those that belong to no other page. A row MUST say where its page lives: the page it belongs to, or else its group in
the menu, "PIU Scores" or "Official" for the leaderboards; and a row found by a search word MUST show that word beside
the name. A page that needs an account MUST be found for a visitor too, with "Sign in" in that spot; Logout MUST NOT.

| What is typed | Counts as (see SEARCH-016) |
|---|---|
| its name | the line it matches on |
| the name a setting of `/Account` had on that page before, such as "site theme" for Site colors, with that name shown beside it | the line it matches on |
| the name of the page it belongs to, then its own, such as "tier lists pg" | line 4 |
| one of its search words, such as "upload" for Import Scores | line 2 |
| the start of a search word, three letters or more | line 3 |
| several words that each start a word of its name, its one line or its search words, such as "sss calc" for Phoenix Score Calculator | line 4 |

#### Scenario: two pages called Rankings
- **GIVEN** a visitor is viewing Phoenix 2
- **WHEN** they type "rankings"
- **THEN** the answer is the Rankings that says "PIU Scores", and the first row under "Pages" is the one that says "Official"

#### Scenario: a visitor looks for the importer
- **GIVEN** a visitor who has not signed in is viewing Phoenix
- **WHEN** they type "import"
- **THEN** the answer is Import Scores, with "Sign in" at its end

### Requirement: SEARCH-018 A level or a folder's name finds the tier list folder
A tier list folder of the mix in view (see CATALOG-008) MUST be found by what the table says, and its row MUST show the
folder's difficulty ball, its name, such as "Doubles 22" or "CO-OP 3", and "Tier List"; a mix's own name for a side,
such as Rise's H. DOUBLE, MUST be used there. Between equals the folder nearest the player's own level MUST come first,
or the lowest for a viewer without one (see SEARCH-019). On a mix with legacy scoring, whose tier lists read no address
(see TIERS-021), folders MUST NOT be found.

| Typed | Finds |
|---|---|
| `d22`, with or without "tier", "tiers" or "tier list" before it, or "tier" or "tier list" after it | Doubles 22 |
| `doubles 22`, `double 22`, or what the page's language calls the two sides | Doubles 22 |
| the start of either, such as `d2` | the folders it starts |
| a number alone, such as `22` | Singles 22, then Doubles 22 |
| `co-op 3`, `coop 3`, `c3` | CO-OP 3 |
| `co-op`, `coop` | every CO-OP folder, the fewest players first |

#### Scenario: a level alone
- **GIVEN** a visitor is viewing Phoenix 2
- **WHEN** they type "d22"
- **THEN** the answer is Doubles 22, marked "Tier List"

### Requirement: SEARCH-019 A song is one row, with its difficulties
A song of the mix in view MUST be found by its name or its Korean name, in every language, and MUST be one row: its
jacket, its name, its artist where another song has the name, and a difficulty ball for each of its charts, each ball
a link to its chart. The Korean name MUST stand beside the name on a page in 한국어, and wherever Korean is typed. Songs
on the same line of SEARCH-016 MUST be ordered shortest name first, then by name. A row has room for four balls, or
nine from 700 to 959 pixels wide; one that says "No {level}" (see SEARCH-020) has room for two below 390 pixels and
from 960 to 1359. When a song has more charts than that, its row MUST hold one ball fewer, those nearest the level
typed or else the player's own level, and "+{n}" for the others, a co-op chart counting as one level away. The
player's own level is their Singles or Doubles competitive level on the mix (see RATING-008), as a whole number; a
viewer without one MUST get the lowest charts. When more than five songs match, and `/Songs` finds each of them for
what was typed, "See all {n}" beside "Charts" MUST open `/Songs` searching for it (see SONGPAGE-001).

#### Scenario: a song with eight charts
- **GIVEN** PlayerOne is on a phone, their singles level is 22 and their doubles level 23, and Gargoyle holds S4, S7, S11, S18, S22, D14, D20 and D23 on Phoenix 2
- **WHEN** they type "gargoyle" with Phoenix 2 in view
- **THEN** the answer is Gargoyle, with S22, D20, D23 and "+5"
- **AND** "Charts" lists Gargoyle - FULL SONG -

### Requirement: SEARCH-020 A song with a level is that chart
When what is typed ends in a level - S, D or C and a number, with or without a space between them, in either case -
songs MUST be found as the table says.

| Typed | Under "Charts", or as the answer |
|---|---|
| a song and a level | the songs of that name that have the chart, its ball marked, then those that don't, each saying "No {level}" |
| a level alone | after its folder (see SEARCH-018), songs that have a chart of that level, its ball marked, and "See all {n}", which opens `/Charts` on that type and level |

#### Scenario: only the short cut has it
- **GIVEN** a visitor is viewing Phoenix 2, where PARADOXX - SHORT CUT - holds an S24 and Paradoxx none
- **WHEN** they type "paradoxx s24"
- **THEN** the answer is PARADOXX - SHORT CUT -, its S24 marked
- **AND** "Charts" lists Paradoxx, saying "No S24"

### Requirement: SEARCH-021 A community is found by its name
The communities everyone may read, those of the places among them, and for a signed-in player the Private ones they
belong to MUST be found by name, on lines 1 to 4 of SEARCH-016, the player's own first between equals; a Private
community MUST NOT be found by anybody else (see CMTY-006). A country MUST also be found by its name in the page's
language and by a short name people use, such as "usa". A row MUST show the community's name and "Leaderboard". World
MUST be found as the others are.

#### Scenario: Brazil on a Portuguese page
- **GIVEN** a visitor's page is in Português
- **WHEN** they type "brasil"
- **THEN** the answer is the community Brazil

#### Scenario: somebody else's Private community
- **GIVEN** Example Crew is Private, and PlayerSeven does not belong to it
- **WHEN** they type "example crew"
- **THEN** no community is listed

### Requirement: SEARCH-022 Site players and board players share one section
"Players" MUST list the site players the viewer may see, matched and ordered as SEARCH-007 says, and after them the
board players of the mix in view who are none of them (see OPLAYER-004). A row MUST show the player's avatar, their
name, over their country's flag when they have one, and the `#` and digits of their tag. A board tag linked to a listed
player MUST share that player's row; one linked to a player the viewer may not see MUST stand as any other tag, saying
nothing of the link. For a signed-in viewer a row MUST carry the first that fits of "You", "Rival" and "In your
community", on the bases of VISIBLE-005: in words, but for the last, which is an icon alone, as all three are below 960
pixels; a screen reader MUST hear the words. Players MUST be looked up once 250 ms pass with no new keystroke, a
placeholder row standing there until they come, and a lookup the next letter overtakes MUST end without a word. When the
server cannot be reached the section MUST read "Players need a connection. Everything else here works without one."

#### Scenario: a rival with a linked tag
- **GIVEN** PlayerNine holds the public player Roxy as a rival, and Roxy is linked to the board tag ROXY#4471
- **WHEN** PlayerNine types "roxy" with Phoenix 2 in view
- **THEN** one row reads Roxy, with #4471 and "Rival"

#### Scenario: the network is gone
- **GIVEN** a visitor has `/Charts` open on a laptop that has just lost its network
- **WHEN** they type "gargoyle"
- **THEN** Gargoyle is listed
- **AND** "Players" reads "Players need a connection. Everything else here works without one."

### Requirement: SEARCH-023 Switching the mix is offered, and never what Enter does by itself
Typing the name of another of the five mixes the mix pill leads with (see CURMIX-002), or its start, or one of its
short names, MUST offer "Switch to {mix}" with the mix's logo above everything else. Such a row MUST NOT be marked by
itself: the row below it MUST be, and with no row below it Enter MUST do nothing. Taking it MUST do what picking the
mix from the pill does (see CURMIX-003).

| Mix | Its short names, besides what the page's language calls it |
|---|---|
| Phoenix 2 | `p2`, `px2` |
| Phoenix | `p1`, `phoenix 1` |
| XX | `20th` |
| Rise Arcade | `arcade` |

#### Scenario: Enter on a mix's name
- **GIVEN** a visitor viewing Phoenix 2 has typed "phoenix"
- **WHEN** they press Enter
- **THEN** the answer below "Switch to Phoenix", the page of Phoenix (see MIXPAGE-002), opens
- **AND** Phoenix 2 is still the mix in view

### Requirement: SEARCH-024 Nothing by that name gets the closest ones
When nothing matches what is typed, and the server has found no player or could not be asked, the panel MUST say
"Nothing is called “{typed}”, on any mix" and then, after "Closest:", list at most three pages and three songs whose
name, the start of it, or a page's search word is spelled nearly like it: one letter off for four to six letters, two
for seven or more, two swapped letters counting as one; the nearest first, and the menu's pages first between equals.
Where the file of other mixes couldn't be read it MUST say "on {mix}" in place of "on any mix", and the next letter
MUST ask for it again. With none that near it MUST list, under "Start here", the first four pages of SEARCH-014. When
the server could not be asked, the line of SEARCH-022 that says so MUST be there too, and with no name that near it
MUST be all there is.

#### Scenario: a misspelled song
- **GIVEN** a visitor is viewing Phoenix 2
- **WHEN** they type "gargoil"
- **THEN** the panel says "Nothing is called “gargoil”, on any mix" and "Closest:"
- **AND** "Charts" lists Gargoyle, then Gargoyle - FULL SONG -

### Requirement: SEARCH-025 The keyboard moves one mark and takes one row
One row MUST be marked from the start: the answer, which says "Enter" at its end unless it is a song, or else the first
row that is no mix (see SEARCH-023). The keys MUST do what the table says while the cursor is in the box, the pointer
over a row MUST mark it, and a key a Korean or Japanese keyboard is still using to put a letter together MUST NOT move
or take a row. Below 960 pixels wide only the answer MUST look marked, without the word "Enter", and the Go key of a
phone's keyboard MUST do what Enter does. A screen reader MUST be told how many rows there are and which one is marked,
and Tab MUST go from the box to "Clear" (see RECENT-010) or "See all {n}", where one is shown, then to the rows and then
to the menu.

| Key | Does |
|---|---|
| Down, Up | marks the next or the row before, going round at the ends |
| Right, Left | on a song's row and on the recent folders, marks the next ball or the one before, going round; Right first runs to the end of what is typed |
| Enter | takes the marked row, or the marked ball |
| Delete | takes a recent page out, as RECENT-009 says |
| Escape | as NAV-025 says |

#### Scenario: one chart of a song
- **GIVEN** PlayerOne has typed "gargoyle", and the answer shows S22, D20 and D23 with none marked
- **WHEN** they press Right twice, then Enter
- **THEN** Gargoyle D20's page opens

### Requirement: SEARCH-026 Taking a row opens its page
Taking a row MUST open what the table says, in a full page load (see PAGE-004); every row MUST also be a link, so a
browser's own way to open a new tab works on it.

| Row | Opens |
|---|---|
| a page | its address, as the menu does (see NAV-010) |
| a page that says "Sign in" | `/Login`, which leads on to that page (see SIGNIN-008) |
| a tier list folder | `/TierLists/{Single, Double or CoOp}/{level}` |
| the recent folders | the folder whose ball is marked, or the first |
| a song, whether or not the mix in view has it | its page (see SONGPAGE-002). Where one of its balls is marked, by a level that was typed (see SEARCH-020) or with the arrow keys (see SEARCH-025), Enter opens that chart. A song of which the mix in view has nothing but ghost charts leads to the first of them (see GHOST-003) |
| a ball | that chart |
| an artist or a step artist | their page, or their song's where it's the only one (see ARTIST-003) |
| a mix | its page (see MIXPAGE-002) |
| a community | its leaderboard, `/Community/Leaderboard?CommunityName={name}` |
| a site player | `/Player/{id}` |
| a board player | `/OfficialLeaderboards/Players?player={tag}`, the tag URL-escaped (`ROXY%234471`) |

#### Scenario: taking a board player
- **GIVEN** a search lists the board tag ROXY#4471, which is linked to no account
- **WHEN** the visitor takes the row
- **THEN** `/OfficialLeaderboards/Players?player=ROXY%234471` loads

#### Scenario: a song, and one of its charts
- **GIVEN** a visitor is viewing Phoenix 2, where the search answers "slam" and "slam s18" with the song Slam, the second time with its S18 marked
- **WHEN** they type what the table gives and press Enter
- **THEN** the page beside it opens

| Typed | Opens |
|---|---|
| slam | `/Songs/slam` |
| slam s18 | the page of Slam S18 |

### Requirement: SEARCH-027 A search is counted by the day, and nothing of it is kept
One search MUST run from the first letter typed until a row is taken or the box is left - closed, emptied, or its page
left - and MUST then add one to a total of its UTC day, split by the three things in the table and by nothing else. A
search left before it was answered MUST add nothing, one erased letter by letter MUST count as it stood before that, and
one a turned tablet carries over (see NAV-025) MUST count once, on the screen it ends on. What was typed, what was
taken, who searched, the page's language and any time finer than the day MUST NOT be kept. A count that cannot be saved
MUST be lost without a word, and the page MUST NOT wait for one. How many counts one visitor may send has a limit.

| Split by | Its values |
|---|---|
| how it ended | a row was taken; it was left with answers showing; it was left with nothing found, "Closest:" (see SEARCH-024) counting as nothing found |
| how it was asked | in four words or more, or with a question mark at its end; or shorter |
| the screen | a phone, below 960 pixels wide; or a desktop |

#### Scenario: a question nobody answers
- **GIVEN** PlayerOne, on a phone, has typed "how do i pass d22?" and nothing is found
- **WHEN** they close the sheet at 21:40 UTC on 2027-01-12
- **THEN** the total of 2027-01-12 for searches left with nothing found, asked as a question, on a phone, is one higher
- **AND** neither the question nor PlayerOne is kept anywhere

### Requirement: SEARCH-028 The maintainer reads the last 30 days
The site's own admin page (see ADMIN-019) MUST show the maintainer, in one table and in English in every language, how many searches
the last 30 days had, how many of them were left with nothing found, and how many of those were questions, for phones
and for desktops (see SEARCH-027).

#### Scenario: a look at the month
- **GIVEN** the maintainer is on `/Admin/Site` on 2027-01-31
- **WHEN** they look at the table of searches
- **THEN** it says how many searches found nothing on phones and on desktops, and no word anybody typed

### Requirement: SEARCH-029 What isn't on the mix in view is found below what is
Songs the mix in view doesn't have, the people behind songs and steps, and mixes MUST be found on the lines of
SEARCH-016, a song by its Korean name and a person by a credit that's theirs alone too, but inside a word a person
from four letters on (see SEARCH-016), and MUST stand as SEARCH-015 orders them, below the songs of the mix in view. A
row MUST say what the table does. Where all that's found is on other mixes, "Nothing on {mix}" MUST stand over it.
With more than three songs under "On other mixes", "See {n} on All Mixes" MUST open `/Songs` over every mix, searching
for what was typed (see SONGPAGE-001).

| Row | Says |
|---|---|
| a song | its jacket, dimmed, its name, the last mix it was on with the year, and its artist where another song has the name; no difficulties, since their charts' pages may stand on another mix |
| a song artist, a step artist | the name, "as {credit}" where that's what fits, and how many songs or charts |
| a mix | its name and how many songs |

#### Scenario: a song from XX
- **GIVEN** a visitor is viewing Phoenix 2, which has no song called Adios; Everglow's was last on XX, and Eun Ji Won's on Fiesta 2
- **WHEN** they type "adios"
- **THEN** "Nothing on Phoenix 2" stands over "On other mixes", which lists Everglow's Adios with "XX, 2019 · Everglow", Eun Ji Won's with "Fiesta 2, 2012 · Eun Ji Won", and under them Adios - FULL SONG - with "NXA, 2008"

#### Scenario: an artist as the answer
- **GIVEN** a visitor is viewing Phoenix 2
- **WHEN** they type "banya"
- **THEN** the answer is BanYa, with "101 songs"

#### Scenario: two songs of one name
- **GIVEN** a visitor is viewing Phoenix 2, which has SID-Sound's STEP and not KARA's Step
- **WHEN** they type "step"
- **THEN** STEP stands above everything from other mixes
- **AND** KARA's stands under "On other mixes", with "Prime, 2014 · KARA"
