---
prefix: NAV
claims:
  routes: [/Admin]
---
# Navigation - the app bar, the menu, the bottom nav and the admin home

## Purpose

Every page carries the same chrome: an app bar across the top with the PIU SCORES wordmark, Menu, the search box with
the mix pill in it, and the avatar menu or "Sign in"; and, at phone and tablet widths, a bottom nav whose last slot is
Menu. Menu and the search box open one panel, with the search and every page in it: under the bar on a desktop, a sheet
over the whole page on a phone. What the menu offers depends on who is looking - a visitor who has not signed in, a
signed-in player, the maintainer - and on the mix in view. This spec states what each viewer is offered and how the
panel and the bottom nav behave. What the search finds (see SEARCH-015), the mix pill and the mix a page shows (see
CURMIX-001, CURMIX-007), the import pulse on the avatar, and each destination page have specs of their own. The menu
links the site's Discord server; Discord's behavior is not described here.

The maintainer also has the admin home, `/Admin`: links to every admin page and the actions the maintainer starts
by hand. This spec states who may open an admin page, indexes each action by its button text to the feature whose
spec states what it does, and says which of them announce anything; how recurring jobs are parked and run by hand is
stated by the recurring jobs spec (see JOBS-003, JOBS-007).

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
entries of the table, in this order. A visitor MUST see "Sign in" there instead, in words, linking to `/Login`. A new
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
address and every address under it, ignoring letter case. The mark MUST follow the page as the player moves between
pages and goes back and forward. While Menu's sheet is open Menu MUST be marked instead.

#### Scenario: a weekly chart's address
- **GIVEN** a visitor is viewing Phoenix
- **WHEN** they open `/weeklycharts`
- **THEN** the Weekly slot is marked
- **AND** no other slot is

### Requirement: NAV-016 The bottom nav slides away on scroll, and a page may dock actions above it or take the whole screen
Below 960 pixels wide, on every page, scrolling down more than 8 pixels, however slowly, MUST slide the bottom nav
away, and scrolling up more than 8 pixels or reaching the top or the end of the page MUST bring it back; every page
MUST open with the bottom nav shown. A page MUST be able to put its own actions in a bar just above the bottom nav, which takes the foot of the screen while the
bottom nav is away, and MUST NOT add anything to the menus or the bottom nav. While a page takes the whole screen the
app bar and the bottom nav MUST be hidden at every width, and the page's own way back is the only way out. Weekly
Charts (see WEEKPAGE-002), the Chart Randomizer (see RAND-016) and a tournament's page (see TDRAW-021) dock a bar
there. Match mode is the one view that takes the whole screen: the Chart Randomizer's (see RAND-030), left by "Back to
the draw", and a tournament's (see TDRAW-025), left by the tournament's name.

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
Every admin page MUST be for the maintainer alone, the menu and the bottom nav MUST NOT link to one, and the search
MUST NOT find one: the maintainer opens the admin home by its address. Another viewer who opens one MUST be turned away
as the table says.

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
| `/Admin/CommunityTools` | is answered as an address no page has (see PAGE-009) | is answered as an address no page has |

#### Scenario: a player opens the admin home
- **GIVEN** PlayerOne is signed in and is not the maintainer
- **WHEN** they open `/Admin`
- **THEN** they are sent to the home page

### Requirement: NAV-018 The admin home links every admin page
The admin home, titled "Admin", MUST link each admin page by the button below; what each page does is stated by the
requirement named beside it. It MUST also show the searches of the last 30 days (see SEARCH-028), and how many runs
crashed in the last seven days with the name and the time of the latest (see RUNLOG-002).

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
linking to `/Login`. A group or a part left without an entry MUST NOT be shown. The strip MUST stand under the groups,
without a heading on a desktop and headed "Community" in the sheet (see NAV-029).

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
Leaderboards - above the strip. At the foot of its left side a signed-in player has the import (see MENUIMP-001). The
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
| 3 | the menu's groups (see NAV-023), as My Progress, Songs & Charts, Compete, Leaderboards, Calculators, Community |

#### Scenario: from the bottom nav to a page
- **GIVEN** PlayerOne is on `/Charts` on a phone
- **WHEN** they press Menu
- **THEN** the sheet opens with the cursor in its search box and the keyboard up
- **AND** every page of the menu is further down the same sheet

#### Scenario: typing on a phone
- **GIVEN** PlayerOne has the sheet open on a phone, with Phoenix 2 in view
- **WHEN** they type "pumb"
- **THEN** the sheet holds the answer PUMBILITY and the rows after it, and no menu group
