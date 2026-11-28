---
prefix: HARDMODE
claims:
  routes: [/Pumbility/Hardmode]
---
# Hardmode - PUMBILITY over the charts almost nobody holds

## Purpose

Hardmode is a second PUMBILITY number on Phoenix 2: the same per-chart formula, summed over a player's best scores on
the week's Hardmode charts - the rarest slice of every folder, rebuilt each Sunday (see HMLIST-001) -
instead of over the whole record book. Every signed-in player has three Hardmode pools (All, Singles and Doubles), a
place on the Hardmode leaderboard beside the other PIU Scores players, and a list of which charts qualify, all on the
Hardmode tab of the PUMBILITY section at `/Pumbility/Hardmode`. The leaderboard has a second tab for players on the
official boards, priced from the mirrored chart boards. A per-player Hardmode switch, off for every account until the
player turns it on, decides whether Hardmode also shows on their sessions, their Discord session cards and the
highlight feeds; the number and the place are kept either way, and the Sessions page advertises Hardmode to a player
who has it off. The PUMBILITY section's header and tabs (see PMBPLAY-001), the week's chart list (see HMLIST-004),
the Discord card's lines (see CARD-018) and the highlights a session carries (see HILITE-014) each have their own spec.

## Requirements

### Requirement: HARDMODE-001 The Hardmode tab is a signed-in Phoenix 2 page
`/Pumbility/Hardmode` is the PUMBILITY section's `Hardmode` tab, a signed-in player's own and offered only while
their mix in view is Phoenix 2 (see PMBPLAY-001, PMBPLAY-002). It MUST show, in this order: the number (see
HARDMODE-003), the Hardmode switch row (see HARDMODE-014), the Hardmode leaderboard (see HARDMODE-005), "Titles, on
Hardmode" (see HARDMODE-009), "Your Hardmode pool" (see HARDMODE-010) and "Which charts qualify" (see HARDMODE-012).
Until the player's Hardmode record is priced the tab MUST show "Pricing your records against this week's Hardmode
charts." in their place.

#### Scenario: the tab's order
- **GIVEN** PlayerOne is signed in, their mix in view is Phoenix 2, and the week's Hardmode charts are built
- **WHEN** their Hardmode tab has been priced
- **THEN** it reads, top to bottom, the number, the Hardmode switch row, the Hardmode leaderboard, "Titles, on Hardmode", "Your Hardmode pool" and "Which charts qualify"

### Requirement: HARDMODE-002 A Hardmode pool is the best fifty qualifying charts
A player's three Hardmode pools on a mix MUST each be the sum of the fifty highest values among the player's personal
bests on the week's Hardmode charts (see HMLIST-004) that the pool takes, each best priced by the mix's PUMBILITY
per-chart formula (see PMBCALC-001) at its plate, or at the plate its score is expected to carry when it has none. A
broken best, a best with no score and a best priced at zero MUST NOT count. A pool MUST have no minimum size: a pool
holding three charts is the sum of those three. Each pool's held count MUST be the number of charts it sums, at most 50,
counted in that pool's own charts. A total MUST NOT be rounded before a page shows it.

| Pool | The charts it takes |
|---|---|
| All | the qualifying singles and doubles together |
| Singles | the qualifying singles |
| Doubles | the qualifying doubles |

#### Scenario: a short doubles pool beside a full combined one
- **GIVEN** PlayerTwo holds passes on 61 qualifying charts, 49 singles and 12 doubles
- **WHEN** their pools are priced
- **THEN** the All pool sums their 50 most valuable of the 61 and holds 50
- **AND** the Doubles pool sums all 12 doubles and holds 12

### Requirement: HARDMODE-003 The number is priced when the tab is read
The tab's number MUST be the selected pool's total (see HARDMODE-002) priced from the player's personal bests at the
moment the tab is read, against the week's Hardmode charts, and MUST show with two decimals under the line "The sum
of your 50 best-rated Hardmode charts." Beside it a pool picker MUST offer All, Singles and Doubles, each with its
own total; the pool picked is the PUMBILITY section's one saved pool (see PMBPLAY-005), and picking another MUST price
the tab again for it. Under the number one line MUST say how full the selected pool is.

| Selected pool holds | The line |
|---|---|
| 50 charts | "Your Hardmode pool is full. Nothing counts until it beats your fiftieth — a qualifying chart worth more replaces it and you keep the difference." |
| fewer than 50 | "Your Hardmode pool holds {held} of 50. Until it's full, every qualifying chart you play counts whole — there's no bar to beat yet." |
| nothing, because the Hardmode charts have never been built | the number is 0.00 and the line says it holds 0 of 50 |

#### Scenario: a pool of eleven
- **GIVEN** PlayerThree holds passes on eleven qualifying singles worth 1,520.40 together, and no qualifying doubles
- **WHEN** they open the Hardmode tab with Singles picked
- **THEN** the number reads 1,520.40
- **AND** the line under it says "Your Hardmode pool holds 11 of 50. Until it's full, every qualifying chart you play counts whole — there's no bar to beat yet."

### Requirement: HARDMODE-004 The stored totals follow every capture and every rebuild of the list
Every account's three Hardmode totals and held counts MUST be stored, priced as HARDMODE-002 says, and MUST change
only as the table says; the PIU Scores leaderboard and every place on it MUST read these stored totals.

| When | What happens to the stored totals |
|---|---|
| A batch of a player's saved scores is captured (see HILITE-001) | that player's three totals are priced again against the current list and written, even when they now price to nothing |
| The week's Hardmode charts are rebuilt for a mix | every account's totals on that mix are set to zero, then every account holding a qualifying best is priced again and written |
| The Hardmode charts have never been built, or the list is empty | nothing is written; the leaderboard stays as it was |
| Pricing an account fails during a capture | that account keeps its last stored totals, and the rest of the capture goes on |
| An account has no row of ratings on the mix (see RATING-001) | nothing is written for it, so it is not on the leaderboard |

#### Scenario: a score lost since the last rebuild
- **GIVEN** PlayerFour's only qualifying pass was taken back after their last capture, and their stored All total is 820.00
- **WHEN** the week's Hardmode charts are rebuilt
- **THEN** PlayerFour's stored All total is 0
- **AND** they are no longer on the PIU Scores leaderboard

### Requirement: HARDMODE-005 The PIU Scores leaderboard lists the players the viewer may see
The Hardmode leaderboard MUST open on its PIU Scores tab, over the pool selected on the tab, and MUST list every account
whose stored total on that pool is above zero, highest first, among public accounts and the viewer's own account,
whether or not the viewer's is public. Places MUST be numbered over the rows listed, from 1, and MUST be colored as a
place on a board is (see THEME-007). Each row MUST read as the table says, and the rows MUST mark the viewer, their
rivals and members of their communities the way every leaderboard row does (see VISIBLE-005). The board MUST NOT show a
player's ordinary PUMBILITY.

| Column | What it shows |
|---|---|
| # | the place |
| Player | the player's game tag, or their name when they have none, linking to their `/Player/{id}` page |
| Playstyle | the player's playstyle archetype, only when they have enough scores to have one (see RATING-014); hidden on screens 500 pixels wide or narrower |
| held | "{held} / 50", that pool's held count; hidden on screens 600 pixels wide or narrower |
| PUMBILITY | the stored total for that pool, with two decimals |

#### Scenario: a private account on its own board
- **GIVEN** the Phoenix 2 All pool stores 17,000 for public PlayerFive, 16,500 for private PlayerSix and 16,000 for private PlayerSeven
- **WHEN** PlayerSix opens the Hardmode tab
- **THEN** the PIU Scores tab lists PlayerFive in place 1 and PlayerSix in place 2
- **AND** PlayerSeven is not listed

### Requirement: HARDMODE-006 The standing line says where the viewer stands
Above the leaderboard a standing line MUST read "#{place} of {field}" and "PIU Scores · {pool} · {held} of 50 held",
where the field is the number of rows the viewer's own PIU Scores tab lists for that pool (see HARDMODE-005), the
place is one more than the number of those rows with a higher stored total, so equal totals share a place, and the
pool reads All, Singles or Doubles. The line MUST NOT show while the viewer has no stored total above zero on that
pool.

#### Scenario: no Hardmode number yet
- **GIVEN** PlayerEight holds no pass on a qualifying double
- **WHEN** they open the Hardmode tab with Doubles picked
- **THEN** no standing line is shown above the leaderboard

### Requirement: HARDMODE-007 The Official Boards tab lists board players
The Official Boards tab MUST list, over the selected pool, every board player not linked to a PIU Scores account at the
last rebuild of the week's Hardmode charts whose Hardmode total on that pool is above zero, highest first, with places
numbered from 1. A board player's three pools MUST be built as HARDMODE-002 builds them, from the board player's priced
charts (see RANKINGS-021) that are on the week's Hardmode charts, and MUST be written again, all at once, only when the
week's Hardmode charts are rebuilt. Each row MUST show the board player's tag in place of a player, the playstyle the
official rankings give them (see RANKINGS-006), and the same held and PUMBILITY columns as the PIU Scores tab, and a
board player whose tag has since been linked to an account MUST carry the linked mark only when that account is public.
A rival's tag MUST mark its row as a rival's. The tab MUST say "Official-board players. Their pools are rebuilt from the
mirrored chart boards, which only exist at level 20 and up — so a board player's Hardmode pool is level-20-plus by
construction."

#### Scenario: a board player who links between rebuilds
- **GIVEN** board player TAGNINE is on the Official Boards tab, and after the last rebuild TAGNINE was linked to private account PlayerNine
- **WHEN** a player opens the Official Boards tab
- **THEN** TAGNINE's row is still listed
- **AND** it carries no linked mark

### Requirement: HARDMODE-008 Find a player, ten rows a page
Either tab MUST list ten rows a page, with page buttons when there is more than one page. The "Find a player" box
MUST keep only the rows whose shown name or tag contains what was typed, ignoring letter case, keeping each row's
place, and typing or clearing it, or switching tabs, MUST return to the first page. A tab with no rows MUST say
"Nobody is on this board yet — it fills in after the first weekly rebuild."

#### Scenario: finding a rival
- **GIVEN** the PIU Scores tab lists 42 rows, one of them RivalTen in place 27
- **WHEN** the viewer types "rivalt" in "Find a player"
- **THEN** one row is listed, RivalTen in place 27

### Requirement: HARDMODE-009 Titles, on Hardmode asks the ladder of the Hardmode pool
Once the week's Hardmode charts have been built, the tab MUST show "Titles, on Hardmode" with the line "The same
ladders the Breakdown page draws, asked of your Hardmode pool instead of your whole record book.", drawing the one
Phoenix 2 PUMBILITY ladder of the selected pool (see TITLE-004) against its total, as the table says. It MUST NOT show a projection or
example charts, and MUST NOT show before the Hardmode charts have ever been built.

| Selected pool | Ladder | The rail shows |
|---|---|---|
| All | the PUMBILITY gem ladder | the title the total has reached, or "not started"; the next title and its threshold; what remains; "{next} asks" the next threshold ÷ 50; "Your charts average" the total ÷ the held count, 0 when nothing is held; past the top rung, a full bar and "nothing above this" |
| Singles | the singles ladder | the same, against the Singles total |
| Doubles | the doubles ladder | the same, against the Doubles total |

#### Scenario: a combined pool short of BRONZE
- **GIVEN** PlayerEleven's All total is 4,200.00 over 21 charts, below [P.B] BRONZE at 10,000
- **WHEN** they open the Hardmode tab with All picked
- **THEN** the rail reads "not started", with [P.B] BRONZE next and an ask of 200.00
- **AND** "Your charts average" reads 200.00

### Requirement: HARDMODE-010 Your Hardmode pool lists the charts in the number, banded by value
"Your Hardmode pool" MUST list the selected pool's charts - the ones HARDMODE-002 sums - grouped in the bands below by
how far each chart's value stands from the pool's mean, measured in the pool's standard deviations, a band with no
charts left out, highest value first within a band. Each chart MUST show its value with two decimals: in the card's
corner in Comfortable and Compact, where Compact also shows its letter grade in the other corner, and in a Value column
in Table, beside #, Song Name, Chart and My Score (see PEERS-021). The density MUST be remembered
(`Density__HardmodePool`), as MUST the collapsed bands (`HardmodePool__CollapsedTiers`). An empty pool MUST say "Nothing
in your Hardmode pool yet — every non-broken pass on a qualifying chart takes a slot."

| Band | Its charts' distance from the mean |
|---|---|
| Highest | 1.2 deviations above or more |
| High | 0.4 above or more, under 1.2 |
| Average | under 0.4 either side; every chart, when all are worth the same |
| Low | 0.4 below or further, under 1.2 below |
| Lowest | 1.2 below or further |

#### Scenario: a pool of equal charts
- **GIVEN** PlayerTwelve's Singles pool holds three charts, each worth 300.00
- **WHEN** they open the Hardmode tab with Singles picked
- **THEN** "Your Hardmode pool" shows one band, Average, holding the three charts

### Requirement: HARDMODE-011 The pool downloads as a picture
While "Your Hardmode pool" holds at least one chart, a Download button beside its densities MUST open the Download
image dialog (see DLIMG-001) for the pool's bands, each chart's tile carrying its value, under the header in the table.

| Part | It reads |
|---|---|
| Title | "Hardmode — {held} of 50", the pool's own held count |
| Line under it | "All pools", "Singles pool" or "Doubles pool", then the mix, then the date, joined by " · " |
| Signature | "Personalized for {game tag}", or the player's name when they have none |
| File | `Hardmode_{mix}_{pool}_{date}.png`, the pool being All, Single or Double and the date written year-month-day |

#### Scenario: downloading a Doubles pool
- **GIVEN** PlayerThirteen's Doubles pool holds 9 charts on 2026-11-27
- **WHEN** they download it
- **THEN** the picture is titled "Hardmode — 9 of 50" over "Doubles pool · Phoenix 2 · 2026-11-27"
- **AND** the file is named `Hardmode_Phoenix2_Double_2026-11-27.png`

### Requirement: HARDMODE-012 Which charts qualify, one folder at a time
"Which charts qualify" MUST open with "{count} charts — the rarest slice of every folder. The ones missing from your
pool come first: those are the visits worth making.", the count being how many charts the week's list holds, and MUST
show one singles or doubles folder at a time, picked from a folder picker with no CoOp folder, where a folder with
no qualifying chart is greyed and the arrows step over it. The folder MUST open as the table says and be remembered
(`Hardmode__Folder`). Under the picker a folder MUST say "{qualifying} of {size} charts in this folder qualify". A
folder at level 17 or below MUST carry the warning "Level 17 and below moves a lot. Only a player whose own fiftieth
chart is worth less than one of these can hold one at all, so this folder is decided by a small group — expect the
list to change substantially week to week as players join or their PUMBILITY climbs." A folder with nothing in the
list MUST say "This folder has nothing in the Hardmode list." The density MUST be remembered
(`Density__HardmodeCharts`), as MUST the collapsed sections (`Hardmode__CollapsedSections`).

| The folder it opens on | When |
|---|---|
| the folder remembered | it still holds a qualifying chart |
| Singles 21 | nothing is remembered, or the remembered folder emptied, and S21 holds a qualifying chart |
| the highest-level singles folder with a qualifying chart, or the highest doubles folder when no singles qualify | otherwise |

#### Scenario: a remembered folder that emptied
- **GIVEN** PlayerFourteen last looked at Doubles 15, and this week's list holds no D15 chart but does hold S21 charts
- **WHEN** they open the Hardmode tab
- **THEN** "Which charts qualify" opens on Singles 21

### Requirement: HARDMODE-013 A qualifying chart is not played, outside your 50, or in your pool
Each chart of the folder MUST be in one of three sections, in the order of the table, a section with no charts left out.
The folder's charts MUST be numbered from 1 rarest first - fewest weighted holds (see HMLIST-003) first, then by song
name ignoring letter case - and each section MUST list its charts in that order. Each card MUST say "held by nobody" or
"held by {players}", the chart's holders (see HMLIST-003), and its state, and the Table density MUST show the same as
#rarity, Song Name, Chart, My Score and held ("nobody" for none).

| Section | Its charts | Card border | State word |
|---|---|---|---|
| Not played yet | no pass counted on it in HARDMODE-002, a broken best included | none | "No Score Yet" |
| Scored, outside your 50 | a counted best that the selected pool does not sum, a chart of the other type included | green | "Scored, outside your 50" |
| In your Hardmode pool | a chart the selected pool sums | gold | "In your Hardmode pool" |

#### Scenario: a qualifying chart with only a broken run
- **GIVEN** PlayerFifteen's only score on a qualifying S22 is a broken 905,000
- **WHEN** they open the S22 folder in "Which charts qualify"
- **THEN** the chart is in "Not played yet" and reads "No Score Yet"

### Requirement: HARDMODE-014 The Hardmode switch is off until the player turns it on
Every account's Hardmode switch MUST start off, and only a signed-in player MUST be able to turn their own on or off,
in either of the two places the table names; the two MUST be one switch (`Universal__HardmodeOptIn`), turning it on
writing a value and turning it off clearing it, kept on the account (see ACCOUNT-014). A switch flipped MUST apply
from the next time a surface in HARDMODE-015 reads it.

| Where | Off | On |
|---|---|---|
| The row under the Hardmode tab's number | "**Hardmode is off for you.** Your number and board place are real either way — turn it on to see Hardmode on your sessions, your Discord cards and the highlight feeds." and a "Turn on Hardmode" button | "Hardmode is on. It shows on your sessions, your Discord cards and the highlight feeds." and a "Turn Off" button |
| `/Account`, the Profile tab's "Hardmode" switch (see ACCOUNT-007) | the switch off | the switch on |

#### Scenario: turning it on from the tab
- **GIVEN** PlayerSixteen has never touched the Hardmode switch
- **WHEN** they press "Turn on Hardmode" under their Hardmode number
- **THEN** the row reads "Hardmode is on. It shows on your sessions, your Discord cards and the highlight feeds."
- **AND** the Profile tab's "Hardmode" switch reads on

### Requirement: HARDMODE-015 The switch decides where Hardmode is shown, never what is counted
A player's Hardmode switch MUST decide whether the Hardmode facts of that player's scores are shown on the surfaces in
the table, read at the moment the table says: with it off, a surface MUST leave out the Hardmode fifty highlight with
its slot and gain (see HILITE-014), the three Hardmode milestones (see HILITE-015) and the Hardmode ladders drawn from
them (see HARDMODE-017), a score whose only highlight was Hardmode fifty reading as having none, and MUST leave
everything else as it is. A surface MUST read the switch of the player whose scores they are, never the viewer's, and a
switch that cannot be read MUST count as off. The switch MUST NOT change what is counted: the pools, the stored
totals, the leaderboard places, the Hardmode tab and the highlights and milestones a session keeps MUST be the same
whichever way it is set.

| Surface | Read | So a switch flipped later |
|---|---|---|
| The player's Sessions page, `/Player/{id}/Sessions` - the latest session in full and the cards of every one before it (see SESSION-020) | each time the page is shown | changes sessions already there, both ways |
| Their Discord session card (see CARD-018) | when the card is posted | leaves cards already posted as they went |
| The highlight feeds (see BIGWIN-006) | when the session's wins are kept | leaves wins already kept as they were |
| The Hardmode tab, the leaderboard, Suggested Charts' Hardmode filter (see SUGGEST-018), the difficulty glow | never | - |

#### Scenario: a visitor sees what the owner chose
- **GIVEN** public PlayerSeventeen has Hardmode off, and their latest session moved their All pool
- **WHEN** PlayerEighteen, who has Hardmode on, views that session
- **THEN** no Hardmode milestone, mark or ladder is shown on it

#### Scenario: turning it on after a session
- **GIVEN** PlayerNineteen had Hardmode off when last night's session was captured and posted
- **WHEN** they turn Hardmode on and open their Sessions page
- **THEN** last night's session shows its Hardmode milestones and marks
- **AND** its Discord card stays as it was posted

### Requirement: HARDMODE-016 The Sessions page advertises Hardmode once, to a player who has it off
At the top of a player's own Sessions page the Hardmode banner MUST show only when all of these hold: the viewer is
signed in and owns the page, their mix in view is Phoenix 2, their Hardmode switch is off, and they have never
dismissed the banner (`Sessions__HardmodeBannerDismissed`). It MUST read "Hardmode: PUMBILITY on the charts nobody
plays", "The same formula, priced over the rarest slice of every folder — the charts almost nobody holds in a top 50.
The list is rebuilt every Sunday.", the facts in the table, and "Hardmode is off for you, so it stays out of your
sessions and Discord cards. Your Hardmode scores are counted either way.", with a "See Hardmode" button to
`/Pumbility/Hardmode`. Its × MUST hide it for good on that account, and turning the switch on MUST retire it too.

| The owner | Facts |
|---|---|
| holds a stored All total above zero | the total as a whole number, "Hardmode PUMBILITY"; "{held} of 50", "charts held"; "#{place} of {field}", "on the board": the place their row is numbered on their own All leaderboard and the rows it lists (see HARDMODE-005), so a tie is numbered as the leaderboard numbers it rather than shared as in HARDMODE-006 |
| holds none | the week's qualifying chart count, "charts qualify this week"; the number of rows their All leaderboard lists, "players on the board" |

#### Scenario: an owner on the board
- **GIVEN** PlayerTwenty has Hardmode off, a stored All total of 3,412.75 over 18 charts, and stands in place 57 of 240 on their All leaderboard
- **WHEN** they open their own Sessions page on Phoenix 2
- **THEN** the banner reads 3,413 Hardmode PUMBILITY, 18 of 50 charts held, and place 57 of 240 on the board

### Requirement: HARDMODE-017 A session's Hardmode ladders stand apart, with their own pointer
Where the session a Sessions page shows in full is on Phoenix 2, moved one of the player's Hardmode pools, and the
player's Hardmode switch is on (see HARDMODE-015), it MUST show a "Hardmode
ladders" group of its own, never under "Titles you're working on", with one bar per pool that moved, as the table
says. Under the bars a pointer MUST read "These ladders are priced against Hardmode charts only." with the link "What
is Hardmode?" to `/Pumbility/Hardmode`, and its × MUST hide that pointer for good, remembered
(`Sessions__HardmodePointerDismissed`) apart from every other pointer.

| Part | What it shows |
|---|---|
| Scope | [P.B] for All, [S] for Singles, [D] for Doubles |
| Title | the next rung of that pool's Phoenix 2 ladder above where the pool ended, or the top rung once it is cleared |
| Percents | where the pool was and where it ended, between the rung below and that next rung, as whole percents, "was → now" |
| Caption | "{now} of {threshold} rating", both whole numbers |
| Several captures in one session | the bar runs from the earliest capture's start to the latest's end |

#### Scenario: a combined pool climbing toward its first rung
- **GIVEN** PlayerTwentyOne has Hardmode on, and a session moved their All pool from 4,000 to 5,000
- **WHEN** their Sessions page shows that session in full
- **THEN** a "Hardmode ladders" group shows one [P.B] bar toward [P.B] BRONZE, reading 40% → 50%
- **AND** the pointer "These ladders are priced against Hardmode charts only." sits under it
