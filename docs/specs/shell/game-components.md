---
prefix: GAMELIB
---
# Game components - what holds for a score, a chart or a board wherever it stands

## Purpose

The components that show the game: scores, charts, players, boards, graphs of them, the cards of a draw, and the form a
score is typed in.
This spec says what a reader can count on from them on every page that is drawn with them. What each looks like and what
can be set on it is on its page in the storybook (see STORY-002), and which scores, charts or players a page shows is in
that page's spec. What a score is worth, and the grades and plates a mix has, come from the mix (see THEME-011 for their
colors). A page that isn't drawn with them is not described here.

## Requirements

### Requirement: GAMELIB-001 A broken score has no plate
A score MUST show its number, its grade and its plate, with the pictures of the mix it was played in, and MUST leave out
what isn't known. A broken one MUST say Broken, MUST NOT show a plate, and MUST be muted, not red.

#### Scenario: a broken run
- **GIVEN** a score of 897,482 on Phoenix 2 that broke
- **WHEN** it is shown
- **THEN** it says A, 897,482 and Broken
- **AND** there is no plate

### Requirement: GAMELIB-013 A typed score has one result
The form for a score MUST have one box for its result, which holds Broken or a plate of the mix and never both. Left
alone, the score is a pass without a plate. A score that can't be MUST be said at the box, and Save MUST say what is
missing.

#### Scenario: broken, after a plate
- **GIVEN** the form holds 945,672 and Marvelous Game
- **WHEN** the reader picks Broken
- **THEN** the plate is gone
- **AND** what is saved is 945,672, broken, with no plate

#### Scenario: more than there is
- **GIVEN** a form for Phoenix 2
- **WHEN** someone types 1,000,001 and presses Save
- **THEN** nothing is saved, and the box says that 1,000,000 is the most

### Requirement: GAMELIB-002 A picture that doesn't load is said in words
Where a grade, a plate, a difficulty bubble, a jacket or a player's picture doesn't load, or the mix has none, its words
MUST stand in the same room.

#### Scenario: a bubble that doesn't load
- **GIVEN** the picture of the S21 bubble can't be loaded
- **WHEN** a chart card shows it
- **THEN** "S21" stands where the bubble would be, and nothing around it moved

### Requirement: GAMELIB-003 A player's mark says who they are to you
A player's name MUST lead to their page, unless they are private, when it is only a name and nothing says why. The
reader MUST be marked with the word "You", which MUST NOT stand for anyone else, and a rival and someone from the
reader's communities each with a sign of their own. On a page that marks countries, somebody who is neither MUST have
the reader's flag after the name when their country is the same, unless they are private.

#### Scenario: a private player on a board
- **GIVEN** PlayerEight is private
- **WHEN** someone else sees their name on a board
- **THEN** the name is there, and it isn't a link
- **AND** nothing says that they are private

#### Scenario: somebody from your country
- **GIVEN** PlayerFifteen and PlayerSixteen both have Peru as their country and share nothing else
- **WHEN** PlayerFifteen sees PlayerSixteen's name on a page that marks countries
- **THEN** the flag of Peru stands after it

### Requirement: GAMELIB-004 A chart's border is about you
The border around a chart MUST say what the chart is to the reader, as the table says, with the upper line winning where
two are true. Each MUST differ from the others in shape as well as in color. A border that every chart in a list would
have MUST NOT be drawn, nor any border around someone else's scores, and the key under a list MUST name only what is in
it.

| What is true | The border |
|---|---|
| on your To Do list | thick dashes, blue |
| in your top 50 | two lines, gold |
| passed | one line, green |
| passed on another mix | thin dashes, green |
| played and not passed | dots, muted |

#### Scenario: a To Do in your top 50
- **GIVEN** Odin D23 is on PlayerOne's To Do list and in their top 50
- **WHEN** a list with other charts shows it
- **THEN** its border is the To Do one

#### Scenario: your whole top 50
- **GIVEN** a list with nothing in it but PlayerOne's top 50
- **WHEN** it is drawn
- **THEN** no chart has a border
- **AND** the key says once that all of them are in the top 50

### Requirement: GAMELIB-005 A chart card shows every badge it is given
A chart card MUST show every badge its page gives it, at any width, and MUST NOT say in a number that there are more.
Which of a chart's badges those are is in the page's spec. A page with little room shows the first two rows of them on
a phone, and one on a phone held sideways (see CHLIST-005).

#### Scenario: six badges on a phone
- **GIVEN** a page gives a card six badges
- **WHEN** the card is shown on a phone
- **THEN** all six are on the card

### Requirement: GAMELIB-006 A list of charts has three looks and keeps your place
A list of charts MUST offer Comfortable, Compact and Table and no other look. Changing the look MUST keep the chart at the
top of the screen where it was, and the number the list is sorted by MUST show in all three.

#### Scenario: from cards to tiles
- **GIVEN** a list of 40 charts as cards, scrolled so that the twentieth is at the top
- **WHEN** the reader picks Compact
- **THEN** the twentieth is still at the top of the screen

### Requirement: GAMELIB-007 Your own row is always in sight
A board MUST hold the reader's own row at the edge of the screen until their real row is on it, and a press on the held
one MUST go to their place. Equal scores MUST share a place, and the next one MUST skip as many. When the reader isn't
on the board, their row MUST say what it takes. An open board that shows only its first rows MUST have the reader's own
under them when it's further down, after how many are between, and all of them one press away.

#### Scenario: place 754
- **GIVEN** PlayerOne is #754 on a board that shows the first fifty
- **WHEN** they open it
- **THEN** their row is held at the foot
- **AND** a press on it goes to the page with place 754

#### Scenario: a tie
- **GIVEN** two players have the same score, the best but one
- **WHEN** the board shows them
- **THEN** both are #2 and the next one is #4

### Requirement: GAMELIB-008 A board turns fifty at a time, in the address
A board with pages MUST show fifty to a page and MUST keep the page in the address, so Back and a shared link work. An
address with a page past the end MUST show the last one. With one page there MUST be nothing to turn.

#### Scenario: an old link
- **GIVEN** a board of 754 players, which is sixteen pages
- **WHEN** someone opens a link to page 40
- **THEN** page 16 shows

### Requirement: GAMELIB-009 Your score's color says how it stands
The reader's own score MUST have the color of its standing among their peers (see PEERS-014), and a press on it MUST
say the place in words. On the chart list, on a song's page and in a line through the mixes, which show scores of
several mixes, it MUST have the color of its grade. Anyone else's score MUST be plain.

#### Scenario: a press on the color
- **GIVEN** PlayerTwo is #9 of 94 peers on Odin D23
- **WHEN** they press their score
- **THEN** a box says that they are #9 of 94

### Requirement: GAMELIB-017 A set of pictures says which one is picked
A set of pictures to pick from MUST write the name of the picked one beside its label, or, in a set of the page's own,
every name under its picture, MUST move with the arrow keys past the ones that can't be the answer, and MUST let go of
the picked one when it is pressed again. One that can no longer be the answer MUST be let go. A mix without plates MUST
show no set of plates.

#### Scenario: a plate that can't be
- **GIVEN** Perfect Game is picked for a score of 1,000,000
- **WHEN** the score becomes 990,000, and Perfect Game can't be the answer any more
- **THEN** no plate is picked, and Perfect Game is grey

### Requirement: GAMELIB-018 A board can hold a line of words
A line of words handed to a board MUST stand at its place among the rows. It MUST NOT carry a place, MUST NOT be
counted as a player, and MUST be read aloud in its turn.

#### Scenario: a player who isn't there
- **GIVEN** a board of four rows, and the words "You aren't here for them" between the second and the third
- **WHEN** the board is shown
- **THEN** the words stand between them, and the four rows keep their places

### Requirement: GAMELIB-027 What opens a chart in a deck
A deck holds a group of charts, one of them open, with their boards side by side. It MUST open a chart as the table
says, and MUST show its board while the hand is still on it. A finger that dragged, swiped or ran along the bars or
the ladder MUST NOT press what it lies on when it lifts, and MUST leave no frame on a chart that isn't open.

| What somebody does | What opens |
|---|---|
| drags the reel, or lets it roll | each chart as it comes to the middle, and it comes to rest on one |
| presses a chart | that chart |
| draws a thumb along the bars or the ladder | each chart it passes, and the last one stays open |
| swipes the open board | the next chart on that side, once the board is more than a quarter of the way or is flicked, and otherwise it goes back |
| presses Left or Right | the next chart on that side |
| presses Up or Down in the ladder | the chart of the next level on the same side of it |

#### Scenario: a swipe that was too short
- **GIVEN** a deck open on Mental Rider S21, whose board is 390 pixels wide
- **WHEN** somebody pulls the board 60 pixels to the left, slowly, and lets go
- **THEN** Mental Rider S21 is still open

#### Scenario: a thumb along the bars
- **GIVEN** a deck of 37 charts, open on its first
- **WHEN** somebody draws a thumb along the bars to the twentieth and lifts it
- **THEN** the twentieth chart is open
- **AND** the chart under the thumb was not pressed

#### Scenario: a finger down the ladder
- **GIVEN** a deck open on Digitalis S21, as a ladder
- **WHEN** somebody puts a finger on D20 and draws it down to D16
- **THEN** D16 is open, and it alone is framed

### Requirement: GAMELIB-028 A deck is a reel or a ladder by its width alone
A deck MUST be a reel, with bars over it, on a page under 600 pixels wide, and from 600 a ladder with a line for each
level that has a chart, and none for a level without one. Both MUST say the same about every chart, its difficulty
bubble and the bubble's glow included, and with a group of people picked the places and numbers in a deck, of
a week's charts or of a month's boards, MUST be the group's. A change of width MUST keep the open chart and MUST NOT
load anything.

#### Scenario: a phone is unfolded
- **GIVEN** Mental Rider S21 is open in the reel on a screen 390 pixels wide
- **WHEN** the phone is unfolded to 750 pixels
- **THEN** the ladder shows, with Mental Rider S21 marked and its board open
- **AND** nothing was loaded

#### Scenario: the week of a D29
- **GIVEN** a deck with a D29, no D28 or D27, and an S26
- **WHEN** it is shown as a ladder
- **THEN** the line under 29 is 26

### Requirement: GAMELIB-032 A busy chart glows
In a deck of a week's charts, a chart with at least half as many players as the one with the most, and with five or
more, MUST glow at the edge where its number stands, the more players the stronger, and its bar over the reel MUST have
the same color. With a group picked only the group's players MUST count.

#### Scenario: a week with one favorite
- **GIVEN** a deck whose busiest chart has 14 players, and others with 10, 7, 6 and 1
- **WHEN** it is shown
- **THEN** those with 14, 10 and 7 glow, the one with 14 the strongest

#### Scenario: early on Monday
- **GIVEN** a deck whose busiest chart has 4 players
- **WHEN** it is shown
- **THEN** nothing glows

### Requirement: GAMELIB-019 A chart that is switched off steps back and stays
A chart its page switches off MUST stay in the deck, as a narrow spine in the reel and dark in the ladder, its bubble
grey and with its glow (see HMLIST-010). The bars, a swipe and the arrow keys MUST pass it by, and a press MUST still
open it.

#### Scenario: swiping past it
- **GIVEN** Stardream D16 is switched off, between Tropicanic S16 and Ghost Bloody Train S15
- **WHEN** somebody swipes on from Tropicanic S16
- **THEN** Ghost Bloody Train S15 opens

### Requirement: GAMELIB-020 An older score is never taken for an entry
A score from before a board began MUST stand under the board and not in it, with the day it was set where a place
would be, and MUST NOT have a place. Of more than four, the first four MUST show, with a button that says how many
more there are.

#### Scenario: 33 older scores
- **GIVEN** a board with one entry, and 33 older scores to go with it
- **WHEN** it is shown
- **THEN** four of them stand under it, each with its day
- **AND** a button reads "29 more"

### Requirement: GAMELIB-021 A board with nobody on it is an open first place
A board nobody is on MUST say that first place is open, or which group has nobody on it, with the one thing to do
about it where there is one. It MUST NOT look like a list that couldn't be loaded (see LIB-010).

#### Scenario: a chart nobody has played
- **GIVEN** nobody has an entry on Catastrophe S18
- **WHEN** PlayerOne, who can record a score there, opens its board
- **THEN** it says "First place is open", with a button to record

### Requirement: GAMELIB-029 A field of faces puts the last to play in the middle
A field of faces MUST put the player who played last in the middle and the others further out the longer ago they
played, MUST draw a player without a recent day as a small light, and MUST be reachable face by face with the
keyboard. Among 20 players or fewer, and where nobody has a recent day, everybody MUST keep a face. A press beside a
face MUST pick the nearest one. Eight players or fewer MUST each get a line of 28 days with the days they played lit,
on which the note at its end wraps before the name breaks.

#### Scenario: four friends
- **GIVEN** a community of four
- **WHEN** its field is drawn
- **THEN** there are four lines of 28 days, the last to play first

### Requirement: GAMELIB-030 The map of lights names every place and can be used without a mouse
The map of lights MUST draw as many lights for a place as it is told, bright, lit or dim as it is told, and MUST NOT
say whose a light is. Each place MUST be a button named after the place, its members and its number, on at least 34 by
34 pixels, and the arrow keys MUST go from one to the next. No two names MUST overlap: one that has no room MUST be
shortened to letters. A press between two places MUST go to the nearer one.

#### Scenario: a name without room
- **GIVEN** two places whose names would touch on a phone
- **WHEN** the map is drawn
- **THEN** the smaller one shows its letters, and a screen reader still says its name

### Requirement: GAMELIB-031 Coming closer keeps the same lights
A press on a place that has an inside MUST come closer: its lights MUST move to the places inside it and the others
MUST leave. "← World" and Escape MUST go back. The stat, the day and a picked community MUST stay as they are. For a
reader who asked for less motion the other level MUST stand there at once.

#### Scenario: into Europe
- **GIVEN** the map shows the world with titles picked
- **WHEN** the reader presses Europe
- **THEN** the map shows Europe's countries, each with its number of titles

### Requirement: GAMELIB-022 The towers show what was there and what is new
Skyline MUST draw a tower for each folder it is given: a small light for each chart passed before the session looked
at, and over them a large one for each chart that session passed for the first time, with "+{n}" on top and the
folder's bubble under it. The small light of a chart that got a better score in that session MUST shine. The towers
MUST keep their height whatever they hold, more lights sharing a row where there are more. Each MUST say in words how
many charts it holds and how many are new.

#### Scenario: four new ones
- **GIVEN** a player had passed 25 Double 23s, and their session passed four more
- **WHEN** the skyline shows that session
- **THEN** the D23 tower has four large lights over its small ones and "+4" on top
- **AND** a screen reader hears "Double 23: 29 passed, 4 new"

#### Scenario: 768 at once
- **GIVEN** a player's only session passed 768 charts, 83 of them Single 17s
- **WHEN** the skyline shows it on a screen 390 pixels wide
- **THEN** its towers are no taller than those of a session with one new pass, and none reaches past the screen

### Requirement: GAMELIB-023 The row of bars goes back in time under a thumb
SessionStrip MUST show one bar for each session, as high as its new passes with its better scores on top, and MUST
mark the one looked at however low its bar is. While the bars are pulled the skyline MUST follow to each session they
pass, without asking the server, and only letting go MUST pick one. The arrow keys, Home and End MUST go from bar to
bar the same way, each press picking. A finger that moves up or down MUST scroll the page and pick nothing.

#### Scenario: pulling back
- **GIVEN** a skyline of 40 sessions, open on the last
- **WHEN** somebody pulls the bars back to the 21st and holds them there
- **THEN** the towers show what was passed by the 21st session
- **AND** the server was not asked

#### Scenario: only scrolling
- **GIVEN** a finger comes down on the bars
- **WHEN** it moves up by 200 pixels
- **THEN** the page scrolls, and the session looked at stays

### Requirement: GAMELIB-024 A session by itself keeps one scale
NightSky MUST show one session: a block over the line for each new pass and one under it for each better score, a
column for each folder. Up to eight new passes in a column every one MUST have the same height wherever it is shown,
so a larger night is a larger picture; a taller column MUST lower all of its session's blocks, so that no picture
leaves its card.

#### Scenario: a small night beside a large one
- **GIVEN** a session with at most 5 new passes in a folder, and one with 83
- **WHEN** their cards stand side by side
- **THEN** the first one's highest column is five blocks tall, and the second's fills its card and no more

### Requirement: GAMELIB-025 A way up has a step for every session
Climb MUST show how something grew: a column for each session since it began, what that session added on top, the last
one lit, and lines for the marks on the way that say what they are. With one session there is no way up yet, and it
MUST be a bar on its way to the next mark. In words it MUST say what grew and since when.

#### Scenario: 54 days to a title
- **GIVEN** 20 sessions added to a title since 2 October, and the last one completed it
- **WHEN** its way up is shown
- **THEN** there are 20 columns, and the last one is lit and passes the title's line

#### Scenario: the first session
- **GIVEN** one session began something and reached 57% of its first mark
- **WHEN** its way up is shown
- **THEN** it is one bar, 57% of the way to the mark

### Requirement: GAMELIB-026 Tries show how far each one got
Tries MUST show each play of a chart up to the pass as a column as high as it got into the song, in the order they
were played, the last one lit, with the day of the first and the last. While there is no pass yet, no column MUST
reach the top.

#### Scenario: passed on the 5th try
- **GIVEN** a player broke on a chart at 38%, 60%, 12% and 81%, and then passed it
- **WHEN** its tries are shown
- **THEN** there are five columns, and only the last one is full

### Requirement: GAMELIB-036 A drawn chart is all picture, and its name can be read on it
A chart that was drawn MUST be shown as its whole jacket, with its bubble on it and its name on a dark chip, so that
the name has a contrast of at least 4.5 to 1 on the lightest jacket there is. A name that is too long MUST end in "…"
and MUST be whole in its tip and for a screen reader. In a table it MUST be a row with its place in the order of play,
its bubble, a small jacket and its name; the picture MUST NOT say a place. A draw has nothing to say under a picture,
so it MUST have these two looks and no third, unlike a list of charts (see GAMELIB-006).

#### Scenario: a jacket that is nearly white
- **GIVEN** the jacket of MilK is nearly white
- **WHEN** a draw of twelve charts shows it on a phone
- **THEN** its name is light on a dark chip, and can be read

### Requirement: GAMELIB-033 A shield or a cross says what became of a drawn chart
A drawn chart that was protected MUST have a shield, and a line around it in the mix's own color, which is green on
Phoenix 2. One that was vetoed MUST be grey and have a cross. Both signs MUST stand in the same place, at the top
right of a picture and at the end of a row, with no word beside them, and a screen reader MUST hear "Protected" or
"Vetoed" after the chart's name. Where a press marks the charts, all of the picture or the row MUST take it.

#### Scenario: one of each
- **GIVEN** Good Night S20 was protected, and Paradoxx S21 was vetoed
- **WHEN** their draw is shown as pictures
- **THEN** Good Night has a shield and a line around it, and Paradoxx is grey with a cross
- **AND** a screen reader hears "Paradoxx, Single 21, Vetoed"

### Requirement: GAMELIB-034 A card of a draw says whether it may change
A place whose chart is still to be drawn MUST lie face down, as large as the others, and MUST say its number to a
screen reader. A chart that no longer fits what is asked for MUST step back, pale and a little smaller, in the place
where it lies. One that stays when the others are drawn again MUST have a pin, and the word for it in a row and for a
screen reader.

#### Scenario: other levels
- **GIVEN** a draw holds Iolite Sky D21, Chimera D22 and Good Night S20, and Good Night is kept
- **WHEN** its player asks for S21 to S23 instead
- **THEN** Iolite Sky and Chimera have stepped back where they lie
- **AND** Good Night has not, and has a pin

### Requirement: GAMELIB-035 New cards turn over one after another
Charts that have just been drawn MUST turn over one after another, a tenth of a second apart, each in the place it
will keep. In a table, and for a reader who asked for less motion, they MUST lie there at once.

#### Scenario: three new cards
- **GIVEN** a draw is shown as pictures
- **WHEN** three new charts are dealt
- **THEN** the first one turns over at once, the second a tenth of a second later, and the third after that
