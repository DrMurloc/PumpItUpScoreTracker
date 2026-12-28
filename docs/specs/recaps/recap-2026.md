---
prefix: Y26
---
# The 2026 recap - its slides, in order, and what decides the words on each

## Purpose

The 2026 recap tells a player their own year of Pump It Up, on every mix, in a deck of slides and one card to share:
what kind of year it was and what type of player they are, the chart that beat them, the older mixes, their co-ops,
their flag and their community, and behind the last two slides everything else there was to get. A slide is there only
for the players it's true for. The words are fun and exaggerate on purpose; the numbers in them are right. This spec
says which slides there are and what decides what each says. Who gets which type and kind of year (see Y26TYPE-001,
Y26TYPE-009), the badges and achievements (see Y26BADGE-001, Y26FEAT-001) and how flags and communities rank (see
Y26FLAG-010) have specs of their own, and so do the players who are new, who played only Phoenix or only Rise, or who
have no 2026 at all (see Y26OTHER-001). What every recap shares, from when it's worked out to who may open it, is the
recaps spec's (see DECK-001).

## Requirements

### Requirement: Y26-001 The slides keep one order, and each is there only for whom it's true
The deck MUST hold the slides below in this order, each only for the players the table gives, and MUST NOT leave a gap
or a word where one is missing. The own deck of a player who has a score on a single or double they passed MUST hold six
slides or more. Plays, unless a rule says otherwise, are those on Phoenix 2 (see DECK-002). Where a rule picks one of
several songs, charts, artists or types and two fit it alike, it MUST be the first by name.

| Slide, in this order | Who gets it |
|---|---|
| the cover (see Y26-002) | everybody, but not a new player (see Y26OTHER-001) |
| "Welcome to PIU Scores", "Your name got here first." and "What you walked in with" (see Y26OTHER-003 to Y26OTHER-005) | a new player, in place of the cover |
| "Goodbye, Phoenix" (see Y26-003) | a player who has moved on from Phoenix |
| their year in numbers (see Y26-023) | a player with a play that counts there, on any mix |
| "Ahead of {0} people." (see Y26OTHER-006) | a new player, and one with fewer than 50 plays; after the hardest pass for one who only played Phoenix this year |
| their kind of year (see Y26-004) | everybody |
| their type (see Y26-005) | a player with 50 plays or more |
| "Too early to call." (see Y26-006) | a player with 1 to 49 plays |
| "Your hardest pass" (see Y26OTHER-010) | a player who only played Phoenix, or only Rise, this year |
| "The chart that would not die" (see Y26-008) | a player with five fails or more on one single or double |
| on Rise (see Y26-011) | a player with five charts or more passed on Rise; one who only played Rise this year when one of its first two forms fits them (see Y26OTHER-008) |
| the older mixes (see Y26-009) | a player whose songs come from enough of them |
| their co-ops (see Y26-010) | a player with a [CO-OP] title, or five co-ops passed |
| their flag, and who's under it (see Y26FLAG-001 to Y26FLAG-003) | a player with a country on their account; who's under it when enough others are |
| their community (see Y26FLAG-004) | a player in a community players made where somebody else plays Phoenix 2 |
| "Pick a flag, find your people." (see Y26FLAG-006) | a player with no flag, no such community, or neither |
| the card (see Y26-007) | everybody |
| "More from your year" (see Y26-019) | a player with two doors or more |
| "The Whole Set" (see Y26-021) | a player with a play on Phoenix 2 |
| what comes next (see Y26OTHER-012) | a player who only played Phoenix, or only Rise, this year |
| "Your turn." (see Y26OTHER-017) | anybody else looking, as their last slide |

#### Scenario: fifty plays and no more
- **GIVEN** PlayerOne has 50 plays on Phoenix 2, has passed 12 charts on Phoenix, and has no fail on any chart
- **WHEN** they open their recap
- **THEN** it has the cover, their kind of year, their type and the card
- **AND** neither "Goodbye, Phoenix" nor "Too early to call."

### Requirement: Y26-002 The cover names the player and every game of their year
The cover MUST read "PIU Scores presents", "2026" and the player's name, then every mix they have a score on this
year, older ones included, the one with the most charts this year first, where an old collection on Phoenix (see
Y26-023) counts only when there is nothing else, and a button that leads on: "Step on", on a dance pad. For a player
who only played Rise this year, and for one whose year is The Crossover, it MUST be a keyboard with "Press on".

#### Scenario: two games
- **GIVEN** PlayerTwo has scores on 210 charts on Phoenix 2 and 64 on Phoenix this year
- **WHEN** they open their recap
- **THEN** the cover reads "Phoenix 2. Phoenix."

### Requirement: Y26-003 Goodbye, Phoenix
The slide MUST be shown to a player of Phoenix 2 with 50 or more charts passed on Phoenix who has moved on: ten or
more dated plays on Phoenix 2 since their last one on Phoenix. Where one of the two games has no dated play of theirs,
the passes MUST be enough. It MUST say how many passed charts they left behind and "Phoenix 2 started you at zero.",
and MUST name the day and the chart of their last dated play on Phoenix when there is one and Phoenix 2 still has the
chart, with the year when it was before 2026.

#### Scenario: a last song that's gone
- **GIVEN** PlayerThree has passed 415 charts on Phoenix, and their last dated play there was on a chart Phoenix 2 doesn't have
- **WHEN** they open their recap, 40 dated plays on Phoenix 2 later
- **THEN** the slide reads "415 passed charts left behind."
- **AND** names no song

#### Scenario: somebody who went back
- **GIVEN** PlayerFour played Phoenix 2 in August and has played only Phoenix since
- **WHEN** they open their recap
- **THEN** there is no "Goodbye, Phoenix"

### Requirement: Y26-004 The kind of year, and what happened in it
The slide MUST name the player's kind of year (see Y26TYPE-009), one of the thirteen in the table, with its lines in
the player's own numbers. It MUST say how rare it was, as "One in {0} players had this kind of year.", "Only {0}
players had this kind of year." when fewer than 20 had, or "Nobody else had this kind of year.", and MUST open a page
with what the kind means, how many players had it, the people the player knows that had it too, with the rest behind
them (see DECK-030), and all thirteen with how many had each.

For a year on Phoenix alone the slide MUST also say how many charts the player scored this year, where Y26TYPE-017 can
tell them from older ones and they are ten or more, unless its other lines have said that number already.

| Kind of year | Its lines |
|---|---|
| The Rebuild | how many of their Phoenix passes they've passed again on Phoenix 2, and how many of those came out better, when any did |
| New Ground | "You left the old charts behind.", and how many of the charts they passed on Phoenix 2 they had never passed on Phoenix; for a year on Phoenix alone, how many they passed for the first time |
| The Upgrade | how many old charts they replayed, and on how many they beat their old score; for a year on Phoenix alone, how many old scores they beat |
| The Breakthrough | their hardest singles pass before and now, or their hardest doubles pass, whichever rose more and singles when they rose alike, with the first chart they passed at the new level; for a year on Phoenix alone, the two levels of whichever of the two rose to the higher one, said of singles or doubles and with that chart only when their hardest pass of the other kind was above the old level |
| The Grudge Match | "One chart took over.", and that chart with its fails and passes |
| The Comeback | how many days they were away from both Phoenixes, the day they were back, and their plays on both since |
| The Climb | the level they started at and the one they finished at; for a year on Phoenix alone, their competitive level then and now, to one decimal |
| The Marathon | "You were on a pad {0} days." |
| The Debut | "Your story here starts this year.", with their first dated play on Phoenix 2 and its day, unless they have a dated play from before it on Phoenix or on Rise; or "This is the year you really got going."; and for a year on Rise alone which player they were to bring Rise scores (see Y26OTHER-008) |
| The Cameo | how many songs they stopped by Phoenix 2 for, in how many sessions when any is dated; and from 20 Phoenix passes on, how many of those say they know their way around |
| The Holdout | "Phoenix 2 came out. You stayed.", and their plays on Phoenix since and over how many days, or the day they were last seen there |
| The Last Dance | the month they were last seen on Phoenix, "before Phoenix 2 came out" for a day before 25 June 2026 and "just as Phoenix 2 came out" from then on; and from ten charts on, "{0} passed charts, right where you left them." |
| The Crossover | "You moved from the pad to the keyboard.", and their charts on Rise, either more than on both Phoenixes together or with none on a pad this year |

#### Scenario: nothing came out better
- **GIVEN** PlayerFive's year is The Rebuild, with 61 old charts passed again and none of them with a higher score
- **WHEN** they open their recap
- **THEN** the slide reads "You've won back 61 old passes." and says nothing of better ones

#### Scenario: an old pass on a chart that's gone
- **GIVEN** PlayerSix's hardest single on Phoenix was an S22 that Phoenix 2 doesn't have, and their hardest on Phoenix 2 is Iolite Sky S23, the first S23 they passed there
- **WHEN** their year is The Breakthrough
- **THEN** the slide reads "Your hardest singles pass on Phoenix was S22. Now it's S23: Iolite Sky."

### Requirement: Y26-005 The type, and why
The slide MUST name the player's type, one of sixteen (see Y26TYPE-001), with one line for the habit it rests on, that
habit in the player's own numbers (see Y26BADGE-025), and "{0} of {1} players are one.", counted among everybody who
has a type. A Wild Card whose type rests on no habit MUST read "No pattern anyone could name.", with how many songs
they passed, how many artists those songs are by, and the lowest and the highest level they passed, co-ops aside. The
slide MUST open a page that says why: each habit of the type the player has, with what it means, its number, and what
share of the players it's measured for they're ahead of, "Hardly anybody does this more than you." above 99%; the
people the player knows of the same type, with the rest behind them (see DECK-030); and all sixteen with how many
players each.

#### Scenario: a masher
- **GIVEN** PlayerSeven is a Pump Mashter with 1.6 times the usual Bads and 0.7 times the usual Misses on hard first passes, one of 12 among 230 players with a type
- **WHEN** they open their recap
- **THEN** the slide reads "When a chart gets too fast, you stomp through it.", "On hard first passes: 1.6 times the usual Bads, 0.7 times the usual Misses." and "12 of 230 players are one."

### Requirement: Y26-006 Too early to call
A player with 1 to 49 plays on Phoenix 2 MUST read "Too early to call." in place of a type, with no word on how many
plays are missing, and MUST have a type the first time their recap is worked out with 50 plays or more.

#### Scenario: six to go
- **GIVEN** PlayerEight has 44 plays on Phoenix 2
- **WHEN** they open their recap
- **THEN** it reads "Too early to call." and promises them nothing

### Requirement: Y26-007 The card
The card MUST lead with the player's type and its line, their kind of year under it, and MUST lead with the kind of
year when there is no type or the type is Wild Card. Below them it MUST show up to three lines that back it up (see
Y26-013), each with a name and what the player did, a chart by name where there is one. It MUST carry the player's
name and picture, MUST NOT set a number of theirs beside a higher one of other people's, and MUST NOT show two things
that contradict each other. A line with a page behind it MUST open it.

#### Scenario: a Wild Card
- **GIVEN** PlayerNine's type is Wild Card and their year The Grudge Match
- **WHEN** they reach the card
- **THEN** it leads with The Grudge Match and "One chart took over."
- **AND** doesn't say Wild Card

### Requirement: Y26-008 The chart that would not die
The slide MUST be shown to a player with five fails or more on one single or double, except when their year is The
Grudge Match, which tells it already. It MUST name the chart with the most fails, how many there were and how many
times the player has passed it, and "It's still waiting." when they never have. Here and for The Grudge Match, a run
the player stopped on purpose MUST NOT count as a fail, and neither MUST one where 5% of the notes or fewer were a
Perfect, a Great or a Good. Of more than 1,000 tries on it the last 1,000 MUST be the ones that count.

#### Scenario: nobody on the pad
- **GIVEN** PlayerTen has four fails on Vector S22 and a fifth run on it where 12 of 1,050 notes were hit
- **WHEN** their recap is worked out
- **THEN** that run isn't a fail, and there is no "The chart that would not die" for it

### Requirement: Y26-009 The older mixes, in one of three forms
The slide MUST take the first form in the table that fits. The older mixes are those before Phoenix that Phoenix 2
still has a song from, The 1st Dance Floor to XX, and a song MUST count for the mix it first appeared in. An old
collection on Phoenix (see Y26-023) MUST NOT count, except a new player's. The pair of songs MUST come from one day on
Phoenix 2: the day's first song from the oldest mix and its first from the newest, on the day where those lie most
years apart, then where they were played closest together. The first and the last form MUST tell such a pair too, from
eight years apart; how many minutes lay between MUST be told when it was 90 or fewer.

| Form | When | It says |
|---|---|---|
| "Every Pump Since 1999" | songs played this year on Phoenix or Phoenix 2 come from all the older mixes but three at most, The 1st Dance Floor's among them | how many of how many, and which ones are missing |
| "Time Machine" | two songs 15 years or more apart, played on one day | the two songs and their years |
| "Songs from {0} older Pumps" | the songs come from ten older mixes or more | how many older mixes are still in the game |

#### Scenario: three missing
- **GIVEN** PlayerEleven played songs from 19 of the 22 older mixes this year, all but The Rebirth, Exceed 2 and Zero
- **WHEN** they open their recap
- **THEN** the slide is "Every Pump Since 1999" and reads "The Rebirth, Exceed 2 and Zero would finish the set."

#### Scenario: a year without dates
- **GIVEN** PlayerTwelve's scores have no dates, and their songs come from 14 older mixes
- **WHEN** they open their recap
- **THEN** the slide is "Songs from 14 older Pumps", with no pair of songs

### Requirement: Y26-010 Their co-ops
The slide MUST be shown to a player who holds a [CO-OP] title on Phoenix 2 (see TITLE-002) or has passed five co-ops
or more there. With a title it MUST name the highest, how many of the mix's co-ops they've passed, and how many of the
players with a [CO-OP] title got that far, or how many there are when it's the first. Without one it MUST say how many
co-ops they've passed, how many there are, and how many points of CO-OP Rating the first title is away (see
RATING-006). It MUST show every rung of the ladder with how many players reached it, and how many co-ops for two,
three, four and five people the player has passed. The title and the CO-OP Rating MUST be those they have when the
recap is worked out.

#### Scenario: before the first title
- **GIVEN** PlayerThirteen has passed five co-ops on Phoenix 2, holds no [CO-OP] title, and their CO-OP Rating is 640
- **WHEN** they open their recap
- **THEN** the slide reads "Five co-ops passed" and "The first [CO-OP] title is 360 points away."

### Requirement: Y26-011 On Rise, in one of three forms
The slide MUST be shown to a player with five charts or more passed on Rise or Rise Arcade, both counting together (a
year on Rise alone: see Y26OTHER-008), in the first form of the table that fits. A chart played both ways is one
they've passed on a pad, on Phoenix or Phoenix 2, and on Rise, the better score of each side against the other's (see
Y26BADGE-023). A top score is one on a Rise chart, each of the two modes apart, that nobody here has beaten, ties
included, where three people or more have a score. In the first two forms how many charts they've passed on Rise MUST
be left out for a player whose year is The Crossover or who only played Rise this year: another slide says it.

| Form | When | It says |
|---|---|---|
| "Your hands won.", "Your feet won." or "Too close to call." | five charts or more played both ways | how many each side won, on how many charts, with how many ties; the chart won by the most, among those where both scores are 800,000 or more when there are any; and on how many charts nobody here beats them, or how many they've passed on Rise when there are none |
| "Top score here on {0} charts.", or on the one, by its name | a top score | that nobody on PIU Scores has a better one, and how many charts they've passed on Rise |
| "Shoes off." | otherwise | how many charts they've passed on Rise, and the hardest of them with its score |

#### Scenario: four each
- **GIVEN** of PlayerFourteen's eight charts played both ways the feet win four and the hands four
- **WHEN** they open their recap
- **THEN** the slide reads "Too close to call." and names no chart

### Requirement: Y26-012 The page behind the Rise slide
"You on Rise" MUST list the charts played both ways with both scores, the winning side's first and its widest win on
top; the player's top scores, with how many others have a score on each; and how far they got: the charts passed, the
Perfect Games and the hardest chart. Each list MUST show 24 charts, and the rest behind them (see DECK-030).

#### Scenario: a long list
- **GIVEN** PlayerFifteen's hands won 130 charts and their feet two
- **WHEN** they open "You on Rise" and choose "and 106 more"
- **THEN** all 130 of the hands' charts are listed

### Requirement: Y26-013 What backs up the card
The card MUST take three lines from the table, going down it in order and adding what each row gives for as long as it
says, skipping what Y26-014 keeps off. How many people have an achievement MUST be counted when the recap is worked out
(see DECK-028).

| Order | The line | Taken |
|---|---|---|
| 1 | their place in the world (see DECK-011) | when it's 20th or better |
| 2 | Feet First or Look, No Feet! | when they hold one of them |
| 3 | their hardest pass: the highest level among singles and doubles, then the best score | when there's no line yet |
| 4 | the achievements 60 people or fewer have, the rarest first | until there are two lines |
| 5 | their badges, from the one they rank highest in (see Y26TYPE-004), without the ones their type can rest on, Stretch First for a Regular, and None of the Above | until there are two lines, or three when one names a single or double |
| 6 | their hardest pass | when no line names a single or double |
| 7 | more badges, as in row 5 | until there are three |
| 8 | the achievements 350 people or fewer have, the rarest first | until there are three |
| 9 | the chart where they're ahead of the most people (see DECK-012) | when that's ten people or more |
| 10 | their hardest pass | until there are three |
| 11 | their best score on a single or double | until there are three |
| 12 | how many charts they've passed | until there are three |

#### Scenario: a quiet year
- **GIVEN** PlayerSixteen has no place in the world, no badge, no achievement fewer than 400 people have, and is ahead of 96 people on QUATTUORUX S15; their hardest pass is Do the Dance S15
- **WHEN** they reach the card
- **THEN** it's backed up by their hardest pass, the 96 people and their best score

### Requirement: Y26-014 What keeps a line off the card
A line MUST be passed over, and the next one in Y26-013 tried, in each case of the first table, and when the card
already has the badge or achievement beside it in the second.

| Passed over | When |
|---|---|
| any line about a song | the song is on the slide "Ahead of {0} people." or "The chart that would not die", is the chart of The Grudge Match, or is on the card already |
| Technically, Number One in the World | their place in the world is told already |
| a badge that contradicts their type | the type's row in Y26TYPE-006 names it |
| No Second Dates | their year is New Ground, The Rebuild or The Upgrade |
| BanYa Raised You Right | their year is New Ground |
| Clearly Has Friends, Friendship Is Magic, and a [CO-OP] title of Special Snowflake's | they have the slide about their co-ops |
| the second of Completionist and You Know Pump It Up Doesn't Do Lamps, Right? | the first is on the card |
| How Low Can You Go? | their lowest pass on record is under 100,000 |
| Is It Monday Yet? | they earned it on the Daily Step and played the Weekly Charts in fewer than half of their weeks |
| The Last Stand, Not on My Watch, One of One, One Small Step, Full House, Just Hold On (To All Fighters) and Any Day Now | always: they have no line of their own, and the last has its own door (see Y26-016) |

| This badge or achievement | is never beside |
|---|---|
| Goes Down Swinging | Exit, Stage Break |
| The Usual, Please | No Second Dates |
| Rough Game, Good Time | Sightread or Secret Practice?, It's Called Great for a Reason, If at First You Don't SSS |
| Left It on Read | No Arrow Left Behind |
| Are We There Yet? | Places to Be |
| Do You Work Here? | Just One Credit |
| What's the Other Pad For? | Who's Got Player 2? |
| New Song Smell | BanYa Raised You Right |

#### Scenario: two that fight
- **GIVEN** PlayerSeventeen's highest ranked badges are Rough Game, Good Time and then It's Called Great for a Reason, and neither is behind their type
- **WHEN** their card is put together
- **THEN** it can have the first, and not the second

### Requirement: Y26-015 Nothing is said twice
A type's name MUST stand on two slides at most, its own and the card. A badge, an achievement, an artist and a place
in the world MUST be told once in a deck, but for a new player's place in the world, which the card tells again (see
Y26OTHER-004): the slides choose first, then the card, then the doors of More from your year, and what is taken MUST
give way to the next that fits. An artist who has been told MUST count as told in every credit that names them, in any
spelling (see Y26BADGE-021). A song can come back, except where Y26-014 and Y26-017 keep it away. The deck of a player
who only played Phoenix or only Rise this year MUST NOT be held to this: its card repeats its slides. The year in
numbers and the page behind it (see Y26-023 and Y26-025) MUST NOT take anything from the others and MUST NOT give way to
them.

#### Scenario: a community of mashers
- **GIVEN** PlayerEighteen is a Pump Mashter and mashes hardest of the eight in their community
- **WHEN** they open their recap
- **THEN** their community's slide reads "Nobody mashes harder than you." and not Pump Mashter

### Requirement: Y26-016 The doors of More from your year
The player MUST have each door below that has what it takes, in this order, unless Y26-017 keeps it out. All charts
and cuts of a song count as that song, except where a door names a chart. A night MUST end after eight hours without a
song together.

| Door | It tells | It takes |
|---|---|---|
| "Hardest pass" | the highest level they've passed among singles and doubles, on the chart with the best score there whose song isn't taken | not told on the card, and no chart of that level named by The Breakthrough |
| "Stuck in Your Feet" | the song they played in the most sessions | three sessions |
| "Blame These People, Thank These People" | the step artist furthest above everybody's share when that's twice as often or more, measured as Y26BADGE-021 does over ten plays and three songs or more, and otherwise the one in the most sessions; and the song artist in the most sessions | three sessions; a chart whose step artist, or a song whose artist, isn't known counts for nobody, and a step credit of ANDAMIRO, the company, neither |
| "Your love life" | two songs or more and what they were to the player (see Y26-018) | four sessions |
| "You vs. the old you" | of the charts they've passed on Phoenix and Phoenix 2 with different scores, how many each of the two won | ten such charts and 50 plays, and a year that isn't The Upgrade or The Rebuild |
| "Dance Partner" | the person they finished the most songs together with (see Y26BADGE-022), how many, and over how many nights | five songs; not when Everybody's Player Two or Joined at the Bar is behind their type or on their card |
| "World Famous" | their place in the world (see DECK-011) | 50th or better, not told yet |
| "Where the time went" | the hours at the arcade, from the first play of each session to its last plus 150 seconds, and the hours with a song on, where a song that broke off counts as in Y26-023 | 30 dated plays and a date on 70% of all their plays; three hours there and one with a song on, and an hour more there than with a song on |
| "What you pulled off" | the rarest achievement not told yet that Y26-014 gives a line | that 160 people or fewer have it |
| "Fan Club President", or "More than most" for a player without that badge | the song artist whose share of their plays is furthest above everybody's (see Y26BADGE-021) | 2.5 times as often, ten plays, three songs, and 50 plays in all; not when that badge is behind their type |
| "Owes You One" | the chart with the most notes that they passed with exactly one Miss and no Bad | one such pass |
| "Third Cabinet's the Charm" | how many charts they've passed on XX, Phoenix and Phoenix 2 alike | five charts |
| "Who's Got Player 2?" | how many co-ops they've passed on Phoenix, by Phoenix's own list of them | five co-ops; no slide about their co-ops, and no type that rests on them |
| "Any Day Now" | the single or double they've played most with a best score of 995,000 to 999,999 | five plays |

#### Scenario: only tried on XX
- **GIVEN** PlayerNineteen has passed nine charts on Phoenix and Phoenix 2, four of them on XX too, and failed the other five there
- **WHEN** their doors are put together
- **THEN** there is no "Third Cabinet's the Charm"

### Requirement: Y26-017 What keeps a door out
A door MUST go to the next thing it could tell, and be left out when there is none, when its song is on the slide
"Ahead of {0} people." or "The chart that would not die", on the card or behind an earlier door; when its badge or
achievement is told already or behind their type; and when "Blame These People, Thank These People" already thanks its
artist. The song of the door "Hardest pass" MUST stay free for the others.

#### Scenario: the next best song
- **GIVEN** PlayerTwenty played Do the Dance in nine sessions and Slam in seven, and Do the Dance is on their card
- **WHEN** their doors are put together
- **THEN** "Stuck in Your Feet" tells Slam, in seven sessions

### Requirement: Y26-018 Your love life
Each song MUST have one part at most, the parts tried in the order of the table and each going to the song it says,
and the door MUST name every part that has one.

| Part | The song |
|---|---|
| It's complicated | played five times or more over two sessions or more, and passed 40% of those times or fewer; the most played |
| The ex | in three sessions or more, and then in none of the last 35% of the player's sessions, or of the last four when that's more; the one in the most sessions |
| New crush | in two sessions or more, the first of them among the last 35% of the player's sessions and the latest among their last three; the one in the most sessions |
| The fling | played three times or more in one session and never in another, when that session isn't among their last three; the most played |

#### Scenario: an ex
- **GIVEN** of PlayerTwentyOne's 20 sessions, Witch Doctor was in the 2nd, 5th and 9th and in none since
- **WHEN** their love life is put together
- **THEN** The ex is Witch Doctor: it has been out of the last eleven, and seven would have been enough

### Requirement: Y26-019 More from your year
The slide MUST be shown when two doors or more have something to tell (see Y26-016), as a wall of doors in that order,
each with its name and its line. Each MUST open the page Y26-020 gives, on the chart, the song or the person its line
names.

#### Scenario: one door
- **GIVEN** PlayerTwentyTwo's only door would be "Owes You One"
- **WHEN** they open their recap
- **THEN** there is no "More from your year"

### Requirement: Y26-020 What is behind each door
Each door's page MUST show what the table gives, all of it unless the table says how many, and MUST name a person only
as DECK-014 says.

| Door | Its page |
|---|---|
| Hardest pass | the chart and its score, and the hardest pass of the other type |
| Stuck in Your Feet | the song and its sessions, up to four more songs they came back to, up to five charts they played in the most sessions, and the song of each month |
| Blame These People, Thank These People | the five step artists and the five song artists in the most of their sessions, and the two its line names, with how many sessions each was in, however they are credited |
| Your love life | each song and its story: plays and passes for It's complicated, the sessions and the last day for The ex, the sessions and over how long for New crush, the plays for The fling |
| You vs. the old you | both numbers, the chart they beat by the most, up to three more they beat, and the three old scores that still stand furthest above |
| Dance Partner | the two of them, up to six of the songs, how often both played the same chart, and who had the better score there more often |
| World Famous | the place and its chart, how many share a first place, who of them the viewer may see and behind them (see DECK-030), or behind "{0} players" when that's nobody, the rest by the name and the picture on the official board (see RANKINGS-019), how many of the world's boards carried the player's name this year and how many still do, and up to seven next best places |
| Where the time went | the hours, and how many went to waiting in line or picking the next one |
| What you pulled off | that achievement and the player's others worth telling, the rarest first, with how many players have each |
| Fan Club President, More than most | the artist, how many plays, and up to three of their songs with the sessions each was in |
| Owes You One | the chart, its notes, the one Miss and the score |
| Third Cabinet's the Charm | the five best of those charts, with the score on Phoenix and on Phoenix 2 |
| Who's Got Player 2? | how many co-ops for two, three, four and five people Phoenix 2 has and how many of them the player has passed, and up to four people they know who play co-ops |
| Any Day Now | the chart and its best score, and everybody the player knows with the same achievement, with the rest behind them (see DECK-030), each with their chart |

#### Scenario: a partner a visitor may not see
- **GIVEN** public PlayerTwentyThree's dance partner is private PlayerTwentyFour
- **WHEN** a visitor who isn't signed in opens the door "Dance Partner"
- **THEN** the page tells the songs and the nights, and names nobody

### Requirement: Y26-021 The Whole Set
The slide MUST read "{0} of 115 are yours." from three up and "115 things to find." below that, counting the player's
type, kind of year, badges and achievements. It MUST show all 115, 16 types, 13 kinds of year, 43 badges and 43
achievements, from the one most people have to the one fewest do, the player's lit, each with how many have it, out of
how many, and who has it among the people the player knows, as far as the viewer may see them (see DECK-014). Choosing
one MUST open its page (see Y26-022). How many it's out of MUST be as the table says. The player MUST count with what
their own recap says they have, and a second account (see DECK-010) in place of the first. Its pictures MUST NOT load
before the viewer gets near it.

One of them MUST be open at a time. A swipe, the wheel, the arrow keys, Page Up, Page Down and a press on the scale
beside them MUST lead through them, and the deck MUST go on only at either end. One notch of the wheel at the title
MUST open the first of them, and one at the first MUST lead back to the title. One of the four kinds alone MUST be
there to choose. Folding, unfolding and turning the screen MUST keep the open one, and closing a page MUST lead back
to it, also when the page was reloaded in between.

| Things | Out of |
|---|---|
| types | everybody with a type |
| kinds of year | everybody with a recap |
| badges and achievements | everybody with a play on Phoenix 2 |
| Feet First and Look, No Feet! | everybody with a score on Rise or Rise Arcade |

#### Scenario: a first evening
- **GIVEN** PlayerTwentyFive has three plays, a kind of year and one achievement
- **WHEN** they reach the last slide
- **THEN** it reads "115 things to find."

### Requirement: Y26-022 One of the 115
The page of a type, a kind of year, a badge or an achievement MUST say what it takes in one line, how many players
have it, what the player did for it when it's theirs, and who has it: the people the player knows whom the viewer may
see, by name, with the rest behind them (see DECK-030), or behind "Who has it" when nobody is named before them, and
somebody who has it through a Private community alone only for whoever may read that one (see Y26FLAG-005). The player
MUST read how many of them they know, "Nobody else you know. Yet." when they alone have it, and "Nobody you know. Yet."
when they don't have it and know nobody who does; anybody else looking MUST read nothing about whom the player knows. A
Wild {Name} Appeared MUST carry the name of the player it's told of.

On an achievement's page everybody named MUST have the line their own recap has for it, whoever's recap it's opened
from, and The Last Stand and One Small Step, which have no line in a deck, MUST name their chart. The National Anthem,
Fan Club President and One Folder at a Time MUST have theirs for everybody too: the song, the artist or the folder.
What every other badge says about how somebody plays MUST stay in their own recap.

#### Scenario: the only one in sight
- **GIVEN** PlayerTwentySix has The Full Report Card, three players have it, and they know neither of the others
- **WHEN** they open its page
- **THEN** it shows what they did for it, "Nobody else you know. Yet." and "and 2 more"

#### Scenario: everybody's own chart
- **GIVEN** PlayerTwentySix knows PlayerSixteen and PlayerSeventeen, and both have No Arrow Left Behind
- **AND** PlayerSeventeen's own page asks about the chart of their Any Day Now
- **WHEN** PlayerTwentySix opens the page of No Arrow Left Behind
- **THEN** each of the two has their chart and their Bads beside their name

### Requirement: Y26-023 The year in numbers
The slide MUST show the arcade machine from the front, with a keyboard in place of its pads for a player who only played
Rise this year or whose year is The Crossover. On it MUST stand these numbers, from every play on record in the year, on
every mix; on the older mixes, which keep one play of a chart, that one. A button MUST open the page with all of them
(see Y26-025).

| On the machine | What it says |
|---|---|
| the sign on top | the mix with the most plays, and how many when there are others; beside it up to three more with their plays, or two and "{0} more" with the plays of the rest, which opens the page of Y26-025 |
| the screen | the year's result (see Y26-024) |
| the two speakers | how many songs, and the play time: hours of music from 100 minutes up, minutes below that |
| in front, in gold | every step of the year, and "More than {0} of players." when at least half of everybody with a recap took fewer, never rounded up |

They MUST be counted like this, on the slide and on the page behind it:

| Number | How it's counted |
|---|---|
| steps | a play with judgments counts its five judgments together; a finished chart without them, passed or not, counts its own number of steps; a play that broke off without them isn't counted. A play with a score was finished |
| play time | the length of the song; one that broke off counts as far as its judgments got, and in full when it has none |
| songs, charts and artists | different ones; the same song on two mixes is one |
| letter grades | every pass with a score, by its own mix's scale; the scores of the older mixes count for nothing here |
| plates | every pass with one, which leaves out Rise's marks; for a player who only played Rise, its three marks alone: Perfect Game, Full Combo and No Miss |

An old collection isn't this year's. When nobody can tell a player's scores of this year on Phoenix from older ones
(see Y26TYPE-017), what came in there without a date on the first such day of the year MUST NOT count, and neither
MUST what came in on a later one that brought more than 50 for each day since the one before, more than anybody
passes; what came in on any other day MUST. A new player (see Y26OTHER-001) keeps them all, but "More than {0} of
players." MUST go by everybody's steps without them, the new player's own too.

#### Scenario: a collection from years before
- **GIVEN** PlayerThirty was last rated on Phoenix in May 2024, saved one pass there without a date on 19 January 2026, 2,000 on 3 February and 40 more on 20 June, and has 12 plays on Phoenix 2
- **WHEN** their year is counted
- **THEN** it has 52 plays

#### Scenario: somebody new with an old collection
- **GIVEN** PlayerThirtyOne is new, and their first import brought 900 passes on Phoenix without a date
- **WHEN** they open their recap
- **THEN** all 900 count, and "More than {0} of players." isn't said

#### Scenario: a chart that never came with judgments
- **GIVEN** PlayerTwentySeven finished a chart of 1,050 steps that came without judgments, played one of 1,200 steps to its end with judgments, and broke off a third after 400 judged steps
- **WHEN** their year is counted
- **THEN** it has 2,650 steps

#### Scenario: a song that broke off
- **GIVEN** PlayerTwentyEight's only play broke off a two-minute song after 300 of its 900 steps
- **WHEN** their play time is counted
- **THEN** it's 40 seconds

### Requirement: Y26-024 The result on the machine's screen
The screen MUST have two sides. The first MUST show Perfect, Great, Good, Bad and Miss of every play that came with
judgments, the line their shares make, the longest combo, and "From {0} of {1} plays" when some came without. The second
MUST show how many passes got each letter grade and each plate, best first, without those that never came up, and how
many passes that counts. A player without judgments MUST get the second side alone, and one who also passed nothing how
many songs they failed.

The screen MUST go over to the second side by itself once, five seconds after the slide came into view, and MUST stay
there. A press on the screen, or on one of the two lamps under it, MUST go to either side at any time, and from then on
it MUST NOT change by itself. For a viewer whose device asks for less motion it MUST NOT change by itself at all, and
without scripts the lamps MUST still work.

#### Scenario: somebody was quicker
- **GIVEN** a viewer pressed the second lamp after two seconds and the first one a second later
- **WHEN** ten more seconds pass
- **THEN** the screen still shows the judgments

### Requirement: Y26-025 Every number
The page behind the slide MUST read "The machine kept count.", or "The game kept count." for a player who only played
Rise this year, and MUST list the groups below in this order, each only when it has something to say. The minutes of the
mixes MUST add up to their sum.

| Group | What stands there |
|---|---|
| mixes | the plays, steps and play time of each, the most played first, and their sum. A mix whose steps nobody knows has none |
| judgments | the five, each with its share, their sum, and how many plays they come from |
| time, from plays with a date | how many those are, days, sessions, the hours at the arcade as in "Where the time went" and without Rise, the session that lasted longest, and the day with the most steps |
| letter grades, then plates | as on the screen |
| levels | the plays on each level, singles beside doubles and half-doubles; co-ops in one line |
| months | the plays with a date in each month, from two months up |
| the rest | songs, charts, artists, step artists, passes, fails, Perfect Games, the average level, the longest combo and its chart, plays without a Bad or a Miss, the average score of a pass, and the scores of all passes added up |

#### Scenario: two mixes, one minute
- **GIVEN** PlayerTwentyNine danced 80 seconds on Phoenix 2 and 80 seconds on Rise
- **WHEN** they open the page
- **THEN** the minutes of both lines add up to the three minutes of the sum
