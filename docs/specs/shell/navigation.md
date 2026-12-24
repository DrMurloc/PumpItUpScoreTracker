---
prefix: NAV
claims:
  routes: [/Admin]
---
# Navigation - the app bar, the menus, the bottom nav and the admin home

## Purpose

Every page carries the same chrome: an app bar across the top with the PIU SCORES wordmark, the menus, the search
box, the mix pill and the avatar menu or a sign-in link, and, at phone and tablet widths, a bottom nav with a More
sheet holding everything the bottom nav has no room for. What the menus offer depends on who is looking - a visitor
who has not signed in, a signed-in player, the maintainer - and on the mix in view: a link is left out only when the
thing it points at does not exist for that mix. This spec states what each viewer is offered and how the menus,
sheets and bottom nav behave. The search box (see SEARCH-001), the mix pill and the mix a page shows (see CURMIX-001,
CURMIX-007), the import pulse on the avatar, and each destination page have specs of their own. The Community menu
links the site's Discord server; Discord's behavior is not described here.

The maintainer also has the admin home, `/Admin`: links to every admin page and the actions the maintainer starts
by hand. This spec states who may open an admin page, indexes each action by its button text to the feature whose
spec states what it does, and says which of them announce anything; how recurring jobs are parked and run by hand is
stated by the recurring jobs spec (see JOBS-003, JOBS-007).

## Requirements

### Requirement: NAV-001 Desktop widths get the menus, narrower widths the bottom nav
Every page except the Welcome page (`/Welcome`, also served at `/Login`), a recap (see DECK-016), `/Privacy`, the
error page and the storybook (see STORY-004) MUST carry the app bar, holding in order the PIU SCORES wordmark linking
to `/`, the menus, the search box, the mix pill, and the avatar menu for a signed-in player or a sign-in link for a
visitor, with the menus and the search box shown only at the widths the table gives. Below 960 pixels wide the page
MUST carry the bottom nav, its More sheet and its search sheet in their place. The pages without the app bar carry no
bottom nav either.

| Viewport width | Menus and search box in the app bar | Bottom nav, More sheet and search sheet |
|---|---|---|
| 960 pixels and up | shown | not shown |
| below 960 pixels | not shown | shown |

#### Scenario: a phone
- **GIVEN** a visitor's browser is 390 pixels wide
- **WHEN** they open `/Charts`
- **THEN** the app bar shows the wordmark, the mix pill and the sign-in link, but no menus and no search box
- **AND** the bottom nav is at the foot of the screen

### Requirement: NAV-002 The menus and what each viewer is offered
The app bar's menus MUST hold the entries below, in this order, each shown to the viewers and on the mixes the table
names; a menu entry MUST link to its page, and a page's own spec says who may use it once there. A visitor who has not
signed in MUST be offered every entry shown to everyone - every entry but Home, Import Scores, PUMBILITY, My Recap and
My Sessions. The Leaderboards menu MUST hold two parts, headed "PIU Scores" and "Official", the second only on a mix
with official boards. Every menu MUST always be shown, even when the viewer and the mix leave one of them with no
entries.

| Menu | Entry | Goes to | Shown to | On the mix in view |
|---|---|---|---|---|
| Play | Home | `/` | signed-in players | every mix |
| Play | Tier Lists | `/TierLists` | everyone | every mix, below 1280 pixels wide (see NAV-003) |
| Play | Charts | `/Charts` | everyone | every mix |
| Play | Import Scores | the mix's importer (see NAV-005) | signed-in players | every mix |
| (top level) | Tier Lists | `/TierLists` | everyone | every mix, from 1280 pixels wide (see NAV-003) |
| My Progress | PUMBILITY | `/Pumbility` | signed-in players | a mix with PUMBILITY |
| My Progress | My Recap | `/Player/{their id}/PhoenixRecap` | signed-in players with a recap (see NAV-007) | Phoenix |
| My Progress | My Sessions | `/Player/{their id}/Sessions` | signed-in players | every mix |
| My Progress | Titles | `/Titles` | everyone | a mix with a title ladder |
| Compete | Rivals | `/Rivals` | everyone | every mix |
| Compete | Weekly Charts | `/WeeklyCharts` | everyone | a mix with a weekly board |
| Compete | Chart Randomizer | `/ChartRandomizer` | everyone | every mix |
| Compete | March of Murlocs | `/MarchOfMurlocs` | everyone | a mix with March of Murlocs |
| Compete | each highlighted tournament (see NAV-006) | that tournament's page | everyone | every mix |
| Leaderboards, PIU Scores | Overview | `/Leaderboards` | everyone | every mix |
| Leaderboards, PIU Scores | Weekly & Daily | `/Leaderboards/Challenges` | everyone | a mix with a weekly board |
| Leaderboards, PIU Scores | By the Numbers | `/Leaderboards/Numbers` | everyone | a mix with PUMBILITY |
| Leaderboards, Official | This Week | `/OfficialLeaderboards` | everyone | a mix with official boards |
| Leaderboards, Official | Rankings | `/OfficialLeaderboards/Rankings` | everyone | a mix with official boards |
| Leaderboards, Official | Players | `/OfficialLeaderboards/Players` | everyone | a mix with official boards |
| Leaderboards, Official | Popularity | `/OfficialLeaderboards/Popularity` | everyone | a mix with official boards |
| Leaderboards, Official | What It Takes | `/OfficialLeaderboards/WhatItTakes` | everyone | a mix with official boards |
| Community | Communities | `/Communities` | everyone | every mix |
| Community | Community Tools | `/CommunityTools` | everyone | every mix |
| Community | Discord | the site's Discord server, in a new tab | everyone | every mix |
| Tools | Phoenix Score Calculator | `/PhoenixCalculator` | everyone | a mix with the Phoenix calculators |
| Tools | PUMBILITY Calculator | `/PumbilityCalculator` | everyone | a mix with the Phoenix calculators |
| Tools | Lifebar Calculator | `/LifeCalculator` | everyone | every mix |
| Tools | Mix Changes | `/MixChanges` | everyone | every mix |
| Tools | About | `/About` | everyone | every mix |

#### Scenario: a visitor on Phoenix 2
- **GIVEN** a visitor who has not signed in is viewing Phoenix 2
- **WHEN** they open the My Progress menu
- **THEN** it holds Titles only

#### Scenario: a signed-in player on Phoenix 2
- **GIVEN** PlayerOne is signed in and viewing Phoenix 2
- **WHEN** they open the My Progress menu
- **THEN** it holds PUMBILITY, My Sessions and Titles

### Requirement: NAV-003 Tier Lists moves into Play below 1280 pixels
At 1280 pixels wide and up Tier Lists MUST be its own link in the app bar, between the Play and My Progress menus, and
MUST NOT appear in Play; below 1280 pixels it MUST appear as Play's second entry instead, and the app bar MUST NOT
show it on its own.

#### Scenario: a tablet in landscape
- **GIVEN** a visitor's browser is 1180 pixels wide
- **WHEN** they open the Play menu
- **THEN** it holds Tier Lists and Charts
- **AND** the app bar shows no Tier Lists link of its own

### Requirement: NAV-004 What each mix offers
A menu entry tied to a feature MUST be offered only on the mixes (see CATALOG-001) that have that feature, as the
table says, Titles on the mixes with titles (see TITLE-001), and every other entry MUST be offered on every mix.
Leaving an entry out MUST NOT stop its page from opening by address: which mix such a page then shows, and what it
says for a mix that cannot answer it, is stated by the current mix spec (see CURMIX-007, CURMIX-008). The same table
MUST hold for the More sheet and the bottom nav (see NAV-011, NAV-013).

| Mix in view | PUMBILITY | My Recap | Titles | Weekly Charts | March of Murlocs | Leaderboards, Official | Phoenix Score Calculator, PUMBILITY Calculator | Import Scores goes to |
|---|---|---|---|---|---|---|---|---|
| Phoenix | yes | yes | yes | yes | yes | yes | yes | `/UploadPhoenixScores` |
| Phoenix 2 | yes | no | yes | yes | yes | yes | yes | `/UploadPhoenixScores` |
| Rise, Rise Arcade | yes | no | yes | yes | no | no | no | `/UploadPhoenixScores` |
| XX | no | no | yes | no | no | no | no | `/UploadXXScores` |
| Prime 2 and every other older mix | no | no | no | no | no | no | no | `/UploadXXScores` |

#### Scenario: a player on Rise
- **GIVEN** PlayerTwo is signed in and viewing Rise
- **WHEN** they look over the menus
- **THEN** PUMBILITY, My Sessions, Titles, Weekly Charts and the PIU Scores part of Leaderboards are offered
- **AND** March of Murlocs, the Official part of Leaderboards and the two Phoenix calculators are not

#### Scenario: a player on Prime 2
- **GIVEN** PlayerThree is signed in and viewing Prime 2
- **WHEN** they open the Play menu
- **THEN** Import Scores goes to `/UploadXXScores`

### Requirement: NAV-005 Import Scores in the menus goes to the mix's importer, in the avatar menu always to the Phoenix one
Import Scores in the Play menu and in the More sheet MUST go to `/UploadXXScores` on a mix that keeps letter-grade
scores (see CATALOG-002) and to `/UploadPhoenixScores` on every other mix, and Import Scores in the avatar menu MUST
go to `/UploadPhoenixScores` on every mix. What `/UploadPhoenixScores` shows on a mix that keeps letter-grade scores
is stated by the current mix spec (see CURMIX-009).

#### Scenario: the avatar menu on XX
- **GIVEN** PlayerThree is signed in and viewing XX
- **WHEN** they choose Import Scores in the avatar menu
- **THEN** `/UploadPhoenixScores` opens

### Requirement: NAV-006 Highlighted tournaments join Compete
Compete and the More sheet's Compete group MUST list, after their fixed entries, each tournament that is highlighted
and is not a March of Murlocs board, by its name, linking as the table says (which tournaments are highlighted: see
TOURN-003). A change to which tournaments are highlighted MUST reach the menus within 75 minutes: the menus hold their
list up to 15 minutes, over a tournament list held up to an hour.

| The tournament | Its entry links to |
|---|---|
| a stamina tournament | `/Tournament/Stamina/{its id}` |
| any other tournament with a link of its own | that link, in a new tab |
| any other tournament | `/Tournament/{its id}/Qualifiers` |
| a March of Murlocs board | no entry; it is reached through March of Murlocs |

#### Scenario: a highlighted stamina tournament
- **GIVEN** the stamina tournament "Example Stamina Cup" is highlighted
- **WHEN** a visitor opens the Compete menu
- **THEN** its last entry is "Example Stamina Cup", linking to that tournament's stamina page

### Requirement: NAV-007 My Recap appears for a player who has a recap
My Recap MUST be offered only to a signed-in player who has a Phoenix Recap, and only on Phoenix. A recap a player has
newly been given MUST reach the menus within 30 minutes. What a recap holds is not described here (see RECAP-006).

#### Scenario: a player without a recap
- **GIVEN** PlayerFour is signed in, viewing Phoenix, and has no Phoenix Recap
- **WHEN** they open the My Progress menu
- **THEN** My Recap is not in it

### Requirement: NAV-008 A menu opens on a click, one at a time
Every menu in the app bar - the menus of NAV-002, the mix pill's and the avatar menu - MUST open when its name is
clicked and close when it is clicked again, and opening one MUST close any other. An open menu MUST close on a click
outside it, on choosing one of its entries, and on Escape, which MUST return focus to the menu's name. A menu MUST NOT
open on hover, and a menu that would run past the right edge of the window MUST shift left to stay inside it, never
past the left edge.

#### Scenario: opening a second menu
- **GIVEN** the Compete menu is open
- **WHEN** the visitor clicks Tools
- **THEN** Tools is the only menu open

### Requirement: NAV-009 The avatar menu, or the sign-in link
A signed-in player MUST see their avatar at the right of the app bar, and clicking it MUST open a menu headed by their
name - followed by their GameTag in parentheses when they have one - and holding Import Scores, Account (to
`/Account`) and Logout, which signs them out. A visitor MUST see a sign-in icon there instead, titled "Login" and
linking to `/Login`. A new avatar, and a GameTag an official import brings, MUST show in the app bar from the next
page they open; a GameTag changed any other way - a deletion request, its cancel, a merge undone - MUST leave the old
one showing until the next official import. Which avatar a player wears (see AVATAR-002), signing in and out (see
SIGNIN-001, SIGNIN-011) and the pulse the avatar shows during an import (see IMPORT-012) are not described here.

#### Scenario: a player with a GameTag
- **GIVEN** PlayerFive is signed in and their GameTag is EXAMPLE
- **WHEN** they open the avatar menu
- **THEN** it is headed "PlayerFive (EXAMPLE)"
- **AND** it holds Import Scores, Account and Logout

### Requirement: NAV-010 Links that leave the site open a new tab
The Discord entry and a highlighted tournament's own link MUST open in a new tab, and every other menu entry MUST
open in the same tab. The destination is told which site the visit came from but never which page (see PAGE-017);
what it shows is not described here.

#### Scenario: the Discord entry
- **GIVEN** a visitor is on `/TierLists`
- **WHEN** they choose Discord in the Community menu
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

### Requirement: NAV-013 The More sheet holds the menus' entries in groups
The More sheet MUST hold the groups My Progress, Compete, Leaderboards, Community and Tools, in that order, then About
on its own after them, holding the same entries as the menus of the same name for the same viewers and mixes (see
NAV-002, NAV-004), except as the table says. Every entry MUST appear in the sheet once, and every group MUST always be
shown.

| Entry | In the menus | In the More sheet |
|---|---|---|
| Home | Play | not in the sheet; the bottom nav's Play slot goes there |
| Tier Lists | Play or the app bar | not in the sheet; the bottom nav's Tiers slot goes there |
| Charts | Play | Tools, first |
| Import Scores | Play | Tools, after Charts |
| About | Tools | after every group |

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
Every admin page MUST be for the maintainer alone, and the menus, the sheets and the bottom nav MUST NOT link to one:
the maintainer opens the admin home by its address. Another viewer who opens one MUST be turned away as the table says.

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
| Backfill max combos | "Re-solving max combos from every judged score. Nothing is announced." | nothing | no job | HISTORY-013 |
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
