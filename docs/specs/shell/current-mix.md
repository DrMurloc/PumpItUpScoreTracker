---
prefix: CURMIX
claims:
  api: [GET Mix/Set]
---
# Current mix - the mix pill and the mix every page shows

## Purpose

PIU Scores covers every Pump It Up mix, and every page shows one of them at a time: the mix in view. The mix pill in
the app bar names it, and picking another mix from the pill reloads the page under the new one. A signed-in player's
pick is saved on their account and follows them to every device; everyone's pick is also remembered in the browser.
Anyone who has never picked sees Phoenix 2. The site's colors change with the mix because the theme a page wears
follows the mix in view, unless a signed-in player pinned one with Site colors on `/Account` (see THEME-002,
THEME-003). Which mixes exist and how each is scored (see CATALOG-001, CATALOG-002) and which menu links a mix shows
(see NAV-004) are stated elsewhere. A few pages show another mix than the one in view, and a page that cannot answer
for the mix in view says so with one shared notice; both are described here.

## Requirements

### Requirement: CURMIX-001 The mix pill names the mix in view
Every page that carries the app bar (see NAV-001) MUST carry the mix pill in it at every screen width, naming the mix
in view as the table says, except while a page takes the whole screen (see NAV-016). A screen reader MUST be told the
mix's full name every time.

| Screen | The pill shows |
|---|---|
| 960 pixels and up, inside the search box | the mix's logo; with Rise's logo, which the two share, "Arcade" beside it for Rise Arcade; the full name for a mix without a logo |
| below 960 pixels | the logo, when the mix has one, and the full name; the name alone below 430 pixels for a visitor who has not signed in |

#### Scenario: a Fiesta EX viewer
- **GIVEN** a visitor's mix in view is Fiesta EX, which has no logo
- **WHEN** they open `/Charts`
- **THEN** the mix pill reads "Fiesta EX"

#### Scenario: Rise Arcade on a desktop
- **GIVEN** a visitor's mix in view is Rise Arcade
- **WHEN** they open `/Charts` on a desktop
- **THEN** the mix pill shows Rise's logo and "Arcade"

### Requirement: CURMIX-002 The pill's menu lists every mix
Opening the mix pill MUST list the five primary mixes first, each led by its game's logo, and then a "More Mixes"
row that opens the older mixes grouped into collections, each collection opening in place and listing its mixes as
text without a logo. The menu MUST open and close as NAV-025 says, and MUST work before the
page's live connection is up (see PAGE-003).

| Row | Its mixes, in order |
|---|---|
| Primary rows | Phoenix 2, Rise, Rise Arcade (wearing Rise's logo), Phoenix, XX |
| More Mixes > Prime | Prime 2, Prime |
| More Mixes > Fiesta | Fiesta 2, Fiesta EX, Fiesta |
| More Mixes > NX | NX Absolute, NX2 / Next Xenesis, NX / New Xenesis |
| More Mixes > Exceed / Zero | Zero, Exceed 2, Exceed |
| More Mixes > Premiere / Prex | The Prex 3, The Premiere 3, The Prex 2, The Premiere 2, The Rebirth, The Prex, The Premiere |
| More Mixes > Classic | Extra, The Perfect Collection, The Collection, The O.B.G / Season Evolution, 3rd O.B.G, 2nd Ultimate Remix, The 1st Dance Floor |
| More Mixes > American | Infinity, Pro 2, Pro |

#### Scenario: finding an older mix
- **GIVEN** a visitor has opened the mix pill
- **WHEN** they open "More Mixes" and then "NX"
- **THEN** the rows NX Absolute, NX2 / Next Xenesis and NX / New Xenesis appear, in that order

### Requirement: CURMIX-003 Picking a mix remembers it and reloads the same page
Picking a mix from the pill MUST make it the mix in view through `GET Mix/Set` and load the page it was picked on
again, at the address the page has at that moment: a filter that was set and a page that was turned since it loaded
MUST still be there. Only which mixes a list looks at (see CHLIST-019) MUST go, so that the list shows the mix picked.
It MUST do the same in a browser that runs no script. A signed-in player's pick MUST be saved on their account (see
ACCOUNT-014), and every visitor's pick, signed in or not, MUST be remembered in the browser for 30 days from that
pick.

#### Scenario: switching on a filtered chart list
- **GIVEN** a signed-in player opened `/Charts` with Phoenix in view, typed "banya" and turned to the second page, so that the address reads `/Charts?Text=banya&Page=2`
- **WHEN** they pick Phoenix 2 from the mix pill
- **THEN** `/Charts?Text=banya&Page=2` loads with Phoenix 2 in view
- **AND** Phoenix 2 is saved on their account and remembered in this browser

#### Scenario: a chart whose name is not plain ASCII
- **GIVEN** a visitor is on the chart page of Allegro Più Mosso S19
- **WHEN** they pick Phoenix 2 from the mix pill
- **THEN** they return to that same chart page's address (see CPAGE-001) rather than a page that is not found

### Requirement: CURMIX-004 What `GET Mix/Set` accepts
`GET Mix/Set` MUST take the mix in `mix` and an address to go on to in `redirectUrl`, a path on PIU Scores starting
with a single `/`. It MUST remember the mix as the first table says, then send the visitor on as the second says, and
MUST NOT send anybody to another site.

| `mix` | What's remembered |
|---|---|
| a mix's name as the pill writes it (`Phoenix2`, `RiseArcade`, `NxAbsolute`) | that mix (see CURMIX-003) |
| a mix's name in another letter case (`phoenix2`), a word that names no mix, or missing | nothing: the mix in view stays as it is |

| What was pressed | Where it leads |
|---|---|
| the mix pill, or "Switch to" in the search (see SEARCH-023) | back to the page it was pressed on, at the address that page had at the press, less its `Mixes` and `FilterFrom` (see CURMIX-003); to `redirectUrl` when the browser doesn't say which page that was |
| any other link, such as "Import my scores" in a recap, or a draw somebody sent (see RAND-028) | to `redirectUrl` |
| one of these that needs a `redirectUrl`, and it is missing, a full address, or starts with `//` | to `/` |

#### Scenario: a lowercase mix name
- **GIVEN** a visitor's mix in view is XX
- **WHEN** they request `GET Mix/Set?mix=phoenix2&redirectUrl=/Charts`
- **THEN** they are sent on to `/Charts`
- **AND** XX is still the mix in view

#### Scenario: a link that leads on
- **GIVEN** PlayerOne reads their recap with Rise in view
- **WHEN** they press "Import my scores", which leads to `/UploadPhoenixScores` on Phoenix 2
- **THEN** that page opens with Phoenix 2 in view, and not their recap again

#### Scenario: a return address on another site
- **GIVEN** a visitor is not signed in
- **WHEN** they request `GET Mix/Set?mix=Phoenix2&redirectUrl=https://example.com/`
- **THEN** they are sent on to `/`, and not to example.com

### Requirement: CURMIX-005 Which mix a page shows
Every page load MUST take as the mix in view the first mix the table below finds.

| Order | Source |
|---|---|
| 1 | the mix saved on a signed-in player's account |
| 2 | the mix last picked in this browser, within its 30 days |
| 3 | Phoenix 2 |

#### Scenario: a first visit
- **GIVEN** a visitor has never picked a mix in this browser
- **WHEN** they open `/Charts`
- **THEN** Phoenix 2 is the mix in view

#### Scenario: signing in on a browser that picked another mix
- **GIVEN** a player's account has Phoenix 2 saved, and this browser last picked XX while signed out
- **WHEN** they sign in and a page loads
- **THEN** Phoenix 2 is the mix in view

#### Scenario: a signed-in player who never picked
- **GIVEN** a signed-in player has no mix saved on their account, and this browser last picked Prime
- **WHEN** they open `/Charts`
- **THEN** Prime is the mix in view

#### Scenario: signing out
- **GIVEN** a signed-in player picked Rise in this browser, and their account has Rise saved
- **WHEN** they sign out and a page loads
- **THEN** Rise is the mix in view, from this browser

### Requirement: CURMIX-006 A signed-in pick follows the player from the next page load
A mix saved on a signed-in player's account MUST be the mix in view on every page and every device from the next page
load after it is saved.

#### Scenario: a pick on another device
- **GIVEN** a player is signed in on a phone and a laptop, both with Phoenix in view
- **WHEN** they pick Phoenix 2 on the phone and then load a page on the laptop
- **THEN** Phoenix 2 is the mix in view on the laptop

### Requirement: CURMIX-007 A page shows the mix in view, with the exceptions listed
A page MUST read the mix in view when it loads and show that mix for the whole of that page load, what it renders once
its live connection is up included, and the mix in view MUST change only when a page loads. The pages in the table
MUST show another mix instead, as the table says, while the mix pill still names the mix in view.

| Page | Shows |
|---|---|
| a song's page | the song on every mix it was on, the mix in view's charts first (see SONGPAGE-004) |
| `/Charts`, `/Songs`, `/Artists`, `/StepArtists` or an artist's page with `Mixes` in its address | the mixes named there (see CHLIST-019) |
| the chart page | the chart on the mix in view when that mix holds it, otherwise on the mix its address names (see CPAGE-006) |
| `/PumbilityCalculator/{MixSlug}` and `/PhoenixCalculator/{MixSlug}` | the mix their address names (see PMBCALC-005, PSCALC-006) |
| `/PumbilityCalculator` and `/PhoenixCalculator`, when the mix in view has no such page | Phoenix 2's |
| the Official Leaderboards pages, when the mix in view has no official boards (see SWEEP-001) | Phoenix's boards |
| the PUMBILITY section, when the mix in view has no PUMBILITY (see PMBPLAY-001) | Phoenix's PUMBILITY |
| a tier list's Personalized Breakdown, when the mix in view has no PUMBILITY | nothing: the visitor is sent to `/TierLists` (see PERSBRK-001) |
| a mix's page, and an update's | the mix its address names, and what changed from the one before it or the one picked (see MIXPAGE-004) |
| the Sessions page | the mix of the session its address names, and otherwise the mix of the player's newest session when they have none on the mix in view (see SESSION-024) |
| `/Pumbility/Phoenix1` | Phoenix 2's, shown only when Phoenix 2 is the mix in view (see PMBP1-001) |
| the Phoenix recap | Phoenix's (see RECAP-001) |
| a recap | the mixes of its year together, whatever the mix in view (see DECK-013) |
| a tournament's page | each match on the mix it was drawn on, whatever the mix in view (see TDRAW-004) |
| March of Murlocs' season and Rules pages | Phoenix's on every mix but Phoenix 2, and on Phoenix 2 too for an ended season it has no board of (see MOM-001); the Planner does not fall back |
| `/Account` | Phoenix 2's in Hardmode and in RISE songs (see ACCOUNT-007, ACCOUNT-018), and in Your peers and Score colors and glow when the mix in view scores by letter grades (see PEERS-020) |
| the home page | the mix its page is set to (see HOME-006) |

#### Scenario: an XX visitor on the chart list
- **GIVEN** a visitor's browser last picked XX
- **WHEN** they open `/Charts`
- **THEN** the chart list shows the XX catalog
- **AND** the mix pill names XX

#### Scenario: an official board on a mix that has none
- **GIVEN** a visitor's mix in view is Rise
- **WHEN** they open `/OfficialLeaderboards/Rankings`
- **THEN** the page shows Phoenix's official rankings
- **AND** the mix pill names Rise

### Requirement: CURMIX-008 What a page says when the mix in view cannot answer it
A page that cannot answer for the mix in view MUST say so with one notice, in one of two shapes the page picks, naming
what the page is about and the mix in view, with an optional sentence giving the reason, and buttons to `Charts` and
`Tier Lists`.

| Shape | When the page uses it | Headline |
|---|---|---|
| Not built yet | the mix has the thing and PIU Scores has not built it for that mix | "{subject} isn't available for {mix} yet." |
| Never had it | the thing does not exist in that mix | "{subject} isn't a thing in {mix}." |

#### Scenario: titles on Prime 2
- **GIVEN** a visitor's mix in view is Prime 2
- **WHEN** they open `/Titles`
- **THEN** the page says "Titles isn't available for Prime 2 yet."
- **AND** it offers `Charts` and `Tier Lists`

### Requirement: CURMIX-009 The pages that show the notice
The pages below MUST show the notice (see CURMIX-008) in the shape listed, in place of their content, when the mix in
view is one they cannot answer for; each page's own spec says which mixes those are.

| Page | Shape | Its reason sentence |
|---|---|---|
| `/WeeklyCharts` (see WEEKLY-001) | Not built yet | "Boards run per mix, and this one doesn't have its own rotation yet." |
| `/Titles`, on Prime 2, which awarded titles PIU Scores has not built (see TITLE-001) | Not built yet | none |
| `/Titles`, on a mix that never awarded them (see TITLE-001) | Never had it | "Pump It Up didn't award titles until Prime 2." |
| `/UploadPhoenixScores`, on a mix with letter-grade scoring (see IMPORT-003) | Never had it | "{mix} scores import from a spreadsheet.", followed by an `Upload file` button |

#### Scenario: Import Scores on Prime
- **GIVEN** a signed-in player's mix in view is Prime
- **WHEN** they open `/UploadPhoenixScores`
- **THEN** the page says "Import Scores isn't a thing in Prime."
- **AND** it says "Prime scores import from a spreadsheet." and offers an `Upload file` button to `/UploadXXScores`
