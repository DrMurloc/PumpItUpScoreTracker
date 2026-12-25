---
prefix: COMPWID
---
# Compete widgets - Weekly Charts, Daily Step and the highlights feeds

## Purpose

Three home page widgets bring the competitive side of PIU Scores to a signed-in player's own page. Weekly Charts
lists this week's board with the player's place on each chart, Daily Step shows today's chart and its board, and the
highlights feed lists recent big wins from the player's communities, their rivals or both; the Add Widgets panel offers that
last widget twice, as Highlights feed and as Rivals feed. The boards, their places, recording a score and the full
leaderboards are the challenge specs' (see WEEKLY-009, WEEKLY-010, DAILY-005, DAILY-007, DAILY-010), and what a big
win is, which feed holds it and for how long are the big wins spec's (see BIGWIN-009, BIGWIN-010, BIGWIN-011,
BIGWIN-012); this spec says what each widget reads, how it draws it and how it is configured. How a home page is
built, sized and rearranged, how a widget is added, renamed or removed, the sizes and mixes each type takes (see
HOME-009) and when it reloads (see HOME-019), belong to the home page's own spec.

## Requirements

### Requirement: COMPWID-001 The four cards under Compete, and the feed's two names
The Add Widgets panel MUST list under Compete the cards in the table, in its order, each adding the widget the table
names, on the mixes and in the sizes HOME-009 gives it. Unless the player renamed it, a highlights feed MUST carry the
title Rivals feed while its community half is off and its rivals half on, and Highlights feed otherwise, in the page's
language.

| Card | Its description | The widget it adds |
|---|---|---|
| Weekly Charts | "This week's board and your placements." | Weekly Charts |
| Highlights feed | "Recent big wins from the communities you pick." | the highlights feed, its community half on |
| Rivals feed | "Recent big wins from the players you rival." | the highlights feed, its rivals half alone |
| Daily Step | "Today's shared chart, plus a weekly Limbo Day." | Daily Step |

#### Scenario: a Rivals feed in Spanish
- **GIVEN** PlayerOne added a Rivals feed, never renamed it, and their page is written in Spanish
- **WHEN** they open the home page
- **THEN** the widget's title reads "Feed de rivales"

### Requirement: COMPWID-002 The mix each widget reads
Each widget's `Mix` setting MUST offer "Follow current mix" and the mixes the table gives it, and a widget MUST read
the mix it names, or the mix its home page shows when it follows the current mix (see HOME-006); the page's mix still
decides whether it renders (see HOME-012), and a chart it opens opens on the chart's own mix, which is the widget's
pinned mix when it has one (see DETAILS-002).

| Widget | The mixes its `Mix` setting offers |
|---|---|
| Weekly Charts, Daily Step | Phoenix, Phoenix 2, Rise and Rise Arcade |
| the highlights feed | Phoenix, Phoenix 2, Rise and Rise Arcade |

#### Scenario: a pinned Phoenix 2 board on a Phoenix page
- **GIVEN** PlayerTwo's Weekly Charts widget names Phoenix 2 and their home page shows Phoenix
- **WHEN** they open the home page
- **THEN** the widget lists the Phoenix 2 board

#### Scenario: a pinned Rise Arcade Daily Step on a Phoenix 2 page
- **GIVEN** PlayerTwo's Daily Step widget names Rise Arcade and their home page shows Phoenix 2
- **WHEN** they open the home page
- **THEN** the widget shows today's Rise Arcade chart

### Requirement: COMPWID-003 What brings new content in
Besides the loads HOME-019 gives every widget, each of the three MUST load again when its size changes. The highlights
feed takes neither of HOME-019's reloads, so a big win kept after it loaded MUST show only from its next load; what
Daily Step's own Record does to its board is DAILY-007's.

#### Scenario: a new big win waits for the next load
- **GIVEN** PlayerThree has their home page open with a Highlights feed
- **WHEN** a clubmate keeps a big win
- **THEN** the feed does not list it until PlayerThree's home page loads again

### Requirement: COMPWID-004 Which of the week's charts Weekly Charts lists
Weekly Charts MUST list the charts of the current board of its mix that the `Board` setting keeps, as the table says,
and a widget never configured MUST use Match my range. A chart the mix's catalog does not hold MUST NOT be listed.

| `Board` | The charts listed |
|---|---|
| Match my range, the default | for a player whose singles and doubles competitive levels on the mix are both 10 or more, the charts the board marks suggested for them (see WEEKLY-013); for anyone else, every chart |
| Custom | the singles, the doubles - the charts of the type that fills the mix's Doubles folder (see RATING-003), half-doubles on Rise - and the co-op charts, each only while its box is ticked; a single or double only when its level is from `Min` to `Max`, inclusive; a co-op chart whatever its level |
| All | every chart |

#### Scenario: a player below the calibration line
- **GIVEN** PlayerFour's singles competitive level is 14 and their doubles level 8, and their Weekly Charts widget uses Match my range
- **WHEN** they open the home page
- **THEN** the widget lists every chart on the board

#### Scenario: a custom doubles range
- **GIVEN** PlayerFour's Weekly Charts widget is Custom with only Doubles ticked, `Min` 20 and `Max` 24
- **AND** this week's board holds an S22, a D22, a D26 and a 2-player co-op chart
- **WHEN** they open the home page
- **THEN** the widget lists the D22 alone

#### Scenario: a custom doubles range on Rise
- **GIVEN** PlayerFour's Weekly Charts widget reads Rise and is Custom with only Doubles ticked, `Min` 20 and `Max` 24
- **AND** this week's Rise board holds an S22 and an HD22
- **WHEN** they open the home page
- **THEN** the widget lists the HD22 alone

### Requirement: COMPWID-005 The Weekly Charts settings
The Weekly Charts settings MUST offer `Mix` (see COMPWID-002) and `Board` - "Match my range", "Custom" or "All" - and,
while Custom is chosen, the boxes Singles, Doubles and CO-OP, each ticked at first, and `Min` and `Max`, each from 1 to
29, starting at 1 and 29. Saving with no box ticked MUST save Singles ticked, and a `Min` of 1 or a `Max` of 29 MUST be
saved as no limit on that side.

#### Scenario: saving with every box cleared
- **GIVEN** PlayerFive chose Custom and cleared Singles, Doubles and CO-OP
- **WHEN** they save the settings
- **THEN** the widget lists the board's singles, and its settings show Singles ticked

### Requirement: COMPWID-006 What each Weekly Charts row shows
Weekly Charts MUST list its charts in the board's order (see WEEKLY-004), each row with the chart's jacket, its
difficulty, its song name and a place column as the table says, the place being the one the chart's card shows (see
WEEKLY-009) and the count every entry on the chart; it MUST link to `/WeeklyCharts` as "See Leaderboards" above the
rows, and MUST read "New board soon." with no rows when it lists no chart.

| The chart | Its place column |
|---|---|
| holds no entry | "—", dimmed |
| holds entries, none of them the player's | "-/{entries}", dimmed |
| holds the player's entry | "{place}/{entries}", colored by the place's share of the entries (see THEME-007) |

#### Scenario: a chart the player leads
- **GIVEN** eight players hold an entry on this week's S22, and PlayerSix's is first
- **WHEN** PlayerSix opens the home page
- **THEN** the S22 row's place column reads "1/8" in the top color of the scale

#### Scenario: a chart the player skipped
- **GIVEN** eight players hold an entry on this week's S21, none of them PlayerSix
- **WHEN** PlayerSix opens the home page
- **THEN** the S21 row's place column reads "-/8", dimmed

### Requirement: COMPWID-007 A Weekly Charts row opens the chart and its leaderboard
Outside the home page's edit mode, a Weekly Charts row MUST open the chart's details (see HOME-007), and its trophy
button, "See Leaderboards", MUST open the chart's current-week leaderboard in a dialog: every entry on the chart, in the
order and with the numbering of a chart's full leaderboard (see WEEKLY-009), each row marked as VISIBLE-005 says, a
row whose entry carries a photo with 📷 linking to it, and "No entries yet." when there is none. That dialog MUST NOT
offer Relevant players, mark an imported entry with ✔, or show the trust-mark legend. In edit mode the trophy button
MUST NOT show, and the row opens nothing (see HOME-007).

#### Scenario: an imported entry in the widget's leaderboard
- **GIVEN** PlayerSeven's S23 entry came from an official import, and PlayerEight's S23 entry was recorded with a photo
- **WHEN** PlayerSeven opens the S23 leaderboard from their Weekly Charts widget
- **THEN** PlayerEight's row carries 📷
- **AND** PlayerSeven's row carries no ✔

### Requirement: COMPWID-008 What Daily Step shows of today's chart
Daily Step MUST show today's chart of its mix's board - its jacket, its difficulty and its song name - which outside
edit mode MUST open the chart's details (see HOME-007), and above it "Limbo Day: lowest passing score wins!" on a
Limbo Day (see DAILY-004). With no board drawn, or a chart the mix's catalog does not hold, the widget MUST read
"Today's Step posts at midnight." and nothing else, and a board with no entry that places MUST read "No entries yet."
under the chart.

#### Scenario: the first day of a mix's Daily Step
- **GIVEN** Phoenix 2 has never had a Daily Step board
- **WHEN** PlayerNine opens a home page whose Daily Step widget reads Phoenix 2
- **THEN** the widget reads "Today's Step posts at midnight."

### Requirement: COMPWID-009 Daily Step's board at each size
Daily Step MUST list the board's entries in the order and with the numbering of the full board (see DAILY-010), each
place colored by its share of the listed entries (see THEME-007) and each row marked as VISIBLE-005 says, as the table
gives for its size.

| Size | The board shows |
|---|---|
| 1x1 | the first three rows, each with its place, the player's name and "PG" for a Perfect Game or else the score's letter grade, with the score on hover and "—" filling a place nobody holds; beside them "You" with "#{place}" and "{grade} · {score}", or, with no row of the player's, "Not played" and "{n} on the board" |
| 1x2 and 1x3 | up to the first 50 rows, each with its place, the player, the letter grade, marked when broken, and the score; then, while the player has a row, "Your standing" and their row again |

#### Scenario: a tie for first
- **GIVEN** today's normal-day board holds two Perfect Games of 1,000,000, one of them PlayerTen's, and a 990,000
- **WHEN** PlayerTen opens a home page with a 1x1 Daily Step widget
- **THEN** the top three read 1, 1 and 3, both firsts in the top color of the scale
- **AND** PlayerTen's side reads "#1"

#### Scenario: a broken run on Limbo Day
- **GIVEN** today is Limbo Day, and PlayerEleven's only entry is 580,000, broken
- **WHEN** PlayerEleven opens a home page with a 1x1 Daily Step widget
- **THEN** their side reads "Not played"

### Requirement: COMPWID-010 Daily Step's Record and See Leaderboards
While a board is drawn and the home page is not in edit mode (see HOME-007), Daily Step MUST carry two buttons in its
title bar: Record, which opens the widget's record dialog (see DAILY-007), and See Leaderboards, which opens today's
full board (see DAILY-010). With no board drawn the title bar MUST hold neither.

#### Scenario: a day without a board
- **GIVEN** PlayerTwelve's Daily Step widget reads "Today's Step posts at midnight."
- **WHEN** PlayerTwelve looks at the widget's title bar
- **THEN** it holds neither Record nor See Leaderboards

### Requirement: COMPWID-011 The highlights feed's settings
The highlights feed's settings MUST offer `Mix` (see COMPWID-002); under "Communities to include", a box for each
community the player is a member of, with "Leave all unchecked to follow your non-regional communities.", or "Join a
community to use this widget." when they are a member of none; and the switches "Include my own wins" and "Include my
rivals". A widget's settings MUST start as the table says for the entry it was added from, and saving the settings MUST
turn the community half on, so a Rivals feed saved from its settings becomes a Highlights feed.

| Setting | Highlights feed | Rivals feed |
|---|---|---|
| the community half | on | off |
| "Communities to include" | none ticked | none ticked |
| "Include my own wins" | on | on |
| "Include my rivals" | off | on |

#### Scenario: saving a Rivals feed's settings
- **GIVEN** PlayerThirteen added a Rivals feed and is a member of Example Crew
- **WHEN** they open its settings and save them unchanged
- **THEN** the widget's title reads Highlights feed
- **AND** it lists Example Crew's big wins beside their rivals'

### Requirement: COMPWID-012 Which big wins the highlights feed lists
The highlights feed MUST read the big wins of its mix from the halves that are on and list them by batch: at most 30
batches, newest first, a batch reached through both halves once; with neither half having anything to read, it MUST
list none.

| Half | What it reads |
|---|---|
| community, while on | the communities ticked, or with none ticked every community the player is a member of other than the country communities, World included; their feed as BIGWIN-009 and BIGWIN-011 say, its 30 newest batches, less the player's own while "Include my own wins" is off |
| rivals, while "Include my rivals" is on | the player's rivals feed (see BIGWIN-010), its 30 newest batches |

#### Scenario: own wins switched off
- **GIVEN** PlayerFourteen and PlayerFifteen each kept a big win today, both members of Example Crew, and PlayerFourteen's Highlights feed has "Include my own wins" off
- **WHEN** PlayerFourteen opens the home page
- **THEN** the feed lists PlayerFifteen's big win and not their own

#### Scenario: a rival who shares a community
- **GIVEN** PlayerSixteen holds PlayerSeventeen as a rival, both are members of Example Crew, and PlayerSeventeen kept one big win
- **WHEN** PlayerSixteen opens a Highlights feed with "Include my rivals" on
- **THEN** PlayerSeventeen's batch is listed once

### Requirement: COMPWID-013 How the highlights feed lays out
At 2x1, 3x1 and 4x1 the highlights feed MUST lay its big wins out as a strip of cards, each batch's cards behind its
winner's avatar and name, the player's own name in the theme's primary color, scrolled by the arrows "Scroll left"
and "Scroll right". At every other size it MUST list one row per batch: the winner's avatar and name, how long ago the
batch was announced as the table says, then each of its big wins on a line. In a row, a winner whose profile
is public MUST have their name open their `Sessions` page, at the session the batch came from when it names one.
Outside edit mode, a big win on a chart MUST open the chart's details (see HOME-007), in a row and on a card.

| How long ago | Shown as |
|---|---|
| under a minute | "now" |
| under an hour | whole minutes, "{n}m" |
| under a day | whole hours, "{n}h" |
| under seven days | whole days, "{n}d" |
| seven days or more | whole weeks, "{n}w" |

#### Scenario: a batch from three days ago
- **GIVEN** PlayerEighteen's batch was announced 3 days and 5 hours ago
- **WHEN** a clubmate opens a 2x2 Highlights feed
- **THEN** PlayerEighteen's row reads "3d"

### Requirement: COMPWID-014 How a big win on a chart reads
A big win on a chart MUST show the chart's jacket and difficulty and, in a row, its song name; its short caption, with
the full caption on hover; and the score as a whole number beside its letter grade on the feed's mix, or beside the
Perfect Game plate for a rare Perfect Game. A strip card's hover MUST read "{song} ({difficulty}) · {full caption}".
A big win on a chart the feed's mix does not hold MUST read "{difficulty} {song} · {full caption}" in a row, and as
🏅 with no words on a strip card. 1st, 2nd and 3rd MUST read the way the page's language writes them.

| Big win (see BIGWIN-002) | Short caption | Full caption |
|---|---|---|
| Rare Perfect Game | "💎 Rare PG" | "💎 only {share} have PG", the share as a percentage to at most one decimal |
| Top PUMBILITY score | "👑 #{place} PUMB" | "👑 #{place} PUMBILITY" |
| Among the best of your peers, at place 1 | "📊 #1" | "📊 #1 of all peers" |
| Among the best of your peers, below place 1 | "📊 Top {n}%" | "📊 top {n}% of peers", its place's share of the peers rounded up to a whole percent, at least 1 |
| Among the first passes in a folder | "🆕 {1st, 2nd or 3rd} · {difficulty}" | "🆕 {1st, 2nd or 3rd} pass in this folder" |

#### Scenario: a peer win
- **GIVEN** PlayerTwenty's S22 score is a big win among the best of their peers, at place 3 of 130 peer scores
- **WHEN** a clubmate opens a 2x2 Highlights feed
- **THEN** the score's caption reads "📊 Top 3%", with "📊 top 3% of peers" on hover

#### Scenario: a first pass on a Japanese page
- **GIVEN** PlayerTwenty's S22 score is a big win as the first pass in its folder, and a clubmate's page is in 日本語
- **WHEN** the clubmate opens a 2x2 Highlights feed
- **THEN** the score's caption reads "🆕 1位 · S22"

### Requirement: COMPWID-015 How the other big wins read
A big win that is not on a chart MUST read as the table says.

| Big win | In a row | On a strip card |
|---|---|---|
| Folder cleared (see BIGWIN-003) | "🎉 Cleared {folder}" | 🎉, the folder's difficulty and "Folder Cleared"; "🎉 Cleared {folder}" on hover |
| Folder progress, at a tier | "📈 {tier}% of {folder}" | 📈, the folder's difficulty and the same words; "🏅" on hover |
| Folder progress, at a grade | "📈 {folder} now {grade}" | as at a tier |
| a PUMBILITY level (see BIGWIN-005) | the level's badge and name, or "Level Up" when its level is not on the ladder; "Reached {level} · {PUMBILITY}" on hover, the PUMBILITY as a whole number | the same badge and name and hover |
| a title, a Hardmode title included (see BIGWIN-004, BIGWIN-006) | 🏅 and the title's name, in brackets unless it opens with one; a span of one ladder as "{lowest} → {the end of the highest that differs}" | 🏅 and the same words, on hover too |
| a Hardmode board place (see BIGWIN-006) | nothing | 🏅 and no words |

#### Scenario: a span of one ladder
- **GIVEN** PlayerNineteen's batch kept one big win from [S] ADVANCED LV.6 to [S] ADVANCED LV.8
- **WHEN** a clubmate opens a 2x2 Highlights feed
- **THEN** the big win reads "🏅 [S] ADVANCED LV.6 → 8"

### Requirement: COMPWID-016 The feed marks its rows only when it mixes both halves
A highlights feed whose community half and "Include my rivals" are both on MUST mark each row as VISIBLE-005 says,
reading a rival as a winner the rivals half brought and a community member as a winner the community half brought,
and MUST NOT mark any row as the player's own, so the player's own row, when the community half brings it, wears the
community mark. A feed with one half on, and every strip card, MUST mark no row.

#### Scenario: a community-only feed
- **GIVEN** PlayerTwentyOne's Highlights feed has "Include my rivals" off, and lists a big win of their rival PlayerTwentyTwo, a member of Example Crew
- **WHEN** PlayerTwentyOne opens the home page
- **THEN** PlayerTwentyTwo's row carries no mark

#### Scenario: a mixed feed
- **GIVEN** PlayerTwentyOne's Highlights feed has "Include my rivals" on, and lists that same big win
- **WHEN** PlayerTwentyOne opens the home page
- **THEN** PlayerTwentyTwo's row is split, red at the left and green at the right

### Requirement: COMPWID-017 An empty feed says what fills it
A highlights feed that lists no big win MUST read "No big wins yet" over "Rare PGs, big titles, and top scores from
your communities show up here.", whichever halves are on.

#### Scenario: a Rivals feed with no rivals
- **GIVEN** PlayerTwentyThree holds no rival
- **WHEN** they open a home page with a Rivals feed
- **THEN** the widget reads "No big wins yet" over "Rare PGs, big titles, and top scores from your communities show up here."
