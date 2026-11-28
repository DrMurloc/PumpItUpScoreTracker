---
prefix: RECAP
claims:
  routes: [/Player/{UserIdParam:guid}/PhoenixRecap]
---
# Phoenix Recap - a player's Phoenix story, slide by slide

## Purpose

Phoenix Recap is "Your Phoenix Story": a full-screen deck of slides that walks one player through their Phoenix
era - how their competitive level climbed, how much they played, their play style, the badges they earned, the
players they climbed beside, the scores worth framing, their Weekly Charts run, their trophy shelf, and what their
scores would be worth on Phoenix 2. Each player's recap is worked out again every time a batch of their Phoenix
scores is announced, and the page shows it as it was last worked out. Anyone may open a public player's recap from
its own address, a private player may open their own, and a signed-in player is pointed at theirs once. The ratings,
titles, Weekly Charts and PUMBILITY numbers the slides read are each stated by their own specs; this spec says what
the recap picks from them and how it shows them.

## Requirements

### Requirement: RECAP-001 A Phoenix player's recap is worked out again with each announcement
A player's recap MUST be worked out for Phoenix only, and MUST be worked out again each time a score announcement for
that player on Phoenix (see BATCH-001) has been captured (see HILITE-001), and so after the ratings and titles it
settles; an announcement with no score changes, after an undo or a deletion, counts. An official import that changed
no score sends no score announcement (see BATCH-008) and MUST leave the recap as it was. A player MUST hold at least
10 passing best scores on Phoenix for a recap to be worked out, and an announcement on any other mix MUST NOT touch
the recap. Each player MUST have at most one recap, which each new working-out replaces whole, and the page MUST show
the recap as it was last worked out, other players' names included, working nothing out when it opens.

#### Scenario: a Phoenix session
- **GIVEN** PlayerOne holds 240 passing best scores on Phoenix and a recap from last week
- **WHEN** a batch of their Phoenix scores is announced
- **THEN** their recap is worked out again from their scores as they stand now

#### Scenario: an import that changed no score
- **GIVEN** PlayerOne's recap was worked out last week, and every score on their Phoenix account is already their record
- **WHEN** their Phoenix import finishes
- **THEN** their recap is left as it was

#### Scenario: too few passes
- **GIVEN** PlayerTwo holds 9 passing best scores on Phoenix and no recap
- **WHEN** a batch of their Phoenix scores is announced
- **THEN** no recap is worked out for them

#### Scenario: a Phoenix 2 session
- **GIVEN** PlayerOne has a Phoenix recap
- **WHEN** a batch of their Phoenix 2 scores is announced
- **THEN** their Phoenix recap is left as it was

### Requirement: RECAP-002 What a recap is measured against, and how old that may be
A recap MUST measure the player against every player with any recorded best on Phoenix - private players included -
for its ranks, shares and rarities, and MUST read the player's own scores, ratings, titles, rating history and
communities as they stand when it is worked out. What it reads about the other players MUST be at most as old as the
table says when the recap is worked out, and MUST be read again once it is older.

| What the recap reads about other players | At most this old |
|---|---|
| every player's ratings, passes and names, how many players pass or hold a Perfect Game on each chart, and the Phoenix Weekly Charts placements | 30 minutes |
| who belongs to each of the player's communities, a banned player being no member (see MEMBERS-009) | 30 minutes |
| how many players hold each Phoenix title, and how many hold any | an hour and a half |
| another player's top 50 competitive charts, for the rivals | 6 hours |
| the peers' scores on a chart, for the scores vs your level | 1 hour, read from a peer group up to an hour old (see RATING-009) |

#### Scenario: a pass elsewhere on the site, past the half hour
- **GIVEN** the other players' numbers were last read 40 minutes ago, and PlayerThree has since become the second player to pass an S24 PlayerOne passed
- **WHEN** PlayerOne's recap is worked out
- **THEN** PlayerOne's rarest passes count two passers on that S24

### Requirement: RECAP-003 A recap that fails to work out keeps the one before
A working-out that fails MUST leave the player's recap as it was, and MUST NOT stop or change the announcement or
anything else that reacts to it.

#### Scenario: a failure mid-way
- **GIVEN** PlayerOne has a recap from Monday
- **WHEN** working out their recap fails during Thursday's import
- **THEN** their recap still reads as it did on Monday
- **AND** the import's scores are saved and announced as usual

### Requirement: RECAP-004 Who may open a recap
`/Player/{UserIdParam:guid}/PhoenixRecap` MUST show a public player's recap to anyone, signed in or not, and a private
player's recap only to that player when signed in; anyone else - a rival or a community mate who may see the player's
page (see PLAYER-002) included - and anyone opening the address of an account that does not exist, MUST be sent to the
home page. The page MUST show the player's Phoenix recap whatever the mix in view.

| Player | Visitor | Outcome |
|---|---|---|
| public | anyone, signed in or not | the recap |
| private | the player, signed in | the recap |
| private | anyone else | sent to `/` |
| no such account | anyone | sent to `/` |

#### Scenario: a private player's recap
- **GIVEN** PlayerFour's profile is private
- **WHEN** a visitor who is not signed in opens PlayerFour's recap address
- **THEN** they are sent to `/`

#### Scenario: a community mate
- **GIVEN** PlayerFour's profile is private, and PlayerEleven shares the community Example Crew with them
- **WHEN** PlayerEleven opens PlayerFour's recap address
- **THEN** they are sent to `/`

#### Scenario: a Phoenix 2 viewer
- **GIVEN** PlayerOne's profile is public and the visitor's mix in view is Phoenix 2
- **WHEN** the visitor opens PlayerOne's recap address
- **THEN** PlayerOne's Phoenix recap is shown

### Requirement: RECAP-005 A player with no recap yet
When the player may be shown (see RECAP-004) but holds no recap, the page MUST show the heading "Your Phoenix Story"
and "This recap hasn't been computed yet — check back soon." and no slides. The page's title MUST be
"Your Phoenix Story" in every case.

#### Scenario: a public player with too few passes
- **GIVEN** PlayerTwo's profile is public and they have never held a recap
- **WHEN** a visitor opens PlayerTwo's recap address
- **THEN** the page reads "This recap hasn't been computed yet — check back soon."

### Requirement: RECAP-006 The deck and the slides it holds
A recap MUST be shown as a deck covering the whole screen, the app bar and the bottom nav included, in its own dark
colors - a near-black ground with sky blue and gold, the finale in green - whatever theme the page would otherwise
wear. The deck MUST settle on one slide at a time as the visitor scrolls, on screens 640 pixels wide or narrower only
when the scroll stops near a slide, and MUST carry a close button, titled "Close", that goes to the home page. The
deck MUST hold the slides below in this order, each shown only when the table says, and every slide MUST carry the
line "PIUScores · Phoenix Recap", the same in every language, and the player's name. A slide's contents MUST rise into
view and its big numbers count up from zero the first time at least 35% of the slide is in view, and for a visitor
whose device asks for reduced motion the contents MUST NOT move, the arc MUST be drawn at once and the numbers MUST
NOT count up.

| Slide | Its heading | Shown |
|---|---|---|
| Cover (see RECAP-007) | Your Phoenix Story | always |
| The arc (see RECAP-008) | the climb in competitive level | when the player has two or more rows of rating history on Phoenix (see RATING-011) |
| The grind (see RECAP-009) | days, arrows or a welcome | always |
| Your play style (see RECAP-011) | the play style's name | when the player has a play style |
| Earned, not given (see RECAP-012) | Badges on the jacket | when the player earned a badge |
| Community rivals (see RECAP-013) | You weren't climbing alone | when at least one rival was picked |
| For the record (see RECAP-014 to RECAP-016) | The ones worth framing | when any of its three lists holds a chart |
| Weekly Charts (see RECAP-017, RECAP-018) | the longest streak | when the player has a placement in the Phoenix Weekly Charts history |
| Trophy shelf (see RECAP-019, RECAP-020) | The cabinet | always |
| Next season (see RECAP-021) | See you in Phoenix 2 | when the player has a projection |

#### Scenario: a player who never entered Weekly Charts
- **GIVEN** PlayerOne's recap holds Perfect Games but no Weekly Charts placements
- **WHEN** they open their recap
- **THEN** the deck goes from For the record straight to the Trophy shelf

### Requirement: RECAP-007 The cover names the player, the span and the passes
The cover MUST read "PIUScores presents", "Your Phoenix Story", the player's name as it stands, the span of the
recap, and "{0} charts passed" with the number of the player's passing best scores on Phoenix. The span MUST read as
the month of the first row of the player's rating history to the month the recap was worked out
("Mar 2023 — Nov 2026"), or as the year the recap was worked out alone when the recap has no arc slide.

#### Scenario: a player with a history
- **GIVEN** PlayerOne's rating history starts in March 2023 and their recap was worked out in November 2026 with 1,204 passes
- **WHEN** they open their recap
- **THEN** the cover reads "Mar 2023 — Nov 2026 · 1,204 charts passed"

### Requirement: RECAP-008 The arc shows the climb from the first row of rating history to the latest
The arc slide MUST headline the player's competitive level (see RATING-008) at the first and the latest rows of their
Phoenix rating history, each to one decimal, with "You walked in a {0}. You're walking out a {1}.", each whole level
being the one-decimal value with its decimal dropped. Its graph MUST plot the player's competitive level from the
first row to the latest: every row when there are 40 or fewer, otherwise 40 rows spread evenly from the first to the
latest.

#### Scenario: a level that rounds up
- **GIVEN** PlayerOne's first row of rating history has a competitive level of 18.42 and their latest 25.96
- **WHEN** they open their recap
- **THEN** the arc reads "18.4 ↗ 26.0"
- **AND** it says "You walked in a 18. You're walking out a 26."

### Requirement: RECAP-009 The grind counts the days, the arrows and the time
The grind slide's headline MUST be "Welcome to PIUScores" with "Your Phoenix story starts here — {0} charts already
on the books." (the player's passing best scores) when the earliest date among the player's Phoenix best scores (see
BEST-011) was less than 7 days before the recap was worked out; otherwise "{0} days on the pad" when they have more
than one play day; otherwise "{0} arrows stepped". Its other numbers MUST be the ones in the table. A play day MUST be
a calendar day on which the player's Phoenix play history (see HISTORY-001) holds any play; the arrows and the time
MUST count each chart the player holds a best score on once, passed or broken, as the chart's note count and its
song's length, a chart with no note count adding no arrows.

| Caption | Shows | Shown |
|---|---|---|
| arrows stepped, best scores only | the arrows | when there are any and the headline is not the arrows |
| of charts recorded | the time, as whole hours and minutes ("41h 7m") | always |
| competitive singles, all PIUScores players | the player's singles rank and share (see RECAP-010) | when the player has a singles competitive level |
| competitive doubles, all PIUScores players | the player's doubles rank and share (see RECAP-010) | when the player has a doubles competitive level |
| total charts passed | the player's rank and share by their passes (see RATING-007, RECAP-010) | always |
| Your step artists | the five step artists the player holds the most best scores by, each with "{0} charts", a chart with no step artist or with "Unknown" left out, then "Some step artists are mislabeled in the wild — we report what the community knows." | when a chart the player holds a best on has a step artist |

#### Scenario: a new importer
- **GIVEN** PlayerFive's earliest Phoenix best is dated 3 days before their recap was worked out, with 412 passes
- **WHEN** they open their recap
- **THEN** the grind slide reads "Welcome to PIUScores"
- **AND** "Your Phoenix story starts here — 412 charts already on the books."

### Requirement: RECAP-010 How a rank and a share are written
A rank MUST be 1 plus the number of players with Phoenix data (see RECAP-002) who are strictly ahead, and its share
MUST be the rank divided by the number of players it is ranked among, written "Top {0}" as a percentage to one
decimal. A competitive rank MUST be among the players with a competitive level on that type; the passes rank MUST be
among every player with Phoenix data. A share below 0.05% MUST be written "1st" when the rank is first or there is no
rank, and "Top 0.1%" otherwise. A rarity - a share of players holding something - MUST be written as a percentage to
one decimal, or to two decimals when it is below 0.05%.

| Share | Rank | Written |
|---|---|---|
| 0.0312 | 39 | Top 3.1% |
| 0.0004 | 1 | 1st |
| 0.0004 | 2 | Top 0.1% |

#### Scenario: the competitive doubles rank
- **GIVEN** 2,000 players with Phoenix data have a doubles competitive level and 61 of them are above PlayerOne's
- **WHEN** PlayerOne opens their recap
- **THEN** the grind slide shows PlayerOne at rank 62 in competitive doubles, with "Top 3.1%"

### Requirement: RECAP-011 The play style slide
The play style slide MUST name the player's playstyle archetype on Phoenix (see RATING-014), banded from the scores on
the charts their Phoenix PUMBILITY pool lists (see RATING-003), and MUST be left out when it lists fewer than 10
charts. It MUST read "Top-50 average score {0} — {1}" with that average rounded to a whole score and its Phoenix
letter grade (see PSCALC-002), and a strip of the five play styles, the player's marked, each with its grade range:

| Play style | Grade range shown |
|---|---|
| Pass Pusher | ≤AA+ |
| Pass Refiner | AAA–AAA+ |
| Balanced Player | S–S+ |
| Competitive | SS–SSS |
| Perfectionist | SSS+ |

#### Scenario: a Balanced Player
- **GIVEN** the scores on PlayerOne's Phoenix PUMBILITY pool average 973,410
- **WHEN** they open their recap
- **THEN** the slide is headed "Balanced Player"
- **AND** it reads "Top-50 average score 973,410 — S"

### Requirement: RECAP-012 The badges and what earns each
The badge slide MUST show every badge the player earned on Phoenix, in the table's order, each with its line, and the
gold badges marked; at most one badge MUST be earned from each ladder - the highest the player reaches. Shares count
the player's passing best scores; the title ladder counts the titles the player holds against every title on
Phoenix's list (see TITLE-001). "Grand Mashter" and "Dove 🕊️" MUST read the same in every language.

| Badge | Earned when | Its line | Gold |
|---|---|---|---|
| Title Hunter, Title Collector, Title Master, Seriously, Leave Some Titles for the Rest of Us | the player holds more than 50%, 75%, 90% or 95% of the Phoenix titles | "{0} of all Phoenix titles collected" (whole percent) | no |
| Special Snowflake | the rarest Phoenix title the player holds has a rarity under 1% (see TITLE-018); a title with no holder count is never counted | "[title] — held by {0} of titled players" | yes |
| Completionist, Completionist Plus, Completionist Supreme, Completionist Ultra, You Know Pump It Up Doesn't Do Lamps, Right? | the player has passed at least 90% of the charts in 5, 10, 20, 30 or 40 folders, a folder being one level of singles or of doubles | "{0} folders at 90% or better" | the last only |
| Socialite, Clearly Has Friends, Friendship is Magic, I Hope You Held Hands on Canon D | the player has passed more than 50%, 75% or 90% of the CoOp x2 charts, or all of them | "{0} of CoOp x2 charts cleared" (whole percent) | the last only |
| BanYa Lover | the player has passed more than 50% of the charts on songs whose artist contains "BanYa" or "YAHPP", in any letter case | "{0} of every BanYa & YAHPP chart passed" (whole percent) | no |
| Big Feet or Injured Back? | the player holds an unbroken SSS+ on Uh-Heung S22 | "SSS+ on Uh-Heung S22." | yes |
| Grand Mashter | the player's scored passes at AA+ or lower cover more than 75% of the S24 and higher charts; higher grades neither count nor disqualify | "More than 75% of S24+ passed at AA+ or lower." | yes |
| Now You Can Play the Game | the player has passed a doubles chart of level 28 or higher | "Passed a D28." | yes |
| Dove 🕊️ | the account is linked to one particular game tag, matched exactly, letter case included | "🕊️" | yes |

#### Scenario: a co-op regular
- **GIVEN** Phoenix has 40 CoOp x2 charts and PlayerSix has passed 34 of them
- **WHEN** PlayerSix opens their recap
- **THEN** the badge slide shows Clearly Has Friends with "85% of CoOp x2 charts cleared"
- **AND** it shows no Socialite badge

### Requirement: RECAP-013 Community rivals are picked for the player, known faces first
For each of singles and doubles on which the player has a competitive level, the recap MUST pick up to three rivals
among the other public players with a competitive level on that type, filling the slots from the groups below in
order and going to the next group only for the slots left. Within a group, players MUST be ranked by how many of the
player's top 50 competitive charts on that type (see RATING-008) they share, then by the nearest competitive level, a
player sharing none still qualifying. Each rival MUST be shown with their name, their competitive level to two
decimals and "{0} shared top-50 charts", under "Singles" or "Doubles".

| Order | Group | Competitive level within |
|---|---|---|
| 1 | members of the player's communities other than World and the country communities (see CMTY-012, CMTY-013) | 0.5 of the player's |
| 2 | members of the player's country community not in group 1 | 0.25 of the player's |
| 3 | every other public player | 0.25 of the player's |

#### Scenario: a community mate beats a closer stranger
- **GIVEN** PlayerOne's singles competitive level is 22.10, their community Example Crew holds PlayerSeven at 22.50, and the stranger PlayerEight is at 22.10 sharing more top-50 charts
- **WHEN** PlayerOne's recap is worked out
- **THEN** PlayerSeven is PlayerOne's first singles rival

### Requirement: RECAP-014 Perfect Games, rarest first
The Perfect Games list MUST take the 50 highest-level charts on which the player holds a Perfect Game, keep those at
least one player holds a scored Perfect Game on, and show the five held by the fewest players, a higher level first
among equals. Each MUST be shown with its chart and "only {0} have it", the share being its Perfect Game holders among
every player with Phoenix data (see RECAP-010).

#### Scenario: a lone Perfect Game
- **GIVEN** PlayerNine is the only one of 2,500 players with Phoenix data holding a Perfect Game on an S21
- **WHEN** they open their recap
- **THEN** the S21 is first under "Perfect Games" with "only 0.04% have it"

### Requirement: RECAP-015 Scores vs your level
For singles and then doubles, where the player has a competitive level on the type, the list MUST walk the player's
top 50 competitive records on that type (see RATING-008), highest competitive value first, skipping Perfect Games, and
keep each score that beats more than 90% of its peers' passing scores on the chart, stopping at three per type. The
peers MUST be the player's competitive peers for that type (see RATING-009), the player among them, a peer's score
equal to the player's counting as beaten, and a chart no peer has a passing score on MUST count as beating every peer.
Each MUST be shown with its chart, its score and "Top {0}" for the share of peers' scores it does not beat (see
RECAP-010).

#### Scenario: a strong S22
- **GIVEN** PlayerOne's singles competitive level is 21.8 and their 991,200 on an S22 beats 96% of their peers' scores there
- **WHEN** their recap is worked out
- **THEN** the S22 is under "Scores, vs your level" with 991,200 and "Top 4.0%"

### Requirement: RECAP-016 Rarest passes
The rarest passes MUST be the five of the player's passes with the fewest passers among every player with Phoenix
data - a passer being a player whose best on the chart is a scored pass - at least one passer each, more players with
a scored best on the chart first among equals. A pass on a co-op chart MUST count at any level, and any other pass
only when its level is at least the player's competitive level less 6: their Singles competitive level for a Single
chart and their Doubles competitive level for every other, their overall competitive level standing in when that one
is none. Each MUST be shown with its chart and "only {0} pass it", the share being its passers among every player with
Phoenix data.

#### Scenario: an easy chart left out
- **GIVEN** PlayerOne's doubles competitive level is 24.0 and only 30 players have passed a D17 they passed
- **WHEN** their recap is worked out
- **THEN** the D17 is not among their rarest passes

### Requirement: RECAP-017 The Weekly Charts slide counts streaks, podiums and wins
The Weekly Charts slide MUST read the player's placements in the Phoenix Weekly Charts history (see WEEKLY-012), a
week being a calendar week, Sunday to Saturday, in which any player has a placement. Its headline MUST be the
player's longest run of consecutive such weeks entered, "{0} weeks. No misses.", a week no player entered breaking no
run. It MUST show "weeks entered", the weeks the player has a placement in, and "podiums in range" and "wins in
range", the charts on which the player's entry was in the band, as its week kept it, and placed in the top three, or
first, among that chart's entries in the band alone, placed the way a chart's card places them (see WEEKLY-009).
"Giant Slayer moments" MUST count the players the player outscored on a weekly chart, both entries unbroken, whose
entry's competitive level was at least 1.0 above the player's, each player counted once; it MUST be left out at zero.

#### Scenario: a skipped rotation
- **GIVEN** no player has a placement in the week between two weeks PlayerOne entered
- **WHEN** PlayerOne's recap is worked out
- **THEN** the two weeks count as one run of 2

### Requirement: RECAP-018 The best week and the giants slain
When the player has a place in the band on a chart the catalog still holds, the best week MUST be their best such
place (see RECAP-017), a bigger field in the band and then a more recent week first among equals, shown as
"#{place}", "of {0} in range", the chart and "week of {0}", the week named by the Sunday on or before the day the
board rotated. "Giants slain" MUST list up to three of the players counted as Giant Slayer moments, the biggest level
gap first, then the biggest score margin, each shown on the chart where they fell furthest - the biggest gap, then
the biggest margin - with "outscored {0}" and "+{0} levels up" to one decimal. A giant who is not among the players
with Phoenix data when the recap is worked out MUST be named "another player", the same in every language.

#### Scenario: a giant slain twice
- **GIVEN** PlayerOne outscored PlayerTen, 1.4 levels above, on one week's S20 and, 2.1 levels above, on a later D21
- **WHEN** PlayerOne's recap is worked out
- **THEN** PlayerTen is counted once
- **AND** their row shows the D21 and "+2.1 levels up"

### Requirement: RECAP-019 The trophy shelf's titles
The Trophy shelf MUST show, when the player holds a Phoenix difficulty title, "Highest title" with their highest
difficulty title (see TITLE-015) in brackets and, when its holders are counted, "reached by {0} players", its
holders as TITLE-018 counts them; "Rarest titles" with up to three of the player's titles of the lowest rarity (see
TITLE-018), a title with no holder count left out and equal rarities in name order, ignoring letter case, each
"held by {0} of titled players"; and always "Singles vs Doubles", "{0} singles · {1} doubles passed" with the player's
passing best scores.

#### Scenario: a rare title
- **GIVEN** PlayerOne holds Expert Lv. 10, held by 2% of the players counted for its rarity
- **WHEN** they open their recap
- **THEN** "Rarest titles" lists "[Expert Lv. 10]" with "held by 2.0% of titled players"

### Requirement: RECAP-020 The plate cabinet and the grade breakdown
The Trophy shelf MUST show "Plate cabinet", the number of the player's passing best scores wearing each plate, best
plate first, by the plate's shorthand (see PSCALC-004), when any carries a plate; and, when any is scored, "Grade
breakdown", the number of their scored passing best scores at each Phoenix letter grade (see PSCALC-002), best grade
first, each plus grade counted with the grade below it (SSS+ as SSS, SS+ as SS, S+ as S, AAA+ as AAA, AA+ as AA, A+ as
A), each row's bar filled in proportion to the largest count.

#### Scenario: plus grades fold in
- **GIVEN** PlayerOne's passing bests hold 12 SS+ and 30 SS scores
- **WHEN** they open their recap
- **THEN** the grade breakdown reads "SS ×42"
- **AND** it has no SS+ row

### Requirement: RECAP-021 Next season projects the Phoenix record onto Phoenix 2
The finale MUST be shown when at least one of the player's scored Phoenix best scores sits on a chart Phoenix 2 also
holds as a singles or doubles chart. Each such score MUST be priced at the chart's Phoenix 2 level as Phoenix 2 prices
a chart (see PMBCALC-001), a score with no plate as a Rough Game (see PMBCALC-003) and a broken one at nothing (see
PMBCALC-004); "projected Singles PUMBILITY" and "projected Doubles PUMBILITY" MUST each be the sum of that type's 50
highest prices, and "projected total" the sum of the 50 highest across both types, each shown as a whole number with
its fraction dropped. The highest Phoenix 2 [S] and [D] titles (see TITLE-004) whose thresholds those two sums reach
MUST be shown with them. The finale MUST read "If your scores made the trip: {0} of your {1} passes map onto Phoenix 2
charts.", the first number the player's passing best scores on charts Phoenix 2 holds, the second all their passing
best scores.

#### Scenario: a record that made the trip
- **GIVEN** 1,150 of PlayerOne's 1,204 passing bests sit on charts Phoenix 2 holds
- **WHEN** they open their recap
- **THEN** the finale reads "If your scores made the trip: 1,150 of your 1,204 passes map onto Phoenix 2 charts."

### Requirement: RECAP-022 Where a recap is linked from
Besides the pointer of RECAP-023, a recap MUST be linked only from the places in the table, each only when the mix in
view is Phoenix.

| Where | The link | Offered |
|---|---|---|
| a player's page | "Phoenix Recap →", beside Sessions | as PLAYER-014 says, whether or not the player holds a recap |
| the menus and the More sheet | My Recap | as NAV-007 says, to a signed-in player who holds a recap |
| a community's leaderboard (see CBOARD-005) | a flame button titled "Phoenix Recap" on a member's row | when the member is public, whether or not they hold a recap |

#### Scenario: a private member on a community leaderboard
- **GIVEN** PlayerFour is a private member of Example Crew, and PlayerOne is a public one
- **WHEN** a visitor whose mix in view is Phoenix opens Example Crew's leaderboard
- **THEN** PlayerOne's row carries the "Phoenix Recap" button and PlayerFour's does not

#### Scenario: the leaderboard on Phoenix 2
- **GIVEN** PlayerOne is a public member of Example Crew
- **WHEN** a visitor whose mix in view is Phoenix 2 opens Example Crew's leaderboard
- **THEN** no row carries the "Phoenix Recap" button

### Requirement: RECAP-023 A signed-in player is pointed at their recap once
A signed-in player who holds a recap MUST be shown, once, on the first page with the app bar they load after it
exists, a dialog reading "Your Phoenix Story is ready" and "Three and a half years of Pump, one recap. Go see yours —
and screenshot the good parts.", with Open, which goes to their recap, and Close. It MUST be remembered for the
account (see ACCOUNT-014) as shown the moment it is shown, whichever button the player then presses, and MUST be
shown whatever the mix in view. A player without a recap MUST NOT be shown it, and nothing is remembered for them.

#### Scenario: the second page load
- **GIVEN** PlayerOne holds a recap and was shown the dialog on their last page load
- **WHEN** they load another page
- **THEN** the dialog is not shown
