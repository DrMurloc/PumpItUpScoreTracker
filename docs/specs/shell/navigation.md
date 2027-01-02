---
prefix: NAV
---
# Navigation - the app bar, the menu and the bottom nav

## Purpose

Every page carries the same chrome: an app bar across the top with the PIU SCORES wordmark, Menu, the search box with
the mix pill in it, and the avatar menu or "Sign in"; and, at phone and tablet widths, a bottom nav whose last slot is
Menu. Menu and the search box open one panel, with the search and every page in it: under the bar on a desktop, a sheet
over the whole page on a phone. What the menu offers depends on who is looking - a visitor who has not signed in, a
signed-in player, the maintainer - and on the mix in view. This spec states what each viewer is offered and how the
panel and the bottom nav behave. What the search finds (see SEARCH-015), the mix pill and the mix a page shows (see
CURMIX-001, CURMIX-007), the import pulse on the avatar, and each destination page have specs of their own. The menu
links the site's Discord server; Discord's behavior is not described here.

The maintainer also finds the admin pages there, and nobody else does. This spec states who may open one and how the
maintainer gets to them; what they hold is stated by the admin home's spec (see ADMIN-002).

## Requirements

### Requirement: NAV-001 Desktop widths get Menu and the search, narrower widths the bottom nav
Every page except the Welcome page (`/Welcome`, also served at `/Login`), a recap (see DECK-016), `/Privacy`, the error
page and the storybook (see STORY-004) MUST carry the app bar, holding what the table gives for the width, in order.
Below 960 pixels wide the page MUST carry the bottom nav (see NAV-028) too, whose Menu opens the menu and the search
(see NAV-029). The pages without the app bar carry no bottom nav either.

| Viewport width | The app bar | At the foot of the screen |
|---|---|---|
| 960 pixels and up | the PIU SCORES wordmark linking to `/`, Menu, the search box with the mix pill in it (see SEARCH-013), and the avatar or "Sign in" (see NAV-009) | nothing |
| below 960 pixels | the wordmark, the mix pill, and the avatar or "Sign in" | the bottom nav |

#### Scenario: a phone
- **GIVEN** a visitor's browser is 390 pixels wide
- **WHEN** they open `/Charts`
- **THEN** the app bar shows the wordmark, the mix pill and "Sign in", but no Menu and no search box
- **AND** the bottom nav is at the foot of the screen

### Requirement: NAV-004 What each mix offers
A menu entry tied to a feature MUST be offered only on the mixes (see CATALOG-001) that have that feature, as the table
says, Titles on the mixes with titles (see TITLE-001), and every other entry MUST be offered on every mix. Leaving an
entry out MUST NOT stop its page from opening by address: which mix such a page then shows, and what it says for a mix
that cannot answer it, is stated by the current mix spec (see CURMIX-007, CURMIX-008). The same table MUST hold for the
bottom nav (see NAV-028) and the pages the search finds (see SEARCH-017).

| Mix in view | PUMBILITY, PUMBILITY Breakdown, Weekly Charts, Overview, Weekly & Daily, By the Numbers | Titles | Popularity, March of Murlocs, the Official part of Leaderboards, Phoenix Score Calculator, PUMBILITY Calculator |
|---|---|---|---|
| Phoenix, Phoenix 2 | yes | yes | yes |
| Rise, Rise Arcade | yes | yes | no |
| XX | no | yes | no |
| Prime 2 and every other older mix | no | no | no |

#### Scenario: a player on Rise
- **GIVEN** PlayerTwo is signed in and viewing Rise
- **WHEN** they open the menu
- **THEN** it offers PUMBILITY, My Sessions, Titles, My Recap, Weekly Charts and the PIU Scores part of Leaderboards
- **AND** it offers no Popularity, March of Murlocs, Official part of Leaderboards or Phoenix calculator

#### Scenario: a player on Prime 2
- **GIVEN** PlayerThree is signed in and viewing Prime 2
- **WHEN** they open the menu
- **THEN** My Progress holds Upload XX Scores, My Sessions and My Recap, and Leaderboards holds Rankings alone

### Requirement: NAV-006 Highlighted tournaments join Compete
The menu's Compete group MUST list, after its fixed entries, each tournament that is highlighted and is not a March of
Murlocs board, by its name, linking as the table says (which tournaments are highlighted: see TOURN-003), and the
search MUST find it by that name (see SEARCH-017). A change to which tournaments are highlighted MUST reach both within
75 minutes: they hold their list up to 15 minutes, over a tournament list held up to an hour.

| The tournament | Its entry links to |
|---|---|
| a stamina tournament | `/Tournament/Stamina/{its id}` |
| any other tournament with a link of its own | that link, in a new tab |
| any other tournament | `/Tournament/{its id}/Qualifiers` |
| a March of Murlocs board | no entry; it is reached through March of Murlocs |

#### Scenario: a highlighted stamina tournament
- **GIVEN** the stamina tournament "Example Stamina Cup" is highlighted
- **WHEN** a visitor opens the menu
- **THEN** the last entry under Compete is "Example Stamina Cup", linking to that tournament's stamina page

### Requirement: NAV-009 The avatar menu, or the sign-in link
A signed-in player MUST see their avatar at the right of the app bar, and pressing it MUST open a menu holding the
entries of the table, in this order, the maintainer's with Admin above Logout (see NAV-030). A visitor MUST see "Sign in" there instead, in words, linking to `/Login`. A new
avatar MUST show in the app bar from the next page they open, and at once on `/Account` when it is picked there. Which
avatar a player wears (see AVATAR-002), signing in and out (see SIGNIN-001, SIGNIN-011) and the pulse the avatar shows
during an import (see IMPORT-012) are not described here.

| Entry | Does |
|---|---|
| the player's avatar and name, over "Your page" | opens their player page, `/Player/{their id}` |
| Import Scores | opens the mix's importer (see NAV-024) |
| Account | opens `/Account` |
| Logout | signs them out |

#### Scenario: opening your own page
- **GIVEN** PlayerFive is signed in
- **WHEN** they open the avatar menu
- **THEN** it is headed by their avatar and "PlayerFive" over "Your page", linking to their player page
- **AND** below that it holds Import Scores, Account and Logout

### Requirement: NAV-010 Links that leave the site open a new tab
The Discord entry and a highlighted tournament's own link MUST open in a new tab, from the menu and from the search
alike, and everything else either one leads to MUST open in the same tab. The destination is told which site the visit
came from but never which page (see PAGE-017); what it shows is not described here.

#### Scenario: the Discord entry
- **GIVEN** a visitor is on `/TierLists`
- **WHEN** they choose Discord in the menu
- **THEN** the site's Discord server opens in a new tab
- **AND** `/TierLists` stays open in the first tab

### Requirement: NAV-012 The bottom nav marks where you are
The bottom nav MUST mark the slot for the page being shown: Home only on `/` itself, and every other slot on its own
address and every address under it, ignoring letter case, and Charts on `/Songs`, `/Artists`, `/StepArtists`, `/Mixes`
and every address under them as well. The mark MUST follow the page as the player moves between pages and goes back
and forward. While Menu's sheet is open Menu MUST be marked instead.

#### Scenario: a weekly chart's address
- **GIVEN** a visitor is viewing Phoenix
- **WHEN** they open `/weeklycharts`
- **THEN** the Weekly slot is marked
- **AND** no other slot is

### Requirement: NAV-016 The bottom nav slides away on scroll, and a page may dock actions above it or take the whole screen
Below 960 pixels wide, on every page, scrolling down more than 8 pixels, however slowly, MUST slide the bottom nav
away, but not while a finger is on the bar of mixes (see MIXKIT-008), and scrolling up more than 8 pixels or reaching
the top or the end of the page MUST bring it back; every page MUST open with the bottom nav shown. A page MUST be able
to put its own actions in a bar just above the bottom nav, which takes the foot of the screen while the bottom nav is
away, and MUST NOT add anything to the menus or the bottom nav. While a page takes the whole screen the app bar and
the bottom nav MUST be hidden at every width, and the page's own way back is the only way out. Weekly Charts (see
WEEKPAGE-002), the chart list (see CHLIST-019), the Chart Randomizer (see RAND-016) and a tournament's page (see
TDRAW-021) dock a bar there. Match mode is the one view that takes the whole screen: the Chart Randomizer's (see
RAND-030), left by "Back to the draw", and a tournament's (see TDRAW-025), left by the tournament's name.

#### Scenario: scrolling a long page
- **GIVEN** a player on a phone is at the top of `/ChartRandomizer`
- **WHEN** they scroll down 200 pixels
- **THEN** the bottom nav slides away
- **AND** the randomizer's own actions stay at the foot of the screen

#### Scenario: a slow finger
- **GIVEN** a player on a phone is at the top of a long page
- **WHEN** they draw it up 40 pixels, two at a time
- **THEN** the bottom nav slides away

### Requirement: NAV-017 The admin pages are for the maintainer
Every admin page MUST be for the maintainer alone. The menu and the avatar menu MUST lead there for the maintainer (see
NAV-030) and MUST NOT name one to anyone else, the bottom nav MUST NOT link to one, and the search MUST NOT find one for
anybody. Another viewer who opens one MUST be turned away as the table says.

| Admin page | A signed-in player who is not the maintainer | A visitor who has not signed in |
|---|---|---|
| `/Admin`, a part's page, a job's page and the database's page (see ADMIN-002, ADMIN-018, HEALTH-008) | is sent to the home page | cannot use it |
| `/Admin/BulkAddCharts` | is sent to the home page | cannot use it |
| `/Admin/OfficialLeaderboards` | is sent to the home page | cannot use it |
| `/Admin/PiuCenter` | is sent to the home page | cannot use it |
| `/Admin/Comments` | is sent to the home page | cannot use it |
| `/Admin/Translations` | is sent to the home page | cannot use it |
| `/Admin/Seasons` | is sent to the home page | cannot use it |
| `/Admin/Toggles` | is sent to the home page | cannot use it |
| `/Admin/CommunityTools` | is answered as an address no page has (see PAGE-009) | is answered as an address no page has |

#### Scenario: a player opens the admin home
- **GIVEN** PlayerOne is signed in and is not the maintainer
- **WHEN** they open `/Admin`
- **THEN** they are sent to the home page

### Requirement: NAV-022 My Recap is there for every signed-in player
My Recap MUST be offered to every signed-in player on every mix, whether or not they have a recap, and MUST lead to
their own newest one; what a player without a recap finds there is not described here (see DECK-023).

#### Scenario: a player without a recap
- **GIVEN** PlayerFourteen is signed in, viewing XX, and has no recap
- **WHEN** they open the menu
- **THEN** My Recap is under My Progress

### Requirement: NAV-023 The menu's groups, and what each viewer is offered
The menu MUST hold the groups and entries below, in this order, each shown to the viewers the table names and on the
mixes NAV-004 says, and an entry MUST link to its page; a page's own spec says who may use it once there. A visitor who
has not signed in MUST also find "Sign in" at the end of My Progress, over "For PUMBILITY, sessions and imports",
linking to `/Login`. The maintainer's menu has one group more, Admin (see NAV-030). A group or a part left without an
entry MUST NOT be shown. The strip MUST stand under the groups,
without a heading on a desktop and headed "Community" in the sheet (see NAV-029).

| Group | Entry | Goes to | Shown to |
|---|---|---|---|
| Songs & Charts | Tier Lists | `/TierLists` | everyone |
| Songs & Charts | Charts | `/Charts` | everyone |
| Songs & Charts | Songs | `/Songs` | everyone |
| Songs & Charts | Song Artists | `/Artists` | everyone |
| Songs & Charts | Step Artists | `/StepArtists` | everyone |
| Songs & Charts | Mixes | `/Mixes` | everyone |
| Songs & Charts | Popularity | `/OfficialLeaderboards/Popularity` | everyone |
| Songs & Charts | Chart Randomizer | `/ChartRandomizer` | everyone |
| Calculators | Phoenix Score Calculator | `/PhoenixCalculator` | everyone |
| Calculators | PUMBILITY Calculator | `/PumbilityCalculator` | everyone |
| Calculators | Lifebar Calculator | `/LifeCalculator` | everyone |
| My Progress | PUMBILITY | `/Pumbility` | signed-in players |
| My Progress | PUMBILITY Breakdown | `/Pumbility/Breakdown` | signed-in players |
| My Progress | Import Scores, or Upload XX Scores on a mix that keeps letter-grade scores | the mix's importer (see NAV-024) | signed-in players |
| My Progress | My Sessions | `/Player/{their id}/Sessions` | signed-in players |
| My Progress | Titles | `/Titles` | everyone |
| My Progress | My Recap | `/Player/{their id}/Recap/2026` | signed-in players (see NAV-022) |
| Compete | Weekly Charts | `/WeeklyCharts` | everyone |
| Compete | Communities | `/Communities` | everyone |
| Compete, set in under Communities | the three communities the player belongs to that have the most members, World aside, the largest first | that community's leaderboard (see CBOARD-001) | signed-in players |
| Compete | March of Murlocs | `/MarchOfMurlocs` | everyone |
| Compete | Rivals | `/Rivals` | everyone |
| Compete | each highlighted tournament (see NAV-006) | that tournament's page | everyone |
| Leaderboards, under "PIU Scores" | Overview | `/Leaderboards` | everyone |
| Leaderboards, under "PIU Scores" | Rankings | `/Leaderboards/Rankings` | everyone |
| Leaderboards, under "PIU Scores" | Weekly & Daily | `/Leaderboards/Challenges` | everyone |
| Leaderboards, under "PIU Scores" | By the Numbers | `/Leaderboards/Numbers` | everyone |
| Leaderboards, under "Official" | This Week | `/OfficialLeaderboards` | everyone |
| Leaderboards, under "Official" | Rankings | `/OfficialLeaderboards/Rankings` | everyone |
| Leaderboards, under "Official" | Players | `/OfficialLeaderboards/Players` | everyone |
| Leaderboards, under "Official" | What It Takes | `/OfficialLeaderboards/WhatItTakes` | everyone |
| the strip | Community Tools | `/CommunityTools` | everyone |
| the strip | Discord | the site's Discord server | everyone |
| the strip | About | `/About` | everyone |

#### Scenario: a visitor on Phoenix 2
- **GIVEN** a visitor who has not signed in is viewing Phoenix 2
- **WHEN** they open the menu
- **THEN** My Progress holds Titles, then "Sign in", and nothing else

#### Scenario: a signed-in player on Phoenix 2
- **GIVEN** PlayerSix is signed in, viewing Phoenix 2, and belongs to World, to Chile and to Example Crew
- **WHEN** they open the menu
- **THEN** My Progress holds PUMBILITY, PUMBILITY Breakdown, Import Scores, My Sessions, Titles and My Recap
- **AND** Chile and Example Crew stand under Communities, and World does not

### Requirement: NAV-024 Import Scores goes to the mix's importer
The importer the menu and the avatar menu lead to MUST be `/UploadXXScores` on a mix that keeps letter-grade scores
(see CATALOG-002) and `/UploadPhoenixScores` on every other mix.

#### Scenario: the avatar menu on XX
- **GIVEN** PlayerThree is signed in and viewing XX
- **WHEN** they choose Import Scores in the avatar menu
- **THEN** `/UploadXXScores` opens

### Requirement: NAV-025 Menu and the search open one panel, and only one thing is open at a time
Menu and the search box MUST open the same panel, as the table says, always with the cursor in an empty search box. The
mix pill (see CURMIX-002) and the avatar (see NAV-009) MUST each open a menu of their own when pressed and close it when
pressed again. Opening one of the three MUST close the others, and pointing at one MUST NOT open it. What is open MUST
close on a press outside it, on following one of its links, and on Escape; with something typed in the search box,
Escape MUST empty the box first and close the panel only when pressed again. A dialog of the page that opens MUST close
the panel too. A tablet turned across 960 pixels with the panel open MUST show it in its other form (see NAV-026,
NAV-029), with what was typed.

| Press | The panel |
|---|---|
| Menu, in the app bar or in the bottom nav | opens, or closes when it is open |
| the search box | opens |
| Ctrl+K, or Cmd+K | opens, or closes when it is open |
| `/` | opens; pressed in any text box it types a slash and does nothing else |

#### Scenario: opening the menu while the mixes are open
- **GIVEN** a visitor on a desktop has opened the mix pill
- **WHEN** they press Menu
- **THEN** the panel is open, with the cursor in its search box, and the list of mixes is closed

#### Scenario: an announcement comes while somebody types
- **GIVEN** PlayerOne has the panel open with "gar" typed, and the page has an announcement they haven't seen
- **WHEN** the announcement opens
- **THEN** the panel is closed, and the announcement has the cursor

#### Scenario: a slash in a text box
- **GIVEN** a visitor on a desktop is typing in a text box of `/Charts`
- **WHEN** they press `/`
- **THEN** the text box holds a slash and the panel stays closed

### Requirement: NAV-026 The panel holds the search at its left and the menu at its right
From 960 pixels wide the panel MUST open under the app bar with what the search shows at its left (see SEARCH-014,
SEARCH-015) and the menu at its right in three columns - Songs & Charts over Calculators, My Progress over Compete, and
Leaderboards, and for the maintainer a fourth, Admin (see NAV-030) - above the strip. At the foot of its left side a signed-in player has the import (see MENUIMP-001). The
entry of the page the viewer is on MUST be marked, Tier Lists on every folder's address. While something is typed, the
menu MUST light up the entries of the pages and communities the search lists, and Tier Lists when it lists a folder,
and dim the rest; it MUST NOT move an entry, hide one or stop one from working.

#### Scenario: seeing where an answer lives
- **GIVEN** PlayerSix is signed in and viewing Phoenix 2
- **WHEN** they type "pumb"
- **THEN** PUMBILITY, PUMBILITY Breakdown and PUMBILITY Calculator are lit in the menu, and every other entry is dimmed

### Requirement: NAV-027 A light runs along the app bar until the next page is there
From the press on a link that opens another page of the site until that page is there, a light MUST run along the foot
of the app bar; a device that asks for less motion MUST get a light that stands still. A link that opens a new tab MUST
NOT start it.

#### Scenario: a slow page
- **GIVEN** a visitor on a slow connection has the panel open
- **WHEN** they press Tier Lists
- **THEN** the panel closes and the light runs along the app bar until `/TierLists` is there

### Requirement: NAV-028 The bottom nav's slots
Below 960 pixels wide the bottom nav MUST hold the slots the first table gives, in that order, however the screen is
held, and each MUST do what the second table says.

| Viewer | On a mix with PUMBILITY: Phoenix, Phoenix 2, Rise, Rise Arcade | On XX and every older mix |
|---|---|---|
| a signed-in player | Home, Tiers, Weekly, PUMBILITY, Menu | Home, Tiers, Charts, Menu |
| a visitor who has not signed in | Tiers, Weekly, Charts, Sign in, Menu | Tiers, Charts, Sign in, Menu |

| Slot | Does |
|---|---|
| Home | goes to `/` |
| Tiers | goes to `/TierLists` |
| Weekly | goes to `/WeeklyCharts` |
| PUMBILITY | goes to `/Pumbility` |
| Charts | goes to `/Charts` |
| Sign in | goes to `/Login` |
| Menu | opens the sheet (see NAV-029) |

#### Scenario: a signed-in player on Rise
- **GIVEN** PlayerTwo is signed in and viewing Rise on a phone
- **WHEN** they look at the bottom nav
- **THEN** it reads Home, Tiers, Weekly, PUMBILITY, Menu

#### Scenario: a visitor on XX
- **GIVEN** a visitor on a phone is viewing XX
- **WHEN** they look at the bottom nav
- **THEN** it reads Tiers, Charts, Sign in, Menu

### Requirement: NAV-029 Below 960 pixels the panel is one sheet
Below 960 pixels wide the panel MUST open as a sheet over the page, above the bottom nav, with "Back" and the search box
at its top and the cursor in the box, so a phone's keyboard comes up. Under them it MUST hold the table's parts, in
order, and while something is typed what the search finds (see SEARCH-015), with the import when it is what was looked
for, and nothing else. Every entry of the menu MUST be there, one press away, two side by side or three from 700 pixels
wide, each with its icon from 360 pixels. Scrolling the sheet while the box is empty MUST put the keyboard away, and
pressing the search box MUST bring it back. The sheet MUST close as NAV-025 says, and on "Back" and the phone's own Back
too, which MUST leave the player where they were on the page behind it. That page MUST NOT scroll while the sheet is
open.

| Order | Part |
|---|---|
| 1 | the import, for a signed-in player (see MENUIMP-001) |
| 2 | what an empty box shows (see SEARCH-014) |
| 3 | the menu's groups (see NAV-023), as My Progress, Songs & Charts, Compete, Leaderboards, Calculators, Community, and for the maintainer Admin (see NAV-030) |

#### Scenario: from the bottom nav to a page
- **GIVEN** PlayerOne is on `/Charts` on a phone
- **WHEN** they press Menu
- **THEN** the sheet opens with the cursor in its search box and the keyboard up
- **AND** every page of the menu is further down the same sheet

#### Scenario: typing on a phone
- **GIVEN** PlayerOne has the sheet open on a phone, with Phoenix 2 in view
- **WHEN** they type "pumb"
- **THEN** the sheet holds the answer PUMBILITY and the rows after it, and no menu group

### Requirement: NAV-030 The maintainer's way to the admin pages
The maintainer's menu MUST hold the group Admin, with Overview, which opens `/Admin`, and each part of the site in
ADMIN-002's order, and their avatar menu MUST hold Admin above Logout, on every page and at every width. Beside a part
MUST stand a mark when a trouble of HEALTH-004 reaches it and it doesn't go on without what stopped (see ADMIN-006), and
otherwise how many things wait in it; the avatar menu's Admin MUST say the state in one line, and the avatar MUST carry
a dot in the tone of the worst trouble. These come from what the site holds in memory since an admin page was last
opened and since anything crashed, and MUST NOT ask the database or anybody else for anything: with nothing held, the
entries stand without mark, number, line and dot. While an admin page is open, they MUST change with what it shows. None
of it, not even that it exists, MUST be sent to another viewer.

#### Scenario: a crash while the maintainer plays
- **GIVEN** `rollup-season-stats` crashed two minutes ago
- **WHEN** the maintainer opens `/WeeklyCharts`
- **THEN** their avatar carries a dot, and its menu says "Season ratings crashed" under Admin
- **AND** Ratings has a mark in the menu's Admin group

#### Scenario: another player
- **GIVEN** PlayerOne is signed in and is not the maintainer
- **WHEN** they open any page
- **THEN** nothing in what their browser receives names an admin page
