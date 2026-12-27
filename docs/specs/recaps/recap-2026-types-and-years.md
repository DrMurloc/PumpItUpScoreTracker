---
prefix: Y26TYPE
---
# The 2026 recap's types and kinds of year - who gets which, and why it stays

## Purpose

The 2026 recap gives a player one type, for how they play, and one kind of year, for how it went. The sixteen types
rest on the badges a player holds: whoever mashes is a Pump Mashter, and otherwise it's the type their habits stand
out for most. The thirteen kinds of year rest on what happened between January and December on both Phoenixes and on
Rise, and a kind has to be true before it can be anybody's. Both stay with a player while they hold, so nobody wakes
up as somebody else without having played. This spec says who gets which. What each badge measures is the badges'
spec's (see Y26BADGE-001), and what the slides say of a type and a year the recap's own (see Y26-004, Y26-005).

## Requirements

### Requirement: Y26TYPE-001 A type takes fifty plays
Every player with 50 plays or more on Phoenix 2 in the time the recap covers MUST have one of the sixteen types in
Y26TYPE-006, and nobody with fewer. It MUST rest on the badges they hold, first left out as Y26TYPE-002 says and then
weighed as Y26TYPE-007 says.

#### Scenario: a badge without a type
- **GIVEN** PlayerOne has 38 plays on Phoenix 2 and holds Left It on Read
- **WHEN** their recap is worked out
- **THEN** they have the badge and no type

### Requirement: Y26TYPE-002 Which badges can speak for a type
A type MUST rest only on badges the player holds, and never on one the table leaves out.

| Left out | For whom |
|---|---|
| Stretch First | everybody: it names nobody |
| a badge under its floor (see Y26TYPE-003) | everybody |
| But Does It Count? | everybody whose habit isn't clear (see Y26TYPE-005) |
| Do You Work Here?, Can't, It's Thursday, Sir, We're Closing, Just One Credit, The National Anthem, Is It Monday Yet?, A Wild {Name} Appeared, One Folder at a Time, The Whole Buffet, The Usual, Please and This Isn't Over | a player with a date on fewer than 70% of their plays |
| Left It on Read and Exit, Stage Break | a player who failed one single or double eight times or more |

#### Scenario: half of it uploaded
- **GIVEN** PlayerTwo holds Sir, We're Closing and Main Dancer, and 55% of their plays have a date
- **WHEN** their type is chosen
- **THEN** it can rest on Main Dancer alone

### Requirement: Y26TYPE-003 A habit has to be big enough to name somebody
A badge in the table MUST NOT carry a type while the player's share is under its floor. The shares marked "rounded"
MUST be rounded to a whole percent first, so that 9.5% passes as 10%.

| Badge | Its floor |
|---|---|
| Places to Be | 10% of dated plays were Short Cuts, rounded |
| Are We There Yet? | 10% of dated plays were Full Songs or Remixes, rounded |
| Who's Got Player 2? | 10% of plays were co-ops |
| Fan Club President | 10% of plays were that artist, each chart once a session |
| Will Dance for Titles | 12% of dated plays were charts that carry a title, rounded |
| That One Didn't Count | 12% of the passes it counts were followed by the same chart, rounded |
| Easy Mode Is Right There | 14% of the charts it counts were Hardmode charts |
| BanYa Raised You Right | 16% of dated plays were songs from before Fiesta, rounded |
| Main Dancer | 20% of dated plays were K-Pop, rounded |
| Everybody's Player Two | 20% of dated plays were together with somebody, whoever it was |
| Joined at the Bar | 25% of dated plays were together with that person, rounded |
| The National Anthem | 25% of the sessions it counts opened with that song |
| No Second Dates | 60% of plays were the first of a chart they hadn't passed on Phoenix either |

#### Scenario: a badge, not a name
- **GIVEN** 8% of PlayerThree's dated plays are Short Cuts, and no other badge of theirs can speak for a type
- **WHEN** their type is chosen
- **THEN** they hold Places to Be
- **AND** they are a Wild Card, not a Quick Stop

### Requirement: Y26TYPE-004 What a badge is worth
A badge MUST be worth more the higher the player ranks on it: their place among everybody it was measured for, those
who tie sharing the better place, divided by how many that is, and of that minus the base-10 logarithm. The 6th of 600
makes 2, and the 60th of 600 makes 1.

#### Scenario: a tie at the top
- **GIVEN** PlayerFour and two others share first place on a badge measured for 100 players
- **WHEN** it's weighed for PlayerFour
- **THEN** it is worth 2

### Requirement: Y26TYPE-005 When playing for PUMBILITY is a habit
But Does It Count? MUST carry a type only for a player who stands apart, once their 50 is full (see Y26BADGE-018),
from what everybody's plays come to at the same point. The usual number of something MUST be added up play by play,
each play counting as the average over everybody's plays in the same stretch: after 0 to 25 earlier ones since that
moment, 26 to 50, 51 to 100, 101 to 150, 151 to 250, 251 to 400, 401 to 700, and more. Two MUST be added to each
number before one is divided by another. Both of these MUST be true:

- the plays that couldn't have raised PUMBILITY are half the usual number or fewer;
- the plays on a chart already among their 50 best are 1.3 times the usual number or more, and more than it by at least twice its square root, which chance rarely does.

#### Scenario: early days
- **GIVEN** PlayerFive has made 60 plays since holding 50 passes, 58 of which could have raised PUMBILITY, as nearly everybody's could that early
- **WHEN** their type is chosen
- **THEN** But Does It Count? doesn't carry it

### Requirement: Y26TYPE-006 The sixteen types, and what speaks against each
Each type MUST rest on the badges in its row, and MUST be passed over for a player who holds a badge from its last
column, one Y26TYPE-002 left out included.

| Type | Badges that carry it | Passed over for who holds |
|---|---|---|
| Wild Card | A Wild {Name} Appeared, or none | |
| Regular | Do You Work Here?; Can't, It's Thursday; Is It Monday Yet?; The National Anthem | A Wild {Name} Appeared |
| Pump Mashter | Pump Mashter; Goes Down Swinging | Exit, Stage Break; Left It on Read; Sightread or Secret Practice? |
| Trendsetter | New Song Smell; Main Dancer | The Usual, Please; BanYa Raised You Right |
| Specialist | What's the Other Pad For?; I Paid for the Whole Stage | |
| Party Player | Everybody's Player Two; Joined at the Bar; Who's Got Player 2? | What's the Other Pad For? |
| Collector | One Folder at a Time; Will Dance for Titles; But Does It Count? | PUMBILITY? Never Heard of Her; A Wild {Name} Appeared |
| Grinder | Best Two Out of Three; That One Didn't Count; This Isn't Over | No Second Dates; Exit, Stage Break |
| Perfectionist | Sightread or Secret Practice?; It's Called Great for a Reason; If at First You Don't SSS | Rough Game, Good Time; Eyes Bigger Than Your Feet |
| Hipster | Before It Was Cool; Easy Mode Is Right There; BanYa Raised You Right | Main Dancer; New Song Smell |
| Explorer | No Second Dates; The Whole Buffet; PUMBILITY? Never Heard of Her | The Usual, Please; That One Didn't Count; Best Two Out of Three; One Folder at a Time |
| Pass Pusher | Rough Game, Good Time; Eyes Bigger Than Your Feet | Sightread or Secret Practice?; It's Called Great for a Reason; If at First You Don't SSS |
| Cool Head | Left It on Read; Exit, Stage Break | Goes Down Swinging; Best Two Out of Three |
| Quick Stop | Just One Credit; Places to Be | Sir, We're Closing; Are We There Yet?; Do You Work Here? |
| Marathoner | Sir, We're Closing; Are We There Yet? | Just One Credit; Places to Be |
| Loyalist | The Usual, Please; Fan Club President | No Second Dates; New Song Smell |

#### Scenario: five hours of Short Cuts
- **GIVEN** PlayerSix's strongest habit is Places to Be, and they also hold Sir, We're Closing
- **WHEN** their type is chosen
- **THEN** they aren't a Quick Stop

### Requirement: Y26TYPE-007 How the type is chosen
A player who holds Pump Mashter MUST be a Pump Mashter, whatever else they hold. For everybody else each type MUST add
up what its badges are worth (see Y26TYPE-004), those left out by Y26TYPE-002 not counted, and the highest sum among
the types Y26TYPE-006 doesn't pass over MUST win, equal sums by the type's name. When none is left, they MUST be a
Wild Card. The badge behind a type MUST be the one of its badges the player ranks highest on, and the type's line and
number MUST be that badge's.

#### Scenario: a masher who also does something else better
- **GIVEN** PlayerSeven is 40th of 500 on Pump Mashter and 2nd of 500 on New Song Smell, and holds both
- **WHEN** their type is chosen
- **THEN** they are a Pump Mashter

#### Scenario: two badges against one
- **GIVEN** PlayerEight holds two badges of a Grinder's worth 0.9 and 0.8 and one of a Hipster's worth 1.5
- **WHEN** their type is chosen
- **THEN** they are a Grinder, and its line is that of the badge worth 0.9

### Requirement: Y26TYPE-008 A type stays while its badge holds
A type MUST stay a player's for as long as they hold the badge behind it, even when another type has come to add up to
more, until the recap is final. Two things MUST change it all the same: coming to hold Pump Mashter, and a release
that changes the rules (see DECK-027). A Wild Card with no badge behind it MUST be chosen anew each time.

#### Scenario: a close race
- **GIVEN** PlayerNine is a Grinder through This Isn't Over, and after Saturday's import a Hipster's badges add up to more while they still hold This Isn't Over
- **WHEN** their recap is worked out
- **THEN** they are still a Grinder

### Requirement: Y26TYPE-009 Everybody with a recap has a kind of year
Every player with a recap MUST have one of the thirteen kinds of year Y26-004 lists, one that is true for them, chosen
as the first row of the table that fits them says.

| The player | Their kind of year |
|---|---|
| fits The Crossover (see Y26TYPE-010) | The Crossover |
| has 50 plays or more on Phoenix 2 | the one they stand out in most (see Y26TYPE-011 to Y26TYPE-013), and when that doesn't hold the first that fits (see Y26TYPE-014) |
| has fewer than 50 plays on Phoenix 2, or only best scores there | the first that fits (see Y26TYPE-014) |
| played Phoenix this year and has nothing on Phoenix 2 | as Y26TYPE-017 says |
| has a chart on Rise or Rise Arcade this year and nothing on a pad | The Debut |
| anybody else | the first that fits (see Y26TYPE-014) |

#### Scenario: a single song
- **GIVEN** PlayerTen has 900 charts passed on Phoenix since 2024 and one play on Phoenix 2
- **WHEN** their recap is worked out
- **THEN** their year is The Cameo

### Requirement: Y26TYPE-010 The Crossover comes before every other
The Crossover MUST be the year of a player with a score on a pad mix on record, in any year, who has either 50 charts
or more on Rise this year, Rise Arcade counted in, and more than on Phoenix and Phoenix 2 together, or charts on Rise
this year and none on a pad. A best score on Phoenix 2 MUST count as a chart on a pad this year, also when no play of
it is on record, and an old collection on Phoenix (see Y26-023) MUST NOT.

#### Scenario: hands only, since September
- **GIVEN** PlayerEleven's last pad score is an XX pass from 2022, and they have 14 charts on Rise this year and nothing else
- **WHEN** their recap is worked out
- **THEN** their year is The Crossover

### Requirement: Y26TYPE-011 Which kinds of year are true
For a player with 50 plays or more on Phoenix 2, a kind MUST be true when the table says so. The charts passed on
either game MUST be read from records and plays together (see DECK-002), a rematch is a chart passed on both with
different scores, and the first four kinds MUST also take ten charts passed on Phoenix.

| Kind | True when | They stand out by |
|---|---|---|
| The Rebuild | half or more of the charts they've passed on Phoenix 2 were passed on Phoenix | that share |
| The Upgrade | they have 20 rematches or more and won 60% or more of them | the share won |
| The Breakthrough | their hardest single or their hardest double is above their hardest on Phoenix (see Y26TYPE-016) | the levels gained, then the hours of songs played |
| New Ground | 60% or more of the charts they've passed on Phoenix 2 were never passed on Phoenix | that share |
| The Grudge Match | they failed one single or double eight times or more, counted as Y26-008 counts | the fails |
| The Comeback | 28 days or more lie between two days they played Phoenix 2, and five sessions or more hold a pass on a single or double | the days away from Phoenix 2 |
| The Climb | they've passed fewer than ten charts on Phoenix, their hardest single is two levels or more above the hardest single of their first three sessions with a pass on a single or double, or the same is true of their doubles, and there are five such sessions or more | the levels gained, then the hours of songs played |
| The Marathon | they are among the 15% of these players with a dated play on Phoenix 2 on the most days, ties included | the days |
| The Debut | they've passed fewer than ten charts on Phoenix, and no other kind is true | |

#### Scenario: evenings that end tomorrow in UTC
- **GIVEN** PlayerTwentyTwo played Phoenix 2 on 40 evenings, from 18:00 to 21:00 by their own clock, which is 23:00 to 02:00 in UTC
- **WHEN** The Marathon is looked at
- **THEN** they have 40 days, and their slide would read "You were on a pad 40 days."

#### Scenario: more new than old
- **GIVEN** PlayerTwelve has passed 100 charts on Phoenix 2, 35 of which they had passed on Phoenix
- **WHEN** their recap is worked out
- **THEN** New Ground is true for them, and The Rebuild isn't

### Requirement: Y26TYPE-012 The kind somebody stands out in most
Of the kinds true for a player, the winner MUST be the one where their place is the best: their place by the last
column of Y26TYPE-011 among everybody it's true for, those who tie taking the middle of their places, divided by how
many players with 50 plays or more there are. Of two with the same place it MUST be the one higher up in that table.
The winner MUST then hold as Y26TYPE-013 says; when it doesn't, no other true one is tried and Y26TYPE-014 decides.

#### Scenario: a rare thing beats a common one
- **GIVEN** of 200 players PlayerThirteen is 30th of the 80 for whom The Rebuild is true and 6th of the 20 for whom The Comeback is
- **WHEN** their recap is worked out
- **THEN** The Comeback wins

### Requirement: Y26TYPE-013 It has to hold on both games
The winner MUST be a player's year only when the table's row holds too. The Upgrade, The Grudge Match and The Marathon
need nothing more, and The Debut goes by Y26TYPE-014.

| Kind | It also takes |
|---|---|
| The Rebuild | 100 charts passed on Phoenix or more, ten of them or more passed again on Phoenix 2 |
| New Ground | 100 charts passed on Phoenix or more, and 20 charts or more passed on Phoenix 2 |
| The Breakthrough | 50 charts passed on Phoenix or more |
| The Comeback | the longest time away is still 28 days or more once days on Phoenix count too (see Y26TYPE-015), and after it come four days played or more, on either game, and 20 dated plays or more on Phoenix 2 |
| The Climb | 20 dated passes of singles and doubles or more, over 60 days or more, and the climb is still two levels or more when the start runs at least to their tenth pass |

#### Scenario: away from one game only
- **GIVEN** PlayerFourteen played no Phoenix 2 for 40 days in the autumn, and Phoenix every week of them
- **WHEN** The Comeback is held against both games
- **THEN** it doesn't hold

### Requirement: Y26TYPE-014 When nothing stands out, the first that fits
The year of a player whose winner didn't hold, and of one with fewer than 50 plays on Phoenix 2, MUST be the first in
the table that fits. A player was first seen on the day of the first row of their rating history, on any mix (see
RATING-011); one without such a row wasn't first seen in 2026.

| Order | Kind | It fits |
|---|---|---|
| 1 | The Debut | first seen in 2026, fewer than 20 charts passed on Phoenix, and no score on XX |
| 2 | The Rebuild or New Ground | with 50 plays or more, when it holds as Y26TYPE-013 says; The Rebuild tried first when half or more of their charts on Phoenix 2 are old ones, New Ground first otherwise |
| 3 | The Comeback | when it holds as Y26TYPE-013 says |
| 4 | The Climb | with 50 plays or more, when it holds as Y26TYPE-013 says |
| 5 | The Debut | first seen on 1 July 2026 or later |
| 6 | The Cameo | 1 to 49 plays on Phoenix 2 |
| 7 | The Rebuild or New Ground | as in 2, with 20 charts passed on Phoenix in place of 100 |
| 8 | The Debut | everybody else, with "This is the year you really got going." |

#### Scenario: an old player who only looked in
- **GIVEN** PlayerFifteen was first seen in 2023 with 700 charts passed on Phoenix, and has 21 plays on Phoenix 2 over two sessions in one week
- **WHEN** their recap is worked out
- **THEN** their year is The Cameo

### Requirement: Y26TYPE-015 A day is a day somebody played, never a day scores came in
For The Comeback a day MUST be one with a dated play, on Phoenix 2 or on Phoenix (see DECK-002). A day on which
scores without a date were saved MUST NOT count as one, neither as the start of a break nor as its end.

#### Scenario: a break between two imports
- **GIVEN** PlayerSixteen's Phoenix scores came in on 3 March and on 5 June, none with a date, and their only dated plays are from every week since July
- **WHEN** their recap is worked out
- **THEN** the 94 days between the two imports are no break, and their year isn't The Comeback for them

#### Scenario: a day sooner than UTC says
- **GIVEN** PlayerTwentyThree's last song before a break was at 19:00 by their own clock on 1 August, and their first one after it at 21:00 on 28 August, which is 29 August in UTC
- **WHEN** their recap is worked out
- **THEN** they were away for 27 days, and The Comeback isn't true for them

### Requirement: Y26TYPE-016 An old pass counts at the level Phoenix gave it
Wherever a kind of year reads a player's hardest pass on Phoenix, a pass MUST count at the level its chart has on
Phoenix, also when Phoenix 2 gives the chart another level or doesn't have it any more.

#### Scenario: a chart that's gone
- **GIVEN** PlayerSeventeen's hardest double on Phoenix is a D24 Phoenix 2 dropped, their next hardest a D22, and their hardest on Phoenix 2 a D23
- **WHEN** their recap is worked out
- **THEN** The Breakthrough isn't true for them on doubles

### Requirement: Y26TYPE-017 A year on Phoenix alone
A player with a score on Phoenix this year and none on Phoenix 2 MUST have the kind of the first table they stand out
in most, their place taken as Y26TYPE-012 says among everybody with a score on Phoenix this year and fewer than 50
plays on Phoenix 2. The first four rows MUST count only when the last day in their Phoenix rating history before 2026
falls from October to December 2025, because otherwise nobody can tell this year's scores from older ones. When none
is true, the first of the second table that fits MUST be theirs. A player was last seen on Phoenix on the last day a
score of theirs there was played or came in.

Of the charts they passed this year, no more MUST count as passed for the first time than their pass count grew by,
from that day to the first one of their rating history that isn't before their last score of the year there, one in
January included, or else to the last one in the year. The others MUST count as passed before, and those without a
score on record from before 2026 as old scores beaten: until July 2026 only the best score on a chart was kept, at its
latest date, so an old pass they beat this year looks like a new one.

| Kind | True when | They stand out by |
|---|---|---|
| The Upgrade | they beat 20 old passes or more this year, and charts they had passed before make 60% or more of those they passed this year | how many they beat |
| New Ground | they passed 20 charts or more for the first time, and those make 60% or more of the charts they passed this year | how many |
| The Breakthrough | they passed a harder single, or a harder double, than any before 2026 | the competitive level gained |
| The Climb | their competitive level rose by 1 or more since the end of 2025 | the levels gained |
| The Holdout | ten dated plays or more on Phoenix since 9 July 2026, the day Phoenix 2 came out, on two days or more | the plays |

| Order | Kind | It fits |
|---|---|---|
| 1 | The Debut | first seen in 2026 (see Y26TYPE-014) |
| 2 | The Holdout | five dated plays or more on Phoenix since 9 July 2026 |
| 3 | The Holdout | last seen on Phoenix on 23 July 2026 or later |
| 4 | The Last Dance | everybody else |

#### Scenario: an old collection imported in May
- **GIVEN** PlayerEighteen's Phoenix rating history ends in May 2024 and starts again with an import in May 2026 that saves 300 passes without a date
- **WHEN** their recap is worked out
- **THEN** none of the 300 counts as passed for the first time this year, and their year is The Last Dance

#### Scenario: old passes that look new
- **GIVEN** PlayerTwenty passed 60 charts on Phoenix from January to May, none of them with an older score on record, and their pass count grew from 412 on 20 December 2025 to 427
- **WHEN** their recap is worked out
- **THEN** 15 count as passed for the first time and 45 as old scores beaten, and their year is The Upgrade

#### Scenario: home for the holidays, imported in January
- **GIVEN** PlayerTwentyOne's Phoenix rating history has a day on 20 December 2025, with 412 passes, and then one on 9 January 2027, with 427, after an import that brought 60 passes from 2026, none of them with an older score on record
- **WHEN** their recap is worked out
- **THEN** 15 count as passed for the first time and 45 as old scores beaten

### Requirement: Y26TYPE-018 A kind of year stays while it's true
A kind of year MUST stay a player's for as long as what made it theirs is still true, its row in Y26TYPE-011 with
Y26TYPE-013, or its row in Y26TYPE-014 or Y26TYPE-017, even when they have come to stand out more in another, until
the recap is final. A row for everybody else is never what makes a kind theirs: The Last Dance, and The Debut of the
last row in Y26TYPE-014, MUST give way to the first other kind that fits. A release that changes the rules MUST choose
it anew (see DECK-027), and coming to fit The Crossover MUST change it.

#### Scenario: another true thing
- **GIVEN** PlayerNineteen's year is The Rebuild, and Sunday's import takes them higher among those for whom The Marathon is true, while half their charts are still old ones
- **WHEN** their recap is worked out
- **THEN** their year is still The Rebuild

#### Scenario: seen again after all
- **GIVEN** PlayerTwentyOne's year is The Last Dance, last seen on Phoenix in March, and in January they import 40 dated plays on Phoenix, all from December
- **WHEN** their recap is worked out
- **THEN** their year is The Holdout
