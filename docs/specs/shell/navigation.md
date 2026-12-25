---
prefix: NAV
claims:
  routes: [/Admin]
---
# Navigation - the app bar, the menu, the bottom nav and the admin home

## Purpose

Every page carries the same chrome: an app bar across the top with Menu, the PIU SCORES wordmark, the search box with
the mix pill in it, and the avatar menu or "Sign in"; and, at phone and tablet widths, a bottom nav with a More sheet
holding everything the bottom nav has no room for. Menu and the search box open one panel under the bar, with the
search at its left and every page at its right. What the menu offers depends on who is looking - a visitor who has not
signed in, a signed-in player, the maintainer - and on the mix in view. This spec states what each viewer is offered
and how the panel, the sheets and the bottom nav behave. What the search finds (see SEARCH-015), the mix pill and the
mix a page shows (see CURMIX-001, CURMIX-007), the import pulse on the avatar, and each destination page have specs of
their own. The menu links the site's Discord server; Discord's behavior is not described here.

The maintainer also has the admin home, `/Admin`: links to every admin page and the actions the maintainer starts
by hand. This spec states who may open an admin page, indexes each action by its button text to the feature whose
spec states what it does, and says which of them announce anything; how recurring jobs are parked and run by hand is
stated by the recurring jobs spec (see JOBS-003, JOBS-007).

## Requirements

### Requirement: NAV-001 Desktop widths get Menu and the search, narrower widths the bottom nav
Every page except the Welcome page (`/Welcome`, also served at `/Login`), a recap (see DECK-016), `/Privacy`, the error
page and the storybook (see STORY-004) MUST carry the app bar, holding what the table gives for the width, in order.
Below 960 pixels wide the page MUST carry the bottom nav, its More sheet and its search sheet too. The pages without
the app bar carry no bottom nav either.

| Viewport width | The app bar | At the foot of the screen |
|---|---|---|
| 960 pixels and up | Menu, the PIU SCORES wordmark linking to `/`, the search box with the mix pill in it (see SEARCH-013), and the avatar or "Sign in" (see NAV-009) | nothing |
| below 960 pixels | the wordmark, the mix pill, and the avatar or the sign-in link | the bottom nav |

#### Scenario: a phone
- **GIVEN** a visitor's browser is 390 pixels wide
- **WHEN** they open `/Charts`
- **THEN** the app bar shows the wordmark, the mix pill and the sign-in link, but no Menu and no search box
- **AND** the bottom nav is at the foot of the screen

### Requirement: NAV-004 What each mix offers
A menu entry tied to a feature MUST be offered only on the mixes (see CATALOG-001) that have that feature, as the table
says, Titles on the mixes with titles (see TITLE-001), and every other entry MUST be offered on every mix. Leaving an
entry out MUST NOT stop its page from opening by address: which mix such a page then shows, and what it says for a mix
that cannot answer it, is stated by the current mix spec (see CURMIX-007, CURMIX-008). The same table MUST hold for the
More sheet, the bottom nav (see NAV-011, NAV-013) and the pages the search finds (see SEARCH-017).

| Mix in view | PUMBILITY, PUMBILITY Breakdown, Weekly Charts, Overview, Weekly & Daily, By the Numbers | Titles | My Recap | Popularity, March of Murlocs, the Official part of Leaderboards, Phoenix Score Calculator, PUMBILITY Calculator |
|---|---|---|---|---|
| Phoenix | yes | yes | yes | yes |
| Phoenix 2 | yes | yes | no | yes |
| Rise, Rise Arcade | yes | yes | no | no |
| XX | no | yes | no | no |
| Prime 2 and every other older mix | no | no | no | no |

#### Scenario: a player on Rise
- **GIVEN** PlayerTwo is signed in and viewing Rise
- **WHEN** they open the menu
- **THEN** it offers PUMBILITY, My Sessions, Titles, Weekly Charts and the PIU Scores part of Leaderboards
- **AND** it offers no Popularity, March of Murlocs, Official part of Leaderboards or Phoenix calculator

#### Scenario: a player on Prime 2
- **GIVEN** PlayerThree is signed in and viewing Prime 2
- **WHEN** they open the menu
- **THEN** My Progress holds Upload XX Scores and My Sessions, and Leaderboards holds Rankings alone

### Requirement: NAV-006 Highlighted tournaments join Compete
The Compete groups of the menu and of the More sheet MUST list, after their fixed entries, each tournament that is
highlighted and is not a March of Murlocs board, by its name, linking as the table says (which tournaments are
highlighted: see TOURN-003), and the search MUST find it by that name (see SEARCH-017). A change to which tournaments
are highlighted MUST reach all of them within 75 minutes: they hold their list up to 15 minutes, over a tournament list
held up to an hour.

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

### Requirement: NAV-007 My Recap appears for a player who has a recap
My Recap MUST be offered only to a signed-in player who has a Phoenix Recap, and only on Phoenix. A recap a player has
newly been given MUST reach the menu within 30 minutes. What a recap holds is not described here (see RECAP-006).

#### Scenario: a player without a recap
- **GIVEN** PlayerFour is signed in, viewing Phoenix, and has no Phoenix Recap
- **WHEN** they open the menu
- **THEN** My Recap is not under My Progress

### Requirement: NAV-009 The avatar menu, or the sign-in link
A signed-in player MUST see their avatar at the right of the app bar, and pressing it MUST open a menu holding what the
table gives for the width, in this order. A visitor MUST see a link to `/Login` there instead: "Sign in" in words from
960 pixels wide, and an icon titled "Login" below that. A new avatar, and a GameTag an official import brings, MUST
show in the app bar from the next page they open; a GameTag changed any other way - a deletion request, its cancel, a
merge undone - MUST leave the old one showing until the next official import. Which avatar a player wears (see
AVATAR-002), signing in and out (see SIGNIN-001, SIGNIN-011) and the pulse the avatar shows during an import (see
IMPORT-012) are not described here.

| From 960 pixels wide | Below 960 pixels |
|---|---|
| the player's avatar and name over "Your page", which open their player page, `/Player/{their id}` | the player's name, followed by their GameTag in parentheses when they have one |
| Import Scores, which opens the mix's importer (see NAV-024) | Import Scores, which opens `/UploadPhoenixScores` |
| Account, which opens `/Account` | the same |
| Logout, which signs them out | the same |

#### Scenario: opening your own page
- **GIVEN** PlayerFive is signed in on a desktop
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

### Requirement: NAV-011 The bottom nav's slots
Below 960 pixels wide the bottom nav MUST hold the slots below, in this order, each shown as the table says.

| Slot | Does | Shown |
|---|---|---|
| Play | goes to `/` | to signed-in players |
| Tiers | goes to `/TierLists` | always |
| Weekly | goes to `/WeeklyCharts` | on a mix with a weekly board |
| Login | goes to `/Login` | to visitors who have not signed in |
| Communities | goes to `/Communities` | only when the screen is at least as wide as it is tall |
| Search | opens the search sheet (see NAV-015) | always |
| More | opens the More sheet (see NAV-013) | always |

#### Scenario: a visitor on XX
- **GIVEN** a visitor's phone is held upright and they are viewing XX
- **WHEN** they look at the bottom nav
- **THEN** it reads Tiers, Login, Search, More

#### Scenario: a visitor on Rise
- **GIVEN** a visitor's phone is held upright and they are viewing Rise
- **WHEN** they look at the bottom nav
- **THEN** it reads Tiers, Weekly, Login, Search, More

### Requirement: NAV-012 The bottom nav marks where you are
The bottom nav MUST mark the slot for the page being shown: Play only on `/` itself, and every other slot on its own
address and every address under it, ignoring letter case. The mark MUST follow the page as the player moves between
pages and goes back and forward.

#### Scenario: a weekly chart's address
- **GIVEN** a visitor is viewing Phoenix
- **WHEN** they open `/weeklycharts`
- **THEN** the Weekly slot is marked
- **AND** no other slot is

### Requirement: NAV-013 The More sheet holds its entries in groups
The More sheet MUST hold the groups below, in this order, then About on its own after them, each entry going where
NAV-023 says and shown to the viewers and on the mixes the menu has it for (see NAV-004), Overview on every mix. Import
Scores MUST be called that on every mix (see NAV-024). Every entry MUST appear in the sheet once, and every group MUST
always be shown.

| Group | Its entries, in order |
|---|---|
| My Progress | PUMBILITY, My Recap, My Sessions, Titles |
| Compete | Rivals, Weekly Charts, Chart Randomizer, March of Murlocs, the highlighted tournaments (see NAV-006) |
| Leaderboards, under "PIU Scores" | Overview, Weekly & Daily, By the Numbers |
| Leaderboards, under "Official" | This Week, Rankings, Players, Popularity, What It Takes |
| Community | Communities, Community Tools, Discord |
| Tools | Charts, Import Scores, Phoenix Score Calculator, PUMBILITY Calculator, Lifebar Calculator, Mix Changes |

#### Scenario: the Tools group for a signed-in player on Phoenix
- **GIVEN** PlayerOne is signed in and viewing Phoenix
- **WHEN** they open the More sheet's Tools group
- **THEN** it holds Charts, Import Scores, Phoenix Score Calculator, PUMBILITY Calculator, Lifebar Calculator and Mix Changes

### Requirement: NAV-014 The More sheet is a grid where there is room, sections where there is not
On a screen at least as wide as it is tall, or at least 700 pixels wide, the More sheet MUST show every group at once,
each entry one tap away. On a narrower, taller screen it MUST show only the group names and About, and choosing a
group MUST show that group's entries alone under a back bar naming the group; the back bar and Escape MUST return to
the group names. The sheet MUST switch between the two when the screen changes shape while it is open, and reopening
it MUST start from the group names.

#### Scenario: an upright phone
- **GIVEN** a player's phone is 390 pixels wide and held upright
- **WHEN** they open the More sheet and choose Compete
- **THEN** only Compete's entries are shown, under a back bar reading "Compete"

### Requirement: NAV-015 One sheet at a time, and the search sheet is ready to type
The More sheet and the search sheet MUST each open from their bottom nav slot and close when that slot is tapped
again, and opening one MUST close the other. An open sheet MUST close on a tap on the dimmed page behind it, on
choosing one of its links, on Escape - which MUST return focus to the slot that opened it, once Escape has brought
the More sheet back to its group names (see NAV-014) - and when the page moves to another address, but not when a
page only rewrites its own address. The search sheet MUST open at the top of the screen under the words "Find a
chart or player", with the cursor in its search box once the page's live connection is up. What the search finds is
stated by the site search spec (see SEARCH-002).

#### Scenario: opening search
- **GIVEN** a visitor on a phone is on `/TierLists` and its live connection is up
- **WHEN** they tap Search
- **THEN** the search sheet opens with the cursor in its search box

### Requirement: NAV-016 The bottom nav slides away on scroll, and a page may dock actions above it or take the whole screen
Below 960 pixels wide, on every page, scrolling down more than 8 pixels MUST slide the bottom nav away, and scrolling
up more than 8 pixels or reaching the top MUST bring it back; every page MUST open with the bottom nav shown. A page
MUST be able to put its own actions in a bar just above the bottom nav, which takes the foot of the screen while the
bottom nav is away, and MUST NOT add anything to the menus or the bottom nav. While a page takes the whole screen the
app bar and the bottom nav MUST be hidden at every width, and the page's own way back is the only way out. Import
Scores (see IMPORT-005), Weekly Charts (see WEEKLY-024) and the Chart Randomizer dock a bar there, and the Chart
Randomizer's Full screen (see TDRAW-013), left by its "Exit full screen", is the one view that takes the whole screen;
what the Chart Randomizer puts in its bar is stated in RAND-016.

#### Scenario: scrolling a long page
- **GIVEN** a player on a phone is at the top of `/ChartRandomizer`
- **WHEN** they scroll down 200 pixels
- **THEN** the bottom nav slides away
- **AND** the randomizer's own actions stay at the foot of the screen

### Requirement: NAV-017 The admin pages are for the maintainer
Every admin page MUST be for the maintainer alone, the menus, the sheets and the bottom nav MUST NOT link to one, and
the search MUST NOT find one: the maintainer opens the admin home by its address. Another viewer who opens one MUST be
turned away as the table says.

| Admin page | A signed-in player who is not the maintainer | A visitor who has not signed in |
|---|---|---|
| `/Admin` | is sent to the home page | cannot use it |
| `/Admin/BulkAddCharts` | is sent to the home page | cannot use it |
| `/Admin/OfficialLeaderboards` | is sent to the home page | cannot use it |
| `/Admin/PiuCenter` | is sent to the home page | cannot use it |
| `/Admin/Comments` | is sent to the home page | cannot use it |
| `/Admin/Translations` | is sent to the home page | cannot use it |
| `/Admin/Seasons` | is sent to the home page | cannot use it |
| `/Admin/Toggles` | is sent to the home page | cannot use it |
| `/Admin/CommunityTools` | sees "Admins only" and nothing else | sees "Admins only" and nothing else |

#### Scenario: a player opens the admin home
- **GIVEN** PlayerOne is signed in and is not the maintainer
- **WHEN** they open `/Admin`
- **THEN** they are sent to the home page

### Requirement: NAV-018 The admin home links every admin page
The admin home, titled "Admin", MUST link each admin page by the button below; what each page does is stated by the
requirement named beside it.

| Button | Opens | Stated by |
|---|---|---|
| PIU Center | `/Admin/PiuCenter` | PIUC-001 |
| Official Leaderboards | `/Admin/OfficialLeaderboards` | SWEEP-017 |
| Community Tools | `/Admin/CommunityTools` | REVIEW-001 |
| Reported comments | `/Admin/Comments` | CMOD-009 |
| Translations | `/Admin/Translations` | XLATE-015 |
| Seasons | `/Admin/Seasons` | SEASON-012 |
| Toggles | `/Admin/Toggles` | TOGGLE-004 |
| Bulk Add Charts, under Create Song | `/Admin/BulkAddCharts` | BULKADD-001 |

#### Scenario: opening the moderation queue
- **GIVEN** the maintainer is on `/Admin`
- **WHEN** they choose Reported comments
- **THEN** `/Admin/Comments` opens

### Requirement: NAV-019 The admin home's one-off actions
The admin home MUST offer the maintainer the actions below, each started by its button and confirmed with the
message the table gives. Rebuild Latest Sessions and Flush Stuck Score Batches MUST announce what they replay as the
table says, and every other action MUST announce nothing: no Discord post, no milestone and no delivery to a tool.
Three of the actions also run on their own as a recurring job, named in the table; when that job runs is stated by
the spec that claims it (see JOBS-001), and whether it is parked by JOBS-003. What each action changes is stated by the
requirement named beside it. The actions from Rebuild Latest Sessions down to Rebuild {mix} Speed tier list MUST
start their work in the background and confirm at once, before the work is done; Clear Cache, Cycle all credential
keys, the content lock and Update Chart MUST finish their work before the page answers.

| Button | Confirmed with | Announces | Also run by | Stated by |
|---|---|---|---|---|
| Clear Cache | no message | nothing | no job | CATALOG-013 |
| Rebuild Latest Sessions | "Rebuilding the latest session for every player." | each player's latest session again, as BATCH-014 says, which is not quite how it was first announced: its session card in their communities' Discord channels, and a delivery to each tool that receives their scores | no job | BATCH-014 |
| Flush Stuck Score Batches | "Announcing score batches that never fired, and replaying sessions whose batch is gone." | each score batch, sitting and import session it finds unannounced, as it would have been | `flush-overdue-score-batches` | BATCH-013 |
| Backfill Highlights | "Copying existing highlights into the new feed store." | nothing | no job | BIGWIN-014 |
| Backfill max combos | "Filling in the max combos that are missing. Nothing is announced." | nothing | no job | HISTORY-015 |
| Backfill stage break causes | "Re-solving what ended every judged stage break. Nothing is announced." | nothing | no job | HISTORY-014 |
| Reprocess step files | "Re-running step-chart enrichment from the archived corpus." | nothing | no job | STEPS-007 |
| Re-price {mix} ratings, one button per mix with PUMBILITY: Phoenix, Phoenix 2, Rise, Rise Arcade | "Re-pricing stored {mix} ratings. Nothing is announced." | nothing | no job | RATING-012 |
| Rebuild {mix} PUMBILITY tier lists, one button per mix with PUMBILITY | "Rebuilding the {mix} PUMBILITY tier lists. It takes a few minutes." | nothing | `process-pumbility-tier-list` | PMBTL-008 |
| Rebuild Hardmode charts, for Phoenix 2 | "Rebuilding the Hardmode charts, then every pool priced against them. It takes a few minutes." | nothing | `rebuild-hardmode-charts` | HMLIST-001 |
| Rebuild {mix} Speed tier list, for Phoenix and Phoenix 2 | "Rebuilding the {mix} Speed tier list. It takes a few minutes." | nothing | no job | SPEED-001 |
| Cycle all credential keys, under Credential security | "All saved credentials have been cleared." | nothing | no job | IMPORT-017 |
| Lock User and Unlock User, under Content Lock | "User locked" or "User unlocked" | nothing | no job | ACCOUNT-016, ACCOUNT-017 |
| Save, under Update Chart | "Chart saved" | nothing | no job | VIDEO-011 |

#### Scenario: re-pricing Rise
- **GIVEN** the maintainer is on `/Admin`
- **WHEN** they choose "Re-price Rise ratings"
- **THEN** the page says "Re-pricing stored Rise ratings. Nothing is announced."

#### Scenario: rebuilding the latest sessions
- **GIVEN** PlayerOne's latest session raised three scores, and their community Example Crew has a Discord channel that receives session cards (see FEEDS-010)
- **WHEN** the maintainer chooses Rebuild Latest Sessions
- **THEN** that channel receives PlayerOne's session card for those three scores again

### Requirement: NAV-020 Cycling the credential keys asks first
Cycle all credential keys MUST sit under Credential security beside the warning "Deletes every saved import password
on every device. Users re-enter on their next import. Use if you suspect a breach.", and choosing it MUST only offer
Cancel and "Yes, cycle all keys"; the keys MUST be cycled only on "Yes, cycle all keys", which is off while a cycle is
running, and Cancel MUST put the first button back without changing anything.

#### Scenario: the maintainer cancels
- **GIVEN** the maintainer has chosen Cycle all credential keys
- **WHEN** they choose Cancel
- **THEN** no saved import password is deleted
- **AND** Cycle all credential keys is shown again

### Requirement: NAV-021 Update Chart picks a chart of the mix in view
Update Chart MUST let the maintainer pick a song from the mix in view by typing part of its name, letter case
ignored - a name that matches exactly listed first, at most 100 offered - then one of that song's charts on that mix,
and MUST then show the chart's current video and channel name for editing; Save MUST set the chart's video and say
"Chart saved". What a chart's video is, and where it plays, is stated by the chart videos spec (see VIDEO-002).

#### Scenario: saving a chart's video
- **GIVEN** the maintainer has picked Iolite Sky D21 under Update Chart
- **WHEN** they save a video and a channel name for it
- **THEN** the page says "Chart saved"

### Requirement: NAV-023 The menu's groups, and what each viewer is offered
The menu MUST hold the groups and entries below, in this order, each shown to the viewers the table names and on the
mixes NAV-004 says, and an entry MUST link to its page; a page's own spec says who may use it once there. A visitor who
has not signed in MUST also find "Sign in" at the end of My Progress, over "For PUMBILITY, sessions and imports",
linking to `/Login`. A group or a part left without an entry MUST NOT be shown. The strip MUST stand under the groups,
without a heading.

| Group | Entry | Goes to | Shown to |
|---|---|---|---|
| Songs & Charts | Tier Lists | `/TierLists` | everyone |
| Songs & Charts | Charts | `/Charts` | everyone |
| Songs & Charts | Popularity | `/OfficialLeaderboards/Popularity` | everyone |
| Songs & Charts | Chart Randomizer | `/ChartRandomizer` | everyone |
| Songs & Charts | Mix Changes | `/MixChanges` | everyone |
| Calculators | Phoenix Score Calculator | `/PhoenixCalculator` | everyone |
| Calculators | PUMBILITY Calculator | `/PumbilityCalculator` | everyone |
| Calculators | Lifebar Calculator | `/LifeCalculator` | everyone |
| My Progress | PUMBILITY | `/Pumbility` | signed-in players |
| My Progress | PUMBILITY Breakdown | `/Pumbility/Breakdown` | signed-in players |
| My Progress | Import Scores, or Upload XX Scores on a mix that keeps letter-grade scores | the mix's importer (see NAV-024) | signed-in players |
| My Progress | My Sessions | `/Player/{their id}/Sessions` | signed-in players |
| My Progress | Titles | `/Titles` | everyone |
| My Progress | My Recap | `/Player/{their id}/PhoenixRecap` | signed-in players with a recap (see NAV-007) |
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
- **THEN** My Progress holds PUMBILITY, PUMBILITY Breakdown, Import Scores, My Sessions and Titles
- **AND** Chile and Example Crew stand under Communities, and World does not

### Requirement: NAV-024 Import Scores goes to the mix's importer
The importer the menu, the More sheet and, from 960 pixels wide, the avatar menu lead to MUST be `/UploadXXScores` on a
mix that keeps letter-grade scores (see CATALOG-002) and `/UploadPhoenixScores` on every other mix.

#### Scenario: the avatar menu on XX
- **GIVEN** PlayerThree is signed in and viewing XX on a desktop
- **WHEN** they choose Import Scores in the avatar menu
- **THEN** `/UploadXXScores` opens

### Requirement: NAV-025 Menu and the search open one panel, and only one thing is open at a time
From 960 pixels wide, Menu and the search box MUST open the same panel, as the table says, always with the cursor in an
empty search box. The mix pill (see CURMIX-002) and the avatar (see NAV-009) MUST each open a menu of their own when
pressed and close it when pressed again. Opening one of the three MUST close the others, and pointing at one MUST NOT
open it. What is open MUST close on a press outside it, on following one of its links, and on Escape; with something
typed in the search box, Escape MUST empty the box first and close the panel only when pressed again.

| Press | The panel |
|---|---|
| Menu | opens, or closes when it is open |
| the search box | opens |
| Ctrl+K, or Cmd+K | opens, or closes when it is open |
| `/` | opens; pressed in any text box it types a slash and does nothing else |

#### Scenario: opening the menu while the mixes are open
- **GIVEN** a visitor on a desktop has opened the mix pill
- **WHEN** they press Menu
- **THEN** the panel is open, with the cursor in its search box, and the list of mixes is closed

#### Scenario: a slash in a text box
- **GIVEN** a visitor on a desktop is typing in a text box of `/Charts`
- **WHEN** they press `/`
- **THEN** the text box holds a slash and the panel stays closed

### Requirement: NAV-026 The panel holds the search at its left and the menu at its right
From 960 pixels wide the panel MUST open under the app bar with what the search shows at its left (see SEARCH-014,
SEARCH-015) and the menu at its right in three columns - Songs & Charts over Calculators, My Progress over Compete, and
Leaderboards - above the strip. The entry of the page the viewer is on MUST be marked, Tier Lists on every folder's
address. While something is typed, the menu MUST light up the entries of the pages and communities the search lists,
and Tier Lists when it lists a folder, and dim the rest; it MUST NOT move an entry, hide one or stop one from working.

#### Scenario: seeing where an answer lives
- **GIVEN** PlayerSix is signed in and viewing Phoenix 2
- **WHEN** they type "pumb"
- **THEN** PUMBILITY, PUMBILITY Breakdown and PUMBILITY Calculator are lit in the menu, and every other entry is dimmed

### Requirement: NAV-027 A light runs along the app bar until the next page is there
From 960 pixels wide, from the press on a link that opens another page of the site until that page is there, a light
MUST run along the foot of the app bar; a device that asks for less motion MUST get a light that stands still. A link
that opens a new tab MUST NOT start it.

#### Scenario: a slow page
- **GIVEN** a visitor on a slow connection has the panel open
- **WHEN** they press Tier Lists
- **THEN** the panel closes and the light runs along the app bar until `/TierLists` is there
