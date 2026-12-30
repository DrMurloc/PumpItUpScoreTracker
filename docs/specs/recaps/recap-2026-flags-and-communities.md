---
prefix: Y26FLAG
---
# The 2026 recap's flags and communities - what a group is best at, and who is in it

## Purpose

The 2026 recap puts a player among other people: everybody under the flag of their country, and the members of a
community they belong to. It says what each group is best at, shows its people by name wherever the viewer may see
them, and asks once for what is missing. Behind the slides are every board, everybody by name, and a page for each
person. This spec says what those slides and pages show, how the groups rank on twenty-one boards, and which community
a player's recap shows. Who may be named is the recaps spec's (see DECK-014), and communities themselves have their
own (see PLACE-001).

## Requirements

### Requirement: Y26FLAG-001 The flag, and what it's best at
The slide MUST name the country on the player's account over its flag. For a flag with five players or more (see
Y26FLAG-010) it MUST say, by name, up to three boards the flag is first at among all such flags; when it's first at
none, up to three it's in the top three at; and when there are none of those either, that it's one of how many. Each
board named MUST show the flags around it with their figures. It MUST add "{0} of the world's boards carry your name."
for a player whose own tag is on three official chart boards or more in the latest finished week (see SWEEP-011).

#### Scenario: first at one thing, second at two
- **GIVEN** PlayerOne's flag is first of 18 at K-Pop and second at two other boards
- **WHEN** they open their recap
- **THEN** the slide names K-Pop alone

### Requirement: Y26FLAG-002 A flag with a few players
A flag with fewer than five players on Phoenix 2 MUST have no place on any board. The slide MUST say no more than how
many there are, the player being one of them, or "You're the only one here under this flag. So far.".

#### Scenario: the first of a country
- **GIVEN** nobody else with PlayerTwo's country on their account plays Phoenix 2
- **WHEN** they open their recap
- **THEN** the slide reads "You're the only one here under this flag. So far."

### Requirement: Y26FLAG-003 Who's under the flag
A slide about its people MUST follow when ten or more players under the flag have a type that isn't the player's. It
MUST name the three most common of those types with how many players each, and read "You know {0} of them." when the
player shares a community players made with three or more of the others, and "You're one of {0}." otherwise. For
anybody else looking it MUST read the second (see DECK-015).

#### Scenario: a big flag, few acquaintances
- **GIVEN** 40 players are under PlayerThree's flag, 25 with a type other than theirs, and PlayerThree shares a community with two of them
- **WHEN** they open their recap
- **THEN** the slide reads "You're one of 40."

### Requirement: Y26FLAG-004 The community, with everybody in it
The slide MUST be shown to a player who belongs to a community players made, never World or a country's, where
somebody else plays Phoenix 2 (which one: see Y26FLAG-015). It MUST show its name, how many of its players play
Phoenix 2, and its people around the player, those the viewer may see by name and picture (see DECK-014). It MUST say
up to two boards the community is first at among communities, or in the top three at when it's first at none, leaving
out what the slide of the flag has said; and with neither, the most common type other than the player's, when three or
more there have it. Its title gives way to the ones in Y26FLAG-016.

#### Scenario: what the flag has said
- **GIVEN** the slide of PlayerFour's flag names K-Pop, and their community is first at K-Pop and at Title charts
- **WHEN** they open their recap
- **THEN** the slide of their community names Title charts alone

### Requirement: Y26FLAG-005 A private community is there for its members alone
Whoever isn't a member of a Private community (see CMTY-006) MUST get every recap as if nobody in it were in that
community.

#### Scenario: a visitor
- **GIVEN** public PlayerFive is in Example Crew, a Private community, and in no other that players made
- **WHEN** a visitor opens their recap
- **THEN** it has no slide of a community, and nobody is in it whom PlayerFive knows from Example Crew alone
- **AND** no board of the communities is there

#### Scenario: an open one beside it
- **GIVEN** PlayerFive dances most with the members of Example Crew, and is in Step Club as well, which anybody may read
- **WHEN** a rival of theirs who isn't in Example Crew opens their recap
- **THEN** the slide shows Step Club, and on its boards nothing stands where Example Crew would

#### Scenario: somebody else in it
- **GIVEN** PlayerSix is in Example Crew too, which would be third at K-Pop among the communities anybody may read
- **WHEN** they open PlayerFive's recap
- **THEN** the slide shows Example Crew, and on that board it's third

#### Scenario: something it alone gives
- **GIVEN** PlayerFive has The Last Stand for a chart that only the others in Example Crew have tried
- **WHEN** PlayerSix and a visitor each open their recap
- **THEN** PlayerSix finds The Last Stand among what PlayerFive has, and the visitor doesn't

#### Scenario: something it gives beside an open one
- **GIVEN** PlayerFive has The Last Stand both in Example Crew and in Step Club, which anybody may read
- **WHEN** a visitor opens its page in PlayerFive's recap
- **THEN** PlayerFive has it there, and no chart is named

### Requirement: Y26FLAG-006 Pick a flag, find your people
A player with no country on their account, in no community Y26FLAG-004 shows, or neither, MUST see one slide that asks
for what is missing, once, as the table says. It MUST NOT be shown to anybody else looking.

| Missing | Its title | It leads to |
|---|---|---|
| both | "Pick a flag, find your people." | `/Account` |
| the flag | "Pick a flag." | `/Account` |
| the community | "Find your people." | `/Communities` |

#### Scenario: a flag and no community
- **GIVEN** PlayerSix has a country on their account and belongs to World and that country's community alone
- **WHEN** they open their recap
- **THEN** the slide reads "Find your people." and leads to `/Communities`

### Requirement: Y26FLAG-007 Every board
The page behind both slides MUST list every board of the flags and of the communities, the one where the player's own
stands best first, each with its first five and always the player's own flag or community, wherever it stands, its
place and figure included, and what the board counts. A player whose flag isn't ranked MUST see the communities alone,
and one without a community the flags; one whose community isn't ranked still sees where the others stand.

#### Scenario: twelfth at Hardmode
- **GIVEN** PlayerSeven's flag is 12th at Hardmode
- **WHEN** they open Hardmode among the boards of the flags
- **THEN** it shows the first five and, under them, their flag as 12th

### Requirement: Y26FLAG-008 Everybody, by the way they play
Behind the community, and behind the people under the flag, MUST be a page with everybody in it by type, unless the
community's slide shows them all already: how many of each, and those the viewer may see by name and picture, each
opening their page (see Y26FLAG-009); the others MUST be counted under their type (see DECK-014).

#### Scenario: five Grinders, two of them in sight
- **GIVEN** Example Crew has five Grinders, and a visitor may see two of them
- **WHEN** the visitor opens everybody in Example Crew
- **THEN** two are named under "5 Grinders", with "3 private"

### Requirement: Y26FLAG-009 One person's page
Wherever a recap names somebody, choosing them MUST open a page with their name and picture, their flag, the community
of the recap when they're in it too, their type and kind of year, the badges and achievements both have, and all they
have besides, the rarest first, each with the chart, the song, the artist, the folder or the title it's about, when it's
about one; and one story, a chart and what happened on it, when they have one. It MUST show nothing else of their
recap. The story MUST be the one Any Day Now tells of them when they have it, and otherwise that of the
first of these they have: Ten Notes From Home, Round Eleven, The Long Way to a Million, First Through the Wall,
Technically, Number One in the World, What's Everyone Complaining About?, No Arrow Left Behind, I'll Be Back, Okay,
Now I Can Go Home, And Stay Down, Taco Cat, A Cool Million, One. Single. Great. and The Whole Song and Dance.

#### Scenario: something to ask about
- **GIVEN** PlayerEight has played Conflict D21 14 times with a best of 996,020
- **WHEN** PlayerNine, who shares Example Crew with them, opens PlayerEight's page in their own recap
- **THEN** it asks about Conflict D21, with the 14 plays and the 996,020

#### Scenario: which song it was
- **GIVEN** Hyperion opened nine of PlayerEight's 21 sessions, so they have The National Anthem
- **WHEN** PlayerNine opens PlayerEight's page in their own recap
- **THEN** Hyperion stands under The National Anthem

### Requirement: Y26FLAG-010 Which groups are ranked
Flags and communities MUST be ranked apart, on the same boards. A flag is everybody with that country on their
account, a community one that players made, never World or a country's (see PLACE-001). A Private one MUST be ranked
only in a recap that shows it (see Y26FLAG-005), beside those anybody may read. A group MUST have five or more players
with a dated play on Phoenix 2 to be ranked, and only they MUST count, except for "Best scores on the site", where
everybody there with a recap MUST. Second accounts MUST be left out (see DECK-010). Equal figures MUST share the
better place.

#### Scenario: four who play and forty who don't
- **GIVEN** Example Crew has 44 members, and four of them have a dated play on Phoenix 2
- **WHEN** communities are ranked
- **THEN** Example Crew is on no board

### Requirement: Y26FLAG-011 The twenty-one boards
Each board MUST be counted as the table says, over Phoenix 2 in the time the recap covers, a day being each player's
own (see Y26BADGE-009). The boards named "per player" MUST take the player in the middle of the group, or halfway
between the two in the middle, and those from "Full Songs and Remixes" down the average over the group.

| Board | What's counted |
|---|---|
| Best scores on the site | charts where one of them has the best score on PIU Scores, ties included, however it was recorded |
| First to pass a chart | charts whose earliest dated pass on PIU Scores from an official import is by one of them |
| Names on the world's boards | official chart boards with one of them on it in the latest finished week, rows PIU Scores added itself left out |
| Days in a row on a pad | the longest run of days with a dated play by any of them; for a flag, plays on Phoenix since 1 July 2026 and people who only play Phoenix count too |
| Co-ops passed together | the co-ops one of them or more has passed |
| Perfect Games per player | charts with a Perfect Game |
| Passes at 24 and up | singles and doubles passed at level 24 or higher, everybody's added up, so one that two of them passed counts twice |
| Songs per player | dated plays |
| Days on a pad per player | days with a dated play |
| Full Songs and Remixes | what Are We There Yet? measures |
| Hardmode | what Easy Mode Is Right There measures, whatever their Hardmode switch says |
| K-Pop | what Main Dancer measures |
| Co-op | what Who's Got Player 2? measures |
| Charts the rest of the world skips | what Before It Was Cool measures |
| Always a new chart | what No Second Dates measures |
| Went back for revenge | what This Isn't Over measures |
| Old scores beaten | the share of rematches won, a rematch being a chart passed on Phoenix and Phoenix 2 with different scores, for players with 20 or more |
| Title charts | what Will Dance for Titles measures |
| Weekly Charts | what Is It Monday Yet? measures by its weeks |
| Songs from before Fiesta | what BanYa Raised You Right measures |
| Played together | what Joined at the Bar measures |

#### Scenario: a score from a spreadsheet
- **GIVEN** the best score on Slam S18 was uploaded by PlayerTen, whose flag is Peru, and has no date
- **WHEN** the flags are ranked
- **THEN** Slam S18 counts for Peru on "Best scores on the site"
- **AND** for nobody on "First to pass a chart"

### Requirement: Y26FLAG-012 A board needs five people it can measure
On the boards that take a middle player or an average, only the players with enough plays for the measure (see
Y26BADGE-001) MUST count, and a group with fewer than five of them MUST NOT be on that board.

#### Scenario: too few to say
- **GIVEN** a flag has nine players, and only four of them have the 50 plays and 30 charts Before It Was Cool takes
- **WHEN** the flags are ranked
- **THEN** it isn't on "Charts the rest of the world skips", and is on the boards it can be measured for

### Requirement: Y26FLAG-013 Which boards a slide names
Where a slide names what a group is first at, or in the top three at, it MUST take the better places first, and among
equal places the order of Y26FLAG-011. A board where the group's figure is 0 MUST NOT be named, whatever place that
is, and neither MUST "Co-ops passed together"; both stand in the list of every board. A slide's words and the boards
behind it MUST come from one count.

#### Scenario: first at five
- **GIVEN** a flag is first at Played together, K-Pop, Songs per player, First to pass a chart and Co-ops passed together
- **WHEN** the slide names three
- **THEN** they are First to pass a chart, Songs per player and K-Pop

### Requirement: Y26FLAG-014 "Every flag ... is top three at something" is said only while it's true
"Every flag with five players or more is top three at something." MUST be shown, where a recap asks for a flag and
over the boards of the flags, only while every ranked flag is in the top three of one board or more with a figure
above 0.

#### Scenario: a flag that slips
- **GIVEN** since this morning one flag with six players is fourth at best
- **WHEN** a player without a flag opens their recap
- **THEN** the slide asks for a flag without that sentence

### Requirement: Y26FLAG-015 Which community a recap shows
Of the player's communities that Y26FLAG-004 allows and the viewer may read (see Y26FLAG-005), the recap MUST show the
one with whose members they have finished the most songs together (see Y26BADGE-022), and among equals the biggest.

#### Scenario: a small one they dance with
- **GIVEN** PlayerEleven is in a community of 90 and one of six, and has finished 31 songs together with members of the second and none with the first's
- **WHEN** their recap is worked out
- **THEN** it shows the community of six

### Requirement: Y26FLAG-016 "Nobody mashes harder than you."
The community's slide MUST have the title of the table in place of its name, and name the community under it, when the
community has five players or more, three or more of them have the player's type, the player included, and nobody
there is ahead of the player on the badge behind that type (see Y26TYPE-007), a tie counting for the player. A Pass
Pusher, a Specialist and a Wild Card have no such title.

| Type | Title |
|---|---|
| Pump Mashter | "Nobody mashes harder than you." |
| Regular | "Nobody shows up more than you." |
| Trendsetter | "Nobody is quicker to a new song than you." |
| Party Player | "Nobody dances with more people than you." |
| Collector | "Nobody collects harder than you." |
| Grinder | "Nobody tries again more than you." |
| Perfectionist | "Nobody is pickier than you." |
| Hipster | "Nobody skips the hits more than you." |
| Explorer | "Nobody wanders further than you." |
| Cool Head | "Nobody keeps a cooler head than you." |
| Quick Stop | "Nobody is out the door faster than you." |
| Marathoner | "Nobody stays later than you." |
| Loyalist | "Nobody is more loyal than you." |

#### Scenario: two of a kind aren't enough
- **GIVEN** PlayerTwelve and one other member of Example Crew are its only Grinders
- **WHEN** PlayerTwelve opens their recap
- **THEN** the slide is titled Example Crew
