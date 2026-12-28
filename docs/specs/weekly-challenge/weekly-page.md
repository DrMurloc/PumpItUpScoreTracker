---
prefix: WEEKPAGE
claims:
  routes: [/WeeklyCharts]
---
# The Weekly Charts page - one open board

## Purpose

`/WeeklyCharts` shows one chart's whole board at a time, with every other chart of the week one press or one swipe
away and the Daily Step as the last of them. Anyone can read it, and it opens on the board where something happened
last. Which charts a week has, how scores enter, how they are placed and what a finished week keeps are Weekly Charts'
rules (see WEEKLY-001), and the day's chart is the Daily Step's (see DAILY-001). How a deck of charts answers a
finger, a mouse and a keyboard is the same wherever there is one (see GAMELIB-027).

## Requirements

### Requirement: WEEKPAGE-001 One chart's whole board is open
`/WeeklyCharts` MUST show one board at a time and all of it: the chart's picture, difficulty and name, how many
players are on it, and a row for every entry with its place (see WEEKLY-009), the player, the score with its grade,
and its plate or Broken (see GAMELIB-001). On the current week a row MUST also say when its score came in (see
WEEKLY-026, LIB-009), or nothing when that isn't known, and carry a ✓ when the score came from an official import. The
reader's own row MUST be marked. The chart's name MUST open its details (see DETAILS-001) and a player's name their
page (see GAMELIB-003).

#### Scenario: nineteen players
- **GIVEN** 19 players have an entry on this week's S21
- **WHEN** a visitor opens its board
- **THEN** it says "19 players"
- **AND** it has 19 rows, from #1 down

### Requirement: WEEKPAGE-002 Every chart of the week is one press away
The page MUST hold every chart of the week beside the open board, in the order of WEEKLY-004 with the Daily Step last,
as one deck (see GAMELIB-027, GAMELIB-028). Each MUST say how many players are on it and the reader's place, and one
with nobody MUST be dark and say 0. The reel MUST lie in a bar over the bottom nav (see NAV-016), and a pull on that
bar, or a press on its tab, MUST bring up all charts by name. The ladder MUST stand left of the board, with the sides
the table gives and each chart's difficulty bubble at its inner end, where the two sides meet. From 600 to 960 pixels
wide the page's title, the ladder's heads and the ladder MUST keep their place and their size from the top of the page
to its end, also while the browser's own bar slides away, and only the board's side MUST scroll.

| Mix | Left | Right | Under them |
|---|---|---|---|
| Phoenix, Phoenix 2 | Singles | Doubles | the co-op charts, the Daily Step |
| Rise | Singles | H. Doubles | the Daily Step |
| Rise Arcade | Singles | Doubles | the Daily Step |

#### Scenario: an unfolded phone
- **GIVEN** this week has 36 charts, and today's Daily Step is drawn
- **WHEN** a visitor opens the page on a screen of 750 by 740 pixels
- **THEN** the ladder shows all 37 without scrolling, beside the open board

#### Scenario: a Hardmode chart in the ladder
- **GIVEN** this week's S24 is one of the week's Phoenix 2 Hardmode charts, and its D24 is one of its folder's most-held
- **WHEN** a visitor opens the page on a computer
- **THEN** the S24 bubble and the D24 bubble stand side by side in the middle of the ladder
- **AND** the first glows red and the second mint (see HMLIST-010)

#### Scenario: scrolling a long board on an unfolded phone
- **GIVEN** a board of 17 players is open on a screen of 750 by 653 pixels
- **WHEN** a visitor scrolls to the end of the page
- **THEN** the title, "Players", "Singles", "Doubles" and all 37 charts stand where they stood

### Requirement: WEEKPAGE-003 The whole week is in the first response
The first response MUST hold every board of the week with all its rows, and the month's boards (see WEEKPAGE-020).
Opening another chart MUST NOT load the page again or ask the server, whether or not the live connection is up, and a
reader that runs no script MUST find the week's boards one under the other. The response MUST carry the title "Weekly
Charts", the description "{n} Pump It Up challenge charts this week, a daily chart with live standings, and the monthly
PUMBILITY board." with this week's chart count, `/WeeklyCharts` as its canonical address whatever the query string, and
a list of the week's charts, each with its name and link, as structured data for search engines; its preview image is
the Daily Step's (see DAILY-015). Until the live connection is up a chart's name MUST lead to the chart's page.

#### Scenario: a crawler's view
- **GIVEN** this week's Phoenix 2 charts are drawn
- **WHEN** a crawler requests `/WeeklyCharts` without running scripts
- **THEN** the response has every chart's board with all its rows
- **AND** carries the same charts as a structured list

#### Scenario: with the connection down
- **GIVEN** PlayerOne has the page open, and their phone has just lost its signal
- **WHEN** they swipe to the next chart
- **THEN** its board opens

### Requirement: WEEKPAGE-004 Which board opens first
Where the address names no board, the page MUST open the one the table gives. An entry whose moment isn't known (see
WEEKLY-026) MUST count as the oldest, and of several from the same moment the one on a chart that suits the reader
(see WEEKLY-027) MUST win. On a finished week a tie, of two best places or of two full boards, MUST go to the board
with more players, and then to the first in the week's order (see WEEKLY-004).

| The page | It opens |
|---|---|
| this week, for a signed-in player who knows somebody with an entry | the newest entry of somebody they know (see WEEKPAGE-012) |
| this week, for any other signed-in player | the newest entry of anybody else on a chart that suits them |
| this week, for somebody signed out | the newest entry |
| this week, with no such entry | the first chart that suits the reader, or else the week's first |
| a finished week | the board the reader placed highest on, or else the one with the most players |

#### Scenario: early on Monday
- **GIVEN** this week's charts were drawn an hour ago, nobody has an entry yet, and PlayerTwo's singles and doubles levels are both 19.4
- **WHEN** PlayerTwo opens the page
- **THEN** the board of the first chart that suits them is open
- **AND** it says "First place is open"

#### Scenario: a rival has just played
- **GIVEN** PlayerFive holds PlayerSix as a rival, PlayerSix's score on this week's D22 came in an hour ago, and a stranger's on an S20 came in a minute ago
- **WHEN** PlayerFive opens the page
- **THEN** the D22's board is open

#### Scenario: two second places
- **GIVEN** in the week of 2026-11-16 PlayerFour was 2nd of 4 on Conflict D19 and 2nd of 7 on Conflict S20, and nowhere higher
- **WHEN** they open that week
- **THEN** the S20's board is open

### Requirement: WEEKPAGE-005 The address says what is open
The address MUST always say which board is open and which group is picked, so that a link, a reload and a bookmark open
the same, and following it MUST NOT add a step to the browser's history: Back leaves the page. The tabs and the chips
are links as LIB-017 asks, though a press on one loads no page. A chart in the deck isn't: its board is in the page
already. The address MUST be read as the table says, and a value the week doesn't have MUST be read as if it weren't
there.

| In the address | What opens |
|---|---|
| `?chart=s21`, `d20`, `hd21` or `coop3` | the board of the week's chart with that type and level, or for that many players |
| `?chart=daily`, `#daily` or `#history` | the Daily Step |
| `?week=2026-11-16` | the finished week that rotated on that date (see WEEKLY-012) |
| `?tab=latest` | the Latest (see WEEKPAGE-018) |
| `?tab=month` or `#monthly`, with `?type=Single`, `Double` or `CoOp` | the month, on that board (see WEEKPAGE-020) |
| `?type=` without the month's tab | the week, with that board of the month behind its tab |
| `?who=rivals`, `?who=country`, `?who=known` or `?community=Example Crew` | that group, picked (see WEEKPAGE-012) |
| `?pool=1` | "Charts not yet featured", over the board (see WEEKLY-017) |
| `?recorded=`, for the one load after a score was saved | the same board, with the score that was saved (see WEEKPAGE-022) |

#### Scenario: a link to a board
- **GIVEN** PlayerThree has this week's D20 open, and copies the address
- **WHEN** a visitor opens it
- **THEN** the D20's board is open

### Requirement: WEEKPAGE-006 Your row says what the next place takes
On the current week the reader's own row MUST say how many points more it needs to stand above the next place, which is
one more than the gap, and which place that is. In first place it MUST say how far ahead it is, where anybody is
behind, and nothing of a lead while the place is shared. On a board they aren't on, a row of theirs MUST stay at the
foot and say "You're not on it yet", or where their best would stand (see WEEKPAGE-016). While nobody is on the board,
or nobody from the group that's picked, there MUST be no such row.

#### Scenario: one place up
- **GIVEN** PlayerSeven is 7th on this week's S21 with 963,846, and 6th place has 968,693
- **WHEN** they open its board
- **THEN** their row says "4,848 to #6"

#### Scenario: in first place
- **GIVEN** PlayerOne leads this week's D18 with 996,000, and second place has 963,142
- **WHEN** they open its board
- **THEN** their row says "First by 32,858"

#### Scenario: a shared first place
- **GIVEN** PlayerOne and PlayerTwo share first place on this week's D18 with 996,000, and third place has 963,142
- **WHEN** PlayerOne opens its board
- **THEN** their row says nothing of a lead

### Requirement: WEEKPAGE-007 A chart nobody has played
A board of the current week with nobody on it MUST say "First place is open" (see GAMELIB-021), with Record for a
signed-in player.

#### Scenario: the first one to play it
- **GIVEN** nobody has an entry on this week's S18
- **WHEN** PlayerFour, who is signed in, opens its board
- **THEN** it says "First place is open", with Record

### Requirement: WEEKPAGE-008 The Daily Step is the last board
On the current week the last board MUST be today's Daily Step for the mix in view, with everybody who places on it
(see DAILY-005) and without the time a score came in. Its head MUST say "Daily Step", or on a Limbo Day "Limbo Day,
lowest pass wins", how many players are on it and the time left (see DAILY-017). On a Limbo Day the reader's row MUST
say how many points fewer it needs (see WEEKPAGE-006). Under it a signed-in player MUST find "Your last Daily Steps",
their 14 most recent kept placements on the mix (see DAILY-011), newest first, each with its day, chart, "#{place}",
"of {n}" and score, and nothing there when they have none. While no chart is drawn the week MUST have no Daily Step.

#### Scenario: a player who skipped days
- **GIVEN** PlayerThree placed on 20 days, the last of them 2 November
- **WHEN** they open the Daily Step on 23 November
- **THEN** "Your last Daily Steps" has 14 lines, 2 November first

### Requirement: WEEKPAGE-009 A finished week
A finished week MUST be the same page with the charts that had an entry, and MUST say "Finished" where the current one
says how long it has left. Its boards MUST NOT have the time a score came in, a ✓, what the next place takes or Record,
and it MUST NOT have the Daily Step or the Latest. Its month MUST say what the next place takes for as long as that
month is running (see WEEKPAGE-020).

#### Scenario: last week
- **GIVEN** the Phoenix 2 board rotated on Monday 2026-11-23, and 34 of its charts had an entry
- **WHEN** a visitor opens `/WeeklyCharts?week=2026-11-23`
- **THEN** the page has 34 charts and says "Finished"
- **AND** no board has Record

### Requirement: WEEKPAGE-010 Before the week's charts are drawn
While the current board of a mix that runs one holds no chart, the page MUST say "This week's charts post Monday at
midnight ET." and show no board, and the finished weeks MUST still be there to pick.

#### Scenario: a mix's first week
- **GIVEN** Rise Arcade has never had a weekly board
- **WHEN** a visitor opens `/WeeklyCharts` on Rise Arcade
- **THEN** it says "This week's charts post Monday at midnight ET."

### Requirement: WEEKPAGE-011 A reader who is missing something is told what
Under the rows of the open board of the current week each reader in the table MUST find their line, with a button that
leads there.

| The reader | The line | Leads to |
|---|---|---|
| signed out, on Phoenix and Phoenix 2 | "Sign in, and your place shows on every board. Your scores enter by themselves when you import them." | sign in |
| signed out, on Rise and Rise Arcade | "Sign in, and your place shows on every board." | sign in |
| signed in, with nobody in any group of WEEKPAGE-012 | "Rivals and the players of your communities stand out on every board." | `/Rivals` and `/Communities` |

#### Scenario: a visitor on Rise
- **GIVEN** a visitor who isn't signed in has Rise in view
- **WHEN** they open a board
- **THEN** the line under it says nothing about importing

### Requirement: WEEKPAGE-012 Only the people you pick
A signed-in reader MUST find a row of chips over the board, with "Everyone" picked at first and one more for each group
in the table that has anybody in it besides them, and no chips when none has. A pick MUST keep only the reader and that
group's players, on every board at once and without asking the server: placed again among themselves, each with the
place among everybody beside it, as "#12 overall", "2 of 19 players" in the board's head, and every number and place in
the deck counted among the group. The list of all charts by name MUST say how many charts the group or the reader is
on, as "Example Crew, 12 charts", without the Daily Step, and "36 charts", which is all of them, when they are on none.
While a group is picked no board MUST name anybody from outside it. An address that names a group the reader isn't in
MUST open with Everyone.

| Chip | Whom it keeps | In the address |
|---|---|---|
| "Rivals" | the players the reader holds as rivals | `?who=rivals` |
| a community's name, one chip for each user-created community the reader belongs to | its members | `?community=Example Crew` |
| the reader's country, "United States" for the United States of America | the public players whose account has the same country | `?who=country` |
| "People you know" | everybody the other chips keep | `?who=known` |

#### Scenario: one community
- **GIVEN** 19 players are on this week's S21, and PlayerSix and PlayerNine, 4th and 11th, are the only ones from Example Crew
- **WHEN** PlayerSeven, a member of Example Crew who isn't on it, picks "Example Crew"
- **THEN** the board has PlayerSix as #1 with "#4 overall" and PlayerNine as #2 with "#11 overall"
- **AND** its head says "2 of 19 players"

#### Scenario: somebody else's link
- **GIVEN** PlayerEight isn't a member of Example Crew
- **WHEN** they open `/WeeklyCharts?community=Example Crew`
- **THEN** Everyone is picked

### Requirement: WEEKPAGE-013 People you know stand out on every board
Each row MUST be marked as VISIBLE-005 says, and somebody who has no mark there, isn't private and is from the reader's
country MUST have the reader's flag after the name (see GAMELIB-003). The key under a board MUST name the signs that
are on it and on its scores from before, those behind "{n} more" too, and no others, and a group's own sign MUST be
left out while that group is picked. In the deck a chart MUST carry the sign of the closest person the reader knows on
it, a rival's before a community member's, and MUST NOT have a flag.

#### Scenario: a rival and a countryman on one chart
- **GIVEN** PlayerTwelve's rival PlayerThirteen and their countryman PlayerFourteen are both on this week's D18, and nobody else they know is
- **WHEN** PlayerTwelve opens the page
- **THEN** the D18 carries the rival's sign in the deck
- **AND** on its board PlayerThirteen's row is marked as a rival's and PlayerFourteen's name has the flag

#### Scenario: only a countryman on a chart
- **GIVEN** PlayerFourteen, from PlayerTwelve's country, is on this week's S17, and nobody else PlayerTwelve knows is
- **WHEN** PlayerTwelve opens the page
- **THEN** the S17 has no sign in the deck

### Requirement: WEEKPAGE-014 A chart nobody from the group is on
With a group picked, a chart that neither its players nor the reader is on MUST be switched off in the deck (see
GAMELIB-019). Its board, and its key when it's read aloud, MUST say "{group}: nobody yet", and the board how many
players everybody has there, with "Show everyone", or Record where nobody at all is on it. A pick MUST keep the open
chart open unless that switches it off, and then MUST open the board the table gives. Where the table gives none, the
open chart MUST stay.

| The page | A pick opens |
|---|---|
| this week | the newest entry of the group, or else of the reader, and the Daily Step when that is the only one they are on |
| a finished week | of the boards the group or the reader is on, the one the reader placed highest on, or else the one with the most players |

#### Scenario: a rival's absence
- **GIVEN** PlayerTwo's rivals have no entry on this week's S17, on which three players stand
- **WHEN** PlayerTwo picks "Rivals" and presses the S17
- **THEN** its board says "Rivals: nobody yet" and "Everyone: 3 players", with "Show everyone"

### Requirement: WEEKPAGE-015 A thin board has the best scores from before
Under a board of the current week with three entries or fewer, of the group that's picked if one is, a signed-in reader
MUST find "Best scores from before": the best passes on that chart of the people they know and may see (see
WEEKPAGE-012, VISIBLE-002) and their own, set before the week began by players who aren't on the board, highest first
(see GAMELIB-020). With a group picked they MUST be that group's and the reader's own. Where there are none, and nobody
is on the board or nobody from the group that's picked, it MUST say how many players have a score on the chart, as "{n}
players have a score on it from another week.", or nothing when nobody has. The Daily Step and a finished week MUST
have none of it.

#### Scenario: one entry and company
- **GIVEN** PlayerTen is the only one on this week's D25, and PlayerEleven, whom PlayerTen holds as a rival, passed it with 951,204 on 12 October
- **WHEN** PlayerTen opens the D25's board
- **THEN** PlayerEleven's 951,204 stands under "Best scores from before", with 12 October and no place

#### Scenario: a private stranger
- **GIVEN** PlayerFifteen is private, is from PlayerTen's country and shares nothing else with them
- **WHEN** PlayerTen opens the board of a chart PlayerFifteen has passed
- **THEN** PlayerFifteen isn't among the best scores from before

### Requirement: WEEKPAGE-016 Where your best would stand
On a board of the current week that a signed-in reader isn't on, and whose chart they have passed, their row MUST say
"Your best, {score}, would be #{place}", among the group that's picked if one is. Where they have no row (see
WEEKPAGE-006), their best MUST be among the scores from before alone (see WEEKPAGE-015). In the deck's list by name, a
chart that suits them (see WEEKLY-027) and that they aren't on MUST say "Your best would be #{place}" with its name.
The Daily Step MUST NOT say it.

#### Scenario: a best from October
- **GIVEN** PlayerTwelve's best on this week's D20 is 969,966, they have no entry on it, and one player there has more
- **WHEN** they open its board
- **THEN** their row says "Your best, 969,966, would be #2"

#### Scenario: on it already
- **GIVEN** PlayerTwelve leads this week's D15, which suits them
- **WHEN** they open the list of all charts by name
- **THEN** the D15 says nothing of where their best would be

### Requirement: WEEKPAGE-017 What just happened on a board
The head of a board MUST say how many of its players came in since yesterday began, counting days from 05:00 UTC, as
the first table says, and one line under the name MUST say what happened there last, with a face and how long ago (see
LIB-009). On the current week that line MUST be about the newest entry since yesterday of somebody the reader knows, or
else the newest entry, and MUST be about the reader when theirs is newer; on a board where no entry's moment is known,
as on the Daily Step, it MUST be about whoever is first, without how long ago. Its words MUST be the first of the
second table that are true, by today's places among the group that's picked, and what it says of the reader MUST be a
sentence of its own. An entry whose moment isn't known (see WEEKLY-026) MUST NOT count as new.

| The board | Its head |
|---|---|
| some of its players are new | "19 players, 7 since yesterday" |
| all of them are | "3 players, all since yesterday" |
| its only one is | "1 player, since yesterday" |
| none is | "19 players" |
| a group is picked | "2 of 19 players" |

| The player it's about | The line | When that's the reader |
|---|---|---|
| on a finished week with a group picked, the group's first | "QUARTERS came in #4", the place among everybody | "You came in #4" |
| on any other finished week, the winner | "QUARTERS won by 5,993", "shared first place with VELCRO" or "was the only one" | "You won by 5,993", "You shared first place with VELCRO" or "You were the only one" |
| was below the reader, or not there, when the reader was, and is above them now | "QUARTERS passed you" |  |
| is the next one behind the reader | "QUARTERS is 4,128 behind you" |  |
| shares first place with the reader | "You share first place with QUARTERS" |  |
| shares first place | "QUARTERS shares first place with VELCRO" | "You share first place with VELCRO" |
| is first, with others behind | "QUARTERS leads by 4,463" | "You lead by 4,463" |
| is alone on the board | "QUARTERS is the only one so far" | "You are the only one so far" |
| anything else | "QUARTERS came in #8" | "You came in #8" |

#### Scenario: passed
- **GIVEN** PlayerSeven's 963,846 has been on this week's S21 since Tuesday, and PlayerEight's was 961,000 until an hour ago
- **WHEN** PlayerEight's 965,310 comes in, and PlayerSeven, who holds them as a rival, opens the board
- **THEN** the line says "PlayerEight passed you", an hour ago

#### Scenario: ahead all along
- **GIVEN** PlayerNine was above PlayerSeven on this week's S21 before they improved their score an hour ago
- **WHEN** PlayerSeven opens the board
- **THEN** the line doesn't say that PlayerNine passed them

### Requirement: WEEKPAGE-018 The Latest
On the current week the page MUST have a tab "Latest" with the week's entries, newest first, under "Today", "Yesterday"
and then the day's name (see LIB-009), whose entries the table says. Each MUST show the player, the chart, the score,
the place it has now and how long ago it came in, and a press MUST open its board with that row lit. "First on it",
"Took first place" and "Passed you" MUST stand in for the place when they were true as it came in, and one that only
shared first place MUST say its place. Entries of one player within 15 minutes MUST be one row, with a key for each
chart. It MUST begin with those since yesterday, with "Show the whole week" for the others, and with none since
yesterday it MUST show the whole week at once. An entry whose moment isn't known MUST NOT be in it. The tab MUST say
how many entries of other players since yesterday it has for the reader.

| The reader | The entries |
|---|---|
| knows somebody | theirs and those of the people they know, and one line a day for the others, "{n} more from players you don't know" |
| picked a group | theirs and the group's alone; while the group has none, "{group}: nothing yet this week" over their own |
| is signed out or knows nobody | everybody's, at first the last 20 of those since yesterday, or fewer where the 20th would split a row |

#### Scenario: an import with three scores
- **GIVEN** PlayerSix, whom PlayerFive holds as a rival, imported an hour ago, and three charts of the week were in it
- **WHEN** PlayerFive opens the Latest
- **THEN** there is one row for PlayerSix, with a key for each of the three charts

### Requirement: WEEKPAGE-019 How last week ended for you
On the first two days of a week a signed-in player who was on a board of the week before MUST find a line over the
open board that says "Last week #2 of 7" with the chart they placed highest on, a tie decided as on a finished week
(see WEEKPAGE-004), and a press on it MUST open that board. On any other day, and for anybody else, there MUST be
none.

#### Scenario: Monday evening
- **GIVEN** PlayerFour's best place last week was 2nd of 7, on Conflict S20
- **WHEN** they open the page on Monday evening
- **THEN** a line says "Last week #2 of 7" with Conflict S20

### Requirement: WEEKPAGE-020 The month's boards
The page MUST have a tab "Month" that shows one of the mix's monthly boards (see WEEKLY-014) at a time, Combined at
first, with a key for each that says the reader's place on it and who leads: in the bar under 600 pixels wide, and
beside the board from there. A board MUST say which week of the month it is and how many entries count, as "Week 4 of
the month · best 16 count", the reader's place of how many, and in one line how many of their entries count, for how
much, and, while the month is running, how many more could; or who leads, for a reader without one. It MUST show its
first 20 rows, each with the player, their competitive level to two decimals and their total as a whole number, then
the reader's own when they are further down, after how many are between, and a button for all the rows, which then
shows the first 20 again. While the month is running the reader's row MUST say what the next place takes, as "283 to
#1". A flick across the board and the arrow keys MUST turn to the next board. A picked group MUST narrow it as it does
the week (see WEEKPAGE-012). On Phoenix "How Scoring Works" MUST say under it how an entry is priced, and on no other
mix.

| Mix | Its monthly boards |
|---|---|
| Phoenix, Phoenix 2 | Combined, Singles, Doubles, Co-op |
| Rise | Combined, Singles, H. Doubles |
| Rise Arcade | Combined, Singles, Doubles |

#### Scenario: a player below the first 20
- **GIVEN** it's November's fourth week, and PlayerSix is 34th of 178 on Combined with five entries that count
- **WHEN** they open the Month
- **THEN** the board says "Week 4 of the month · best 16 count"
- **AND** it shows places 1 to 20, "13 more", then PlayerSix's row

#### Scenario: nobody yet
- **GIVEN** nobody has a Co-op entry this month
- **WHEN** a visitor opens the month's Co-op board
- **THEN** it says "Nobody yet"

### Requirement: WEEKPAGE-021 What counts for you this month
From 600 pixels wide, a signed-in player with an entry on the monthly board that's open MUST find "What counts for you"
beside it: how many of how many count, and each of those entries with its chart, its score and, unless it's a Co-op
entry, what it's worth, the most valuable first. A press on one MUST open its board, or the chart's details when it
isn't a chart of the week that's open.

#### Scenario: an entry from last week
- **GIVEN** PlayerSeven's most valuable entry on Combined is from last week's D23
- **WHEN** they press it under "What counts for you" on this week's page
- **THEN** the D23's details open

### Requirement: WEEKPAGE-022 A player records a score on the open board
A signed-in player MUST find Record on every board of the current week, the Daily Step's included, and nobody else
MUST; a finished week MUST have none. It MUST open the score form for that chart on the mix in view (see GAMELIB-013),
with the player's entry in it when they have one, a Limbo Day's broken run that places nowhere included, and the form
MUST take a score from 0 to 1,000,000 and one of the mix's plates, Broken or neither, and MUST say that the higher of
the two scores stays, or on a Limbo Day the lower. Where the chart has left the board since the page was loaded, Record
MUST load the page again instead. Once saved, the same board MUST show with the player's row lit, and say once "963,846
is on the board, #7" when it is, with the place among the group that's picked if one is; when it can't be saved the
form MUST say so and keep what was typed. What is stored MUST be as the table says. A score recorded there MUST NOT be
saved as the player's score anywhere else.

| Picked | Stored on Phoenix and Phoenix 2 | Stored on Rise and Rise Arcade |
|---|---|---|
| a plate | a pass with that plate | a pass with that plate |
| Broken | a broken run with Rough Game, which no board shows (see GAMELIB-001) | a broken run with no plate |
| neither | a pass with no plate | a pass with no plate |

#### Scenario: a broken run
- **GIVEN** PlayerOne is signed in, viewing Phoenix 2, with no entry on this week's D24
- **WHEN** they record 912,345 as Broken
- **THEN** the D24's board shows with their row lit, 912,345 and Broken
- **AND** their entry is stored with the Rough Game plate

#### Scenario: a lower score
- **GIVEN** PlayerTwo's entry on this week's S22 is 971,200
- **WHEN** they record 960,000 on it
- **THEN** their entry stays 971,200

#### Scenario: a page from before the reset
- **GIVEN** PlayerThree loaded the page at 04:50 UTC on a Monday, and the week's charts were rotated at 05:00 UTC
- **WHEN** they press Record at 05:10 UTC on a chart that has left the board
- **THEN** the page loads again, with the new week's charts
- **AND** no form opens
