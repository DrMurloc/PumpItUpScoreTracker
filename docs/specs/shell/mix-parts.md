---
prefix: MIXKIT
---
# Mix components - the parts that show charts and songs through all the mixes

## Purpose

The component library's parts for what has stood on more than one mix: the line of one chart's levels, the drawing of
a song with all its charts, the card of a song, how a set of charts spreads over the levels, the bar that says which
mixes are looked at, and the two parts a list of charts is searched with, its quick filters and its search line. Which
charts, songs and numbers a part shows is in the spec of the page it stands on, and what it looks like and what can be
set on it is on its page in the storybook (see STORY-002). What every component of the library does is stated in its
own spec (see LIB-001), as are the other parts for charts (see GAMELIB-001, CHARTKIT-001).

## Requirements

### Requirement: MIXKIT-001 A chart's levels through the mixes are one line
LevelTrail MUST draw a chart's levels on the main line (see MIXKIT-006) as one line, with the same place for each mix
on every chart, so that two can be compared: a step where the level changed, a gap where a mix didn't have the chart,
and nothing past the last mix that did. A mix the viewer passed it on MUST be lit in the color of their grade, and one
where their best is broken only shaded. A chart that one mix alone has had MUST have one short piece and beside it
"Only on {mix}", "New" where that's the newest mix, and on a mix from before Exceed its name and the level, "Prex 3,
Crazy 7". One that was never on the main line MUST have those words alone. For a screen reader and a search engine the
line MUST say in words where the chart came first, each level with the mix it had it from, which mixes in between were
without it, since Exceed, the last one where it's gone by now, and the viewer's bests.

#### Scenario: one step up
- **GIVEN** Bee S19 was an S18 on NX and NX2, and has been an S19 on every mix that had it since
- **WHEN** a card shows its line to a visitor
- **THEN** the line has one step, at NX Absolute
- **AND** a screen reader hears "First on NX. 18 on NX, 19 on NXA"

#### Scenario: a gap
- **GIVEN** Storm S2 was on every mix from Zero to Fiesta 2, an S3 from NX Absolute on, was on none from Prime to XX, and is an S2 on Phoenix and Phoenix 2
- **WHEN** a card shows its line to a visitor
- **THEN** the line stops after Fiesta 2 and goes on at Phoenix
- **AND** a screen reader hears "First on Zero. 2 on Zero, 3 on NXA, 2 on Phoenix. Missing on Prime, Prime 2 and XX"

#### Scenario: your own bests
- **GIVEN** PlayerOne has passed Bee S19 with an SS on XX, has a broken best on it on Phoenix, and played it nowhere else
- **WHEN** they see its line
- **THEN** XX is lit in the color of an SS, Phoenix is shaded, and no other mix is either

#### Scenario: one mix alone
- **GIVEN** 1950 had an S16 on Prime that no other mix has had
- **WHEN** a card shows its line
- **THEN** it is one short piece at Prime, with "Only on Prime" beside it

### Requirement: MIXKIT-002 All charts of a song stand on one scale of mixes
SongTrails MUST show every chart of a song, however many there are: a row for each, its levels drawn as MIXKIT-001
says over one scale of mixes that begins with the song's first, with the viewer's best on each mix they have one on.
The mix in view's charts MUST come first, singles before doubles and by level, and then, under "Not on {mix}", those
it hasn't got. A chart that isn't on the mix in view, and that one mix alone has had or only mixes beside the main
line, MUST have no row and stand below them as a bubble, under "Only on {mix}". The mixes beside the main line MUST
have their places behind it. The mixes' names MUST stand over the rows and stay in sight while the page scrolls, but
on a phone held sideways, where they scroll away. A row MUST be one press, wherever it's pressed, that hands the page
its chart.

#### Scenario: twenty-six charts
- **GIVEN** Passacaglia has had 26 charts, 10 of them are on Phoenix 2, the mix in view, and each of the others was on one mix alone
- **WHEN** a reader scrolls to the last of the rows on a phone
- **THEN** those 10 have a row each, with the mixes' names still in sight
- **AND** the other 16 stand under the rows as bubbles

#### Scenario: a press on an old level
- **GIVEN** Passacaglia D15 was a D12 on Prime
- **WHEN** the reader presses its row at Prime
- **THEN** the page is handed Passacaglia D15, as it is wherever else the row is pressed

### Requirement: MIXKIT-003 A song is one card, with its charts in it
SongCard MUST show a song as one result: its jacket, its name and its artist, a strip with a mark for every mix that
has songs, those the song was on filled and the mix in view the brightest, and under it the song's first mix with the
year and what became of it: "on" or "new on" the mix in view, "until" its last mix, or "only on" its one. The charts
that fit what was asked MUST be difficulty bubbles, 18 at most and then how many more there are, and the song's other
charts MUST stand in one quiet line under them. With nothing asked over several mixes, the bubbles are the charts of
the mix in view or, where that has none, all of them. What a border says of a chart (see GAMELIB-004) a line under its
bubble MUST say here, the same thing first and in the same look. A list of songs MUST have the three looks a list of
charts has (see GAMELIB-006), with length and BPM in the Table alone, and "–" there for what nobody knows.

#### Scenario: two of its charts fit
- **GIVEN** 1948 has S18, S21, S24, S26, D24, D27 and D29 on Phoenix 2, and PlayerTwo has passed S21 there
- **WHEN** they ask for singles from S20 to S24 on Phoenix 2
- **THEN** S21 and S24 are the bubbles on its card, with the line of a passed chart under S21
- **AND** the other five stand in the line under them

#### Scenario: a song that's gone
- **GIVEN** 45RPM & Eun Ji Won Mix came out on NX Absolute in 2008, and Fiesta 2 was the last mix that had it
- **WHEN** its card is shown with Phoenix 2 in view
- **THEN** four marks of the strip are filled, from NX Absolute to Fiesta 2
- **AND** under it stand "NXA, 2008" and "until Fiesta 2"

#### Scenario: a length nobody entered
- **GIVEN** Eun Ji Won's Adios runs at 123 BPM, and nobody has entered its length
- **WHEN** the Table lists it
- **THEN** its row says 123, and "–" for the length

### Requirement: MIXKIT-004 A spread shows how many charts each folder has
LevelSpread MUST show a set of charts as a bar for each folder (see CATALOG-008), as high as its charts are many,
Singles up from the level numbers and Doubles down. A press on a bar MUST hand the page its folder, and a screen
reader MUST hear the folder and its number. Co-ops and levels from before Exceed MUST have no bar.

#### Scenario: a step artist's charts
- **GIVEN** a step artist has made 12 S18s, 6 S20s and 3 D22s
- **WHEN** their spread is shown
- **THEN** the bar of S18 is twice as high as that of S20, and that of D22 hangs down

#### Scenario: one folder
- **GIVEN** the same spread
- **WHEN** the reader presses the bar of S18
- **THEN** the page is handed S18

### Requirement: MIXKIT-005 A level from before Exceed is never taken for one of today
Before Exceed a level was a name and a number, on a scale of its own (see CATALOG-006). Wherever one of these parts
shows such a level it MUST be that name and number in an outlined label, and where no name is on file the chart's type
and the number, as in "Double 6". It MUST NOT be a difficulty ball, and MUST NOT be written `S9` or `D6`. In a line or
a drawing these levels MUST stand in a part of their own, and MUST NOT lie at the height of a level of today: from The
Prex 3 to Exceed nothing goes up or down.

#### Scenario: a Crazy 9
- **GIVEN** Bee S17 was a Crazy 9 on The Premiere 3 and The Prex 3, and an S12 on Exceed
- **WHEN** its line is drawn
- **THEN** "Crazy 9" stands in a part of its own, before the line
- **AND** the line begins at Exceed, with no step up to it

#### Scenario: a number without a name
- **GIVEN** Slam S18 was a 9 on The Premiere, and no name is on file for it there
- **WHEN** the drawing of Slam shows it
- **THEN** its label reads "Single 9"

### Requirement: MIXKIT-006 Each mix has one short name, one shorter one, and its place
Each mix MUST have one short name and one shorter one, for where there's little room, and they MUST be the same
wherever the site shortens it. A mix the table doesn't name MUST have its display name for both (see CATALOG-001). The
main line is every mix but Rise, Rise Arcade, Infinity, Pro and Pro 2, which MUST stand beside it and never within it.

| Display name | Short | Shorter |
|---|---|---|
| The 1st Dance Floor | 1st | 1st |
| 2nd Ultimate Remix | 2nd | 2nd |
| 3rd O.B.G | 3rd | 3rd |
| The O.B.G / Season Evolution | O.B.G SE | S.E. |
| The Collection | Collection | Coll. |
| The Perfect Collection | Perfect | Perf. |
| The Premiere | Premiere | Prem. |
| The Prex | Prex | Prex |
| The Rebirth | Rebirth | Reb. |
| The Premiere 2 | Premiere 2 | Prem. 2 |
| The Prex 2 | Prex 2 | Prex 2 |
| The Premiere 3 | Premiere 3 | Prem. 3 |
| The Prex 3 | Prex 3 | Prex 3 |
| NX / New Xenesis | NX | NX |
| NX2 / Next Xenesis | NX2 | NX2 |
| NX Absolute | NXA | NXA |
| Fiesta EX | Fiesta EX | EX |
| Rise Arcade | Rise Arcade | Arcade |

#### Scenario: a sentence and a bar
- **GIVEN** a chart came out on The Premiere 2
- **WHEN** a card says where it's from, and a bar has its mix under it
- **THEN** the card reads "From Premiere 2", and the bar "Prem. 2"

### Requirement: MIXKIT-007 The bar has every mix there is, and says how far you got
MixBar MUST have a place for each of the thirty-three mixes (see CATALOG-001), the oldest first, and behind the newest
those beside the main line: Rise, Rise Arcade, Pro, Pro 2 and Infinity. Each MUST have a bar with the number the page
counts there, the higher the more it is, and high enough to be seen where 11 charts stand beside 4,940. A mix whose
songs nobody has on file MUST stand there without a bar and say "no data yet". Where the page hands it a second number
for each mix, how far the viewer got there, the bar MUST have a switch, "You", that colors every bar as far as that
goes and says that number in place of the other. Where it doesn't, there MUST be no switch.

#### Scenario: a mix without songs
- **GIVEN** nobody has the songs of Pro on file
- **WHEN** a reader points at its place on the bar
- **THEN** it says "Pro" and "no data yet"

#### Scenario: how far you got
- **GIVEN** PlayerThree has passed 1,274 of Phoenix's 4,571 charts, and nothing older than Exceed 2
- **WHEN** they press "You"
- **THEN** Phoenix's bar says 1,274 and is colored to that part of 4,571, and no bar before Exceed 2 has any color

#### Scenario: nobody signed in
- **GIVEN** a visitor who is not signed in, for whom the page has no second number
- **WHEN** the bar is shown
- **THEN** there is no "You" on it

### Requirement: MIXKIT-008 A press picks a mix, a slide moves along, a hold pulls a stretch
A press on the bar MUST pick that mix, one on the name of a family, such as Fiesta, all of its mixes, and a slide MUST
pick whichever mix is under the thumb. For a stretch a thumb MUST hold still for a moment before it slides, and a
mouse MUST pull an end of what's picked; both ends of a stretch can be pulled. A stretch MUST stay on the main line,
or on the mixes beside it. While the thumb is down the page MUST hear which mixes are picked wherever it rests, so
that a list can follow, and once more when it lifts, so that the browser's Back takes the whole slide back in one
step. A finger that scrolls the page MUST pick nothing. The bar MUST be one stop of the Tab key and answer the keys in
the table.

| Key | What it does |
|---|---|
| an arrow | the mix beside it, past Pro and Pro 2 |
| Shift with an arrow | one mix more or fewer at that end of the stretch |
| Home, End | the oldest mix, and the newest of the main line |
| Escape | the mix in view |

#### Scenario: from NX to Fiesta 2
- **GIVEN** a player holds their thumb on NX for a moment
- **WHEN** they slide to Fiesta 2 and lift it
- **THEN** the six mixes from NX to Fiesta 2 are picked
- **AND** one press on Back brings back what was picked before

#### Scenario: only scrolling
- **GIVEN** a finger comes down on the bar at the foot of a phone
- **WHEN** it moves up by 200 pixels
- **THEN** the page scrolls, and the mixes picked stay

### Requirement: MIXKIT-009 The bar takes the room there is
The bar MUST take the shape the table gives, with every mix in it at once in each.

| Screen | The bar |
|---|---|
| 960 pixels wide and up | across the page, each mix with its name under it |
| narrower | low, at the foot of the screen, with the name and the number of what's under the thumb above it |
| a phone held sideways | upright, at the right edge |

#### Scenario: a phone turned on its side
- **GIVEN** a player on a phone has picked Fiesta 2 on the bar at the foot of the screen
- **WHEN** they turn the phone on its side
- **THEN** the bar stands at the right edge, with Fiesta 2 still picked

### Requirement: MIXKIT-010 A quick filter is a number, a few words and what's behind them
QuickFilter MUST show how many charts a press would leave (see LIB-025), what it asks in a few words, and jackets of
such charts behind both, and MUST say whether it's on. A press MUST turn it on or off. One that would leave nothing
MUST stay in its place and answer no press unless it's on. Five of them MUST fit into one row on a screen 390 pixels
wide in each of the nine languages (see LANG-001), with every word in sight.

#### Scenario: five on a phone, in French
- **GIVEN** a page has five quick filters, and their words are longer in French than in English
- **WHEN** a player whose phone is 390 pixels wide opens it in French
- **THEN** all five stand in one row, each with its number and all its words

#### Scenario: nothing to leave
- **GIVEN** no chart was downrated on the mixes a page looks at
- **WHEN** its quick filters are shown
- **THEN** the one for it says 0, and a press on it does nothing

### Requirement: MIXKIT-011 The search line is a sentence with a field in it
SearchLine MUST read as one sentence: how many there are of what, on which mix when it isn't the one in view, "with",
or "called" where only names are searched, and a field that says inside it what can be typed. On a phone a mix's name
of more than eight letters MUST be left out, and on a list of people any, so that the field has room. The field MUST
look like one, with a search icon at its right that turns into ✕ once something is typed, and a press on ✕, or Escape,
MUST empty it and leave the caret in it. The number MUST follow what's typed, and a screen reader MUST hear it. What
is typed MUST NOT be overwritten (see LIB-018).

#### Scenario: a name
- **GIVEN** the line on a list of Phoenix 2's charts reads "4,940 charts with", and the field is empty
- **WHEN** a player types "banya", which 753 of them fit
- **THEN** it reads "753 charts with", and ✕ stands where the search icon was
