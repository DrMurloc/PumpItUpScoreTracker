---
prefix: RAND
claims:
  routes: [/ChartRandomizer]
---
# Chart Randomizer - say which charts, draw them, then protect and veto

## Purpose

`/ChartRandomizer` draws random charts for a set, a draft or a practice session. A player says which charts they want,
with a stroke over a map of levels or with a filter, and how many, and gets them as cards in the order they're played.
A draw can have several buckets, each with a number and charts of its own, and any single card can be swapped, kept,
taken out or added by hand. In match mode two players protect and veto what was drawn, and nothing else is on the
page. Anyone can draw without signing in; a signed-in player keeps one draw on their account, with the plan it was
dealt from and a spectate link. How a plan's cards are dealt (see DRAWPLAN-001), what a filter can ask (see PQL-001),
presets (see PRESET-001), the live page a spectate link opens (see SPECTATE-001) and a tournament's matches (see
TDRAW-002) each have their own spec; this one covers the page, its draw and what a player keeps.

## Requirements

### Requirement: RAND-001 Anyone may draw, and a visitor's draw lives on the page
`/ChartRandomizer` MUST open for anyone, signed in or not. A visitor who is not signed in MUST be able to do
everything this spec describes, but their draw MUST be kept on the open page alone: it MUST be gone when the page is
loaded again, unless its address holds it (see RAND-028), and it MUST NOT have a spectate link. A filter that asks
about the player (see PQL-009) MUST be refused for them, as one that can't be read is (see RAND-022), and the field
MUST say that it needs a sign-in.

#### Scenario: a visitor reloads
- **GIVEN** a visitor who is not signed in has drawn five Doubles and kept one
- **WHEN** they load `/ChartRandomizer` again
- **THEN** none of the five is there, and the page has dealt three cards from S15 to S18 (see RAND-019)

### Requirement: RAND-018 The page is always on the mix in view
`/ChartRandomizer` MUST draw on the mix in view (see CURMIX-005), and the levels, the numbers and the cards on it MUST
all be that mix's. What a player has kept on another mix MUST NOT show before that mix is in view, and opening the
page MUST leave it as it is: their draw, settings remembered from before, and their presets (see RAND-004, RAND-019,
PRESET-003).

#### Scenario: a draw from another mix
- **GIVEN** PlayerOne's draw holds three Rise cards from S20 to S22, and their mix in view is Phoenix 2 now
- **WHEN** they open `/ChartRandomizer`
- **THEN** three Phoenix 2 cards from S15 to S18 lie there, and none from Rise

#### Scenario: its mix comes back
- **GIVEN** PlayerOne's draw holds three Rise cards, and they opened the page with Phoenix 2 in view and changed nothing on it
- **WHEN** they pick Rise from the mix pill
- **THEN** their three Rise cards lie there as they left them

### Requirement: RAND-019 The page opens with a draw on it
`/ChartRandomizer` MUST open with cards already dealt, as the first row of the table says that applies, and opening it
MUST NOT change what a player has kept.

| Who opens it | What lies there |
|---|---|
| somebody whose address holds a draw (see RAND-028) | that draw |
| a signed-in player who has kept a draw on the mix in view (see RAND-004) | their draw, with its plan |
| a signed-in player with settings remembered on that mix from before draws had plans | cards dealt from these settings (see DRAWPLAN-012) |
| anybody else | 3 cards from S15 to S18, or from the four highest Singles levels of a mix that has none of these; on a mix that holds no chart at all no card, and "No chart has this level." |

#### Scenario: a first visit
- **GIVEN** a visitor has never opened the Chart Randomizer, and their mix in view is Phoenix 2
- **WHEN** they open it
- **THEN** three Phoenix 2 cards from S15 to S18 lie on the page

#### Scenario: a mix without an S15
- **GIVEN** a visitor's mix in view is Extra, whose Singles go up to S10
- **WHEN** they open the Chart Randomizer
- **THEN** three cards from S7 to S10 lie on the page

### Requirement: RAND-004 A signed-in player keeps one draw
A signed-in player MUST hold at most one draw of their own, whichever mix it's on, and it MUST be kept as the table
says.

| What happens | The player's draw |
|---|---|
| they press Draw | the cards that were dealt take the place of the old ones in the same draw, on the mix in view, and its spectate link stays the same (see SPECTATE-001) |
| they add, swap, keep, take out or move a card, change one of the plan's rules or take a step back | the change is kept at once |
| they start a match, mark a card, clear vetoes or restore a chart | the change is kept at once, the match's name and who is playing with it |
| they mark a card on one device, and another device has dealt the draw anew since | the mark is not kept, and the page says "That didn’t save."; trying again keeps the draw as it lies on the first device, with its marks |
| they open `/ChartRandomizer` again with the draw's mix in view, on any device signed in to the account | the draw comes back with its cards, their order and their marks |
| they open it with another mix in view, or at an address that holds somebody else's draw | their own stays as it is until they change what lies there, which is their draw from then on |
| they copy the link to what lies there, and it isn't kept yet (see RAND-019) | it's their draw now, so that the link shows it |
| a card's chart is no longer in the draw's mix | that card is not shown |

#### Scenario: the draw follows the player to another device
- **GIVEN** PlayerFour drew five cards on their phone and kept the second
- **WHEN** they open `/ChartRandomizer` on their laptop, signed in to the same account
- **THEN** the same five cards show, in the same order
- **AND** the second is marked "Kept"

#### Scenario: a new draw keeps the spectate link
- **GIVEN** PlayerFour has copied the link to their draw
- **WHEN** they press Draw again
- **THEN** the draw holds new cards
- **AND** "Copy a link to this draw" copies the same link as before

### Requirement: RAND-005 A signed-in player's settings are remembered when they draw
A signed-in player's draw MUST be kept with the plan its cards were dealt from, and `/ChartRandomizer` MUST open with
that plan on the next page load with its mix in view. A bucket's number, filter, 1 each or Odds that were changed and
not drawn yet MUST NOT be kept: a page that is loaded again MUST show what the cards were dealt from.

#### Scenario: an edit that was never drawn
- **GIVEN** PlayerFive last drew from S18 to S20, then changed the levels to S21 to S23 without drawing
- **WHEN** they load `/ChartRandomizer` again
- **THEN** the filter reads `level between S18-S20`
- **AND** the cards lie there as they were drawn

### Requirement: RAND-020 A filter, a map of levels and a number say what a bucket deals
One bucket at a time MUST be on the board, and three controls MUST always say the same about it: its filter in the
filter field (see CHOOSE-012), its levels on the level map (see CHOOSE-001), and its number beside Draw. A stroke or a
press on the map MUST write the levels into the filter and leave its other conditions as they are, and what somebody
writes MUST light the map as soon as it can be read. The number of charts the filter finds MUST stand beside it, and a
press on it MUST list them: how many there are at each level, and every one by its level and its song. Where at least
two levels are lit, 1 each and Odds MUST stand beside the map (see DRAWPLAN-001). Levels nobody has chosen, those of a
first visit (see RAND-019) and of a new bucket (see RAND-021), MUST be a mere suggestion, which the first stroke or
press on the map replaces (see CHOOSE-004). The map MUST fold away with every Draw and come back for whoever goes into
the field, presses a bucket's row or asks for it.

#### Scenario: a stroke leaves the rest of the filter alone
- **GIVEN** the filter reads `level between S20-S22 and passed = false`
- **WHEN** PlayerSix slides over the Singles bars from 21 to 23
- **THEN** the filter reads `level between S21-S23 and passed = false`

#### Scenario: the first stroke of a visit
- **GIVEN** a visitor's page has just opened, with S15 to S18 lit
- **WHEN** they slide over the Doubles bars from 20 to 22
- **THEN** the filter reads `level between D20-D22`, with no Single in it

### Requirement: RAND-021 Each bucket of a draw has a row
While a draw has two buckets or more, each MUST have a row over the cards that says its number, its levels, in short
words what else it asks for, and how many charts its filter finds; a draw with one bucket MUST have no row. A press on
a row MUST bring its bucket on the board (see RAND-020) and light up its cards. New bucket MUST add a bucket behind
the one on the board and deal its first card at once, from the levels the table gives and with the same other
conditions, or without them when no chart fits them there. Any bucket but the last one left MUST be able to go. A
condition that's new in one bucket, or gone from it, MUST be offered to all the others at one press.

| The bucket on the board asks for | The new one deals from |
|---|---|
| levels that have others above them | as many levels, right above: S23 to S25 after S20 to S22 |
| levels with none above them | as many levels, right below |
| no level | S20 to S22, or the three highest Singles levels of a mix that has none of these |

#### Scenario: a second bucket
- **GIVEN** PlayerSix's draw has one bucket, 3 cards from `level between S20-S22 and songType = 'Arcade'`
- **WHEN** they press New bucket
- **THEN** a fourth card is dealt from `level between S23-S25 and songType = 'Arcade'`
- **AND** two rows stand over the cards, "3" from S20 to S22 and "1" from S23 to S25, each with "Arcade only"

#### Scenario: the same condition everywhere
- **GIVEN** a draw has three buckets, none of which asks about passes
- **WHEN** PlayerSix adds `passed = false` to the first and presses "Add to all 3"
- **THEN** all three buckets deal only charts PlayerSix hasn't passed

### Requirement: RAND-022 Draw says what it will do, and does just that
Draw MUST deal as DRAWPLAN-010 says, and its button MUST say so before, as the table does. A card whose bucket asks
for something else by now MUST step back: it stays in sight, dimmed, until the next Draw (see GAMELIB-034), and goes
out of sight while no chart fits its bucket. Cards that are still to come, because a number was raised, MUST lie face
down in the line, and a press on one MUST deal it there. While a filter can't be read (see PQL-011), Draw MUST deal
nothing and MUST bring that filter up with what's wrong in it.

| What Draw would deal | Its button |
|---|---|
| cards of one bucket that was changed | "Draw 3 from S20–S22", or "Draw 3" where there's no room for the levels |
| cards of several, or, when none was changed or none that was has a chart left, the whole draw anew | "Draw 7" |
| nothing, because no chart fits or every card stays (see DRAWPLAN-009) | "Nothing to draw", and it can't be pressed |

#### Scenario: one bucket of two was changed
- **GIVEN** PlayerSeven's draw holds 2 cards from D20 to D22 and 4 from S18 to S22
- **WHEN** they change the first bucket to D21 to D23
- **THEN** its two cards step back, and the other four don't
- **AND** the button reads "Draw 2 from D21–D23"

#### Scenario: a card at a time
- **GIVEN** PlayerSeven raised a bucket's number from 3 to 5, and two cards lie face down
- **WHEN** they press one of the two
- **THEN** it's dealt where it lies, and the other stays face down

#### Scenario: a word nobody can read
- **GIVEN** the second of two buckets has the filter `level = S20 and songType = 'Remixx'`
- **WHEN** PlayerSeven presses Draw
- **THEN** no card changes
- **AND** the second bucket's filter comes up, and says that `songType` has no `'Remixx'`

### Requirement: RAND-023 Too few charts, and what would help
When a bucket has fewer charts to deal than cards, the page MUST say so beside it, with the first line of the first
table that applies, and MUST offer what the second table says would help, each change with the number of charts it
would leave: the changes that would be enough, or, where none would, those that get closer. Where several buckets have
too few, the page MUST offer that for the first three of them, and in a long filter it MUST try the first eight
conditions beside the levels.

| What's missing | The page says |
|---|---|
| any chart at all | "No chart fits all of this."; "No chart has this level." for a filter that asks for levels alone |
| with 1 each, a chart at a level | "No chart fits at S26." |
| with 1 each, a chart at a level that isn't in the draw yet | "Every chart at S26 is in this draw already." |
| charts for all the cards | "Only 2 charts fit." |
| charts that aren't in the draw yet | "The other charts that fit are in this draw already." |

| Offered | When |
|---|---|
| the filter without one of its conditions: "Drop “Not passed”" | it has conditions beside its levels |
| one more level at each end | it names levels, without 1 each |
| the filter without the levels that have no chart left: "Without S26" | with 1 each |
| fewer cards: "Make it 2" | some of its charts can be dealt, without 1 each |

#### Scenario: two conditions that shut each other out
- **GIVEN** a bucket asks for 2 cards from D20 to D22 that have Twists and were added in 1.03.0, there's no such chart, 121 have Twists and 9 were added in 1.03.0
- **WHEN** PlayerEight looks at the page
- **THEN** it says "No chart fits all of this."
- **AND** it offers to drop "With Twists", which leaves 9 charts, and to drop "Added in 1.03.0", which leaves 121

### Requirement: RAND-024 What can be done with a card
The dots on a card MUST open what the table offers for it, beside the chart's facts and the reader's own best on it.
Every card MUST also move by being dragged, with a mouse right away and with a finger that has held it for a moment,
while the others make room. What was done MUST be said for some seconds, with an Undo. A press on the card itself MUST
open the chart's details (see DETAILS-001).

| Offered | For | What it does |
|---|---|---|
| Swap | a dealt card | another chart comes in its place (see DRAWPLAN-011) |
| Keep, "Kept" while it's on | a dealt card | the card stays when it's drawn again (see DRAWPLAN-009) |
| Take out | every card but the last one a draw's only bucket has | the card goes |
| Earlier, Later | every card of two or more | it moves one place toward the start or the end |

#### Scenario: a chart nobody wants to play
- **GIVEN** PlayerNine's draw is Good Night S20, Paradoxx S21 and Murdoch vs Otada S22, from S20 to S22
- **WHEN** they open the dots on Paradoxx and press Swap
- **THEN** another chart from S20 to S22 is the second card
- **AND** the page says which chart came for Paradoxx, with an Undo

#### Scenario: another order
- **GIVEN** the same three cards
- **WHEN** PlayerNine drags Murdoch vs Otada before Good Night
- **THEN** Murdoch vs Otada is the first card, and the other two follow in their order

### Requirement: RAND-025 The last place has One more and Add a chart
Behind the last card the page MUST offer One more, while some bucket has as many charts to deal as cards, and Add a
chart. One more MUST deal one card more (see DRAWPLAN-011), and with several buckets MUST first ask from which; where
that one has no other chart it MUST say "No other chart fits here.", and where it deals 30 cards already "30 cards are
the most a bucket holds.". Add a chart MUST open a search for a song by its name, which lists the mix's newest songs
before anything is typed, and MUST offer every level the song has: a press on one adds that chart to the draw, marked
"Picked", and a chart that's in the draw already can't be pressed.

#### Scenario: a chart by hand
- **GIVEN** PlayerNine's draw holds three cards, none of them Gargoyle's
- **WHEN** they press Add a chart, type "garg" and press S22 beside Gargoyle
- **THEN** Gargoyle S22 is the fourth card, marked "Picked"
- **AND** it's still there after the next Draw

### Requirement: RAND-026 How cards are dealt
"How cards are dealt" in the page's menu MUST hold the three rules of the plan (see DRAWPLAN-001). Another Order MUST
lay the cards that are there in that order at once, and Shuffled MUST shuffle them; the other two MUST count from the
next card that's dealt. Under the page's title every rule that isn't as usual MUST be named.

| The rules | Under the title |
|---|---|
| Easiest first, Hardest first | "Easiest first", "Hardest first" |
| The same chart can come twice is on | "Charts can come twice" |
| that and One chart per song are both off | "Songs can come twice" |

#### Scenario: a warm-up that climbs
- **GIVEN** PlayerTen's draw is S18, S16, S17
- **WHEN** they choose Easiest first
- **THEN** the cards lie S16, S17, S18
- **AND** "Easiest first" stands under the title

### Requirement: RAND-027 The arrow takes back one step, and the last draws are a press away
Every change to the draw or its buckets MUST be a step, and the arrow beside Draw MUST take back the last one, then
the one before it, up to sixty; each time the page MUST say what is back, with a Redo. A stroke, a press or the
writing of one condition is one step. The step before a Draw MUST be the draw as it lay there, without what had been
changed and never drawn. "Last draws" in the menu MUST offer up to four draws that lay there earlier in this visit,
each as it lay last, and a press MUST bring one back. A page that's loaded again MUST have neither steps nor last
draws.

#### Scenario: a draw too many
- **GIVEN** PlayerTen drew three cards, changed the levels, drew three others, and wants the first ones back
- **WHEN** they press the arrow
- **THEN** the first three cards lie there again, in their places, with the levels they were drawn from

### Requirement: RAND-028 A link to the draw, and its cards as text
The page's menu MUST offer the two copies in the table. A visitor's link MUST bring its draw's mix into view, as a
pick from the mix pill does (see CURMIX-003), and MUST open that draw for whoever follows it. A chart in it that the
mix doesn't have MUST be left out, and an address with a plan that can't be read MUST open the page as if it held
none. Once a signed-in player has changed a draw they came to by a link, the address MUST be the page's own again, and
one Back in the browser MUST lead off the page.

| Item | What it copies | Then it says |
|---|---|---|
| "Copy a link to this draw", signed in | the spectate link of the player's draw (see SPECTATE-001); one that isn't kept yet is kept first (see RAND-004) | "Link copied" |
| "Copy a link to this draw", not signed in | a link that holds the draw itself: its mix, its plan, and its cards in their order, with the ones that are kept or picked | "Link copied" |
| "Copy the cards" | a line for each card, in the order of play: its number, its song and its level; a vetoed one between `~~` | "Cards copied" |

#### Scenario: the cards for a chat
- **GIVEN** PlayerTen's draw is Good Night S20 and Paradoxx S21
- **WHEN** they press "Copy the cards"
- **THEN** the clipboard holds "1. Good Night S20" and "2. Paradoxx S21", each on a line of its own

#### Scenario: a visitor's draw reaches a friend
- **GIVEN** a visitor who is not signed in drew four Rise cards, and copied the link to them
- **WHEN** a friend with Phoenix 2 in view opens that link
- **THEN** the same four cards lie on their page, in the same order
- **AND** Rise is their mix in view now

#### Scenario: one page beside another
- **GIVEN** PlayerTen has no draw yet and has `/ChartRandomizer` open twice, and has drawn on the first page
- **WHEN** they press "Copy a link to this draw" on the second
- **THEN** the link opens their draw, with the cards of the second page

#### Scenario: Back after a friend's draw
- **GIVEN** PlayerTen followed a friend's link from another page and added a chart to the draw
- **WHEN** they close Add a chart and press Back in their browser once
- **THEN** they are on the page they came from

### Requirement: RAND-029 A second press does nothing to what has just appeared
For half a second after something new has come under a finger - a window, a question, another bar, other cards - a
press on it MUST do nothing. Draw pressed twice within that time MUST deal once.

#### Scenario: a nervous thumb
- **GIVEN** PlayerEleven's draw holds three cards, and nothing was changed
- **WHEN** they press Draw twice within a third of a second
- **THEN** three new cards are dealt, once

### Requirement: RAND-006 Cards keep their number and place when marked
In match mode one of two choices MUST be on, Protect when a match starts, or Veto, and a press on a card MUST give it
that mark, whatever mark it had. A press on a card that has the mark already MUST take it back, and a card that was
protected before it was vetoed MUST be protected again. The arrow MUST take back the last of these presses, then the
one before it, a clearing and a restoring (see RAND-031) among them. No mark MUST move a card or change a number. The
signs are those of every drawn chart (see GAMELIB-033).

| Mark | The card | Read aloud |
|---|---|---|
| none | as it is | its song and its level |
| protected | a green line around it, and a shield at its top right | "Protected" as well |
| vetoed | grey, and a cross at its top right | "Vetoed" as well |

#### Scenario: vetoing the third card
- **GIVEN** a match over five cards, none marked, with Veto on
- **WHEN** PlayerSix presses the third card
- **THEN** it turns grey with a cross, and is still the third card
- **AND** the other four lie as they did

#### Scenario: a veto that's taken back
- **GIVEN** Chimera D22 was protected and then vetoed, and Veto is on
- **WHEN** PlayerSix presses Chimera
- **THEN** it is protected again

### Requirement: RAND-007 Compact and Table
The page MUST show the cards in one of two sizes, Compact unless the player has chosen Table. A signed-in player's
choice MUST be remembered for the page (`Density__ChartRandomizer`), and a Comfortable one from before MUST count as
Compact; a visitor's MUST NOT be remembered. The draw and its match MUST be shown in the same size; the page behind a
spectate link and a tournament's page always show pictures (see SPECTATE-004, TDRAW-019).

| Size | How a card looks |
|---|---|
| Compact | its picture with its level and its song's name on it, no number, as large as the whole draw fits the screen; below a smallest size the pictures don't shrink any more, and the page scrolls |
| Table | a row with its number in the order of play, its picture, its level and its song's name, and in the draw, not in a match, its BPM and its length |

#### Scenario: twelve cards on a desktop
- **GIVEN** PlayerSeven's draw holds three cards on a screen of 1280 by 820 pixels
- **WHEN** they raise the number to 12 and draw
- **THEN** the pictures are smaller, and all twelve are in sight

### Requirement: RAND-030 A match shows the players the one thing to do
"Start a match" - in the page's menu, and on a desktop beside the title once the draw has five cards - MUST ask for
the event and round, a first player and a second player, all of which can stay empty, and MUST then lay out the draw
in match mode: the match's name, or "Match", who is playing, "Protect a chart" or "Veto a chart" in large letters, the
cards, and what the players need for marking them. Match mode MUST take the whole screen (see NAV-016), with nothing
else on it but the two sizes (see RAND-007) and the way out, "Back to the draw", and MUST NOT say whose turn it is or
how many marks are left. It MUST be a step of its own in the browser: Back leaves it, and a page that's loaded again
is in match mode still when the draw is kept and the match has a name, a player or a mark; without any of them it
opens the draw. While the match lasts (see RAND-032) the page MUST offer "Back to the match".

#### Scenario: a quarterfinal
- **GIVEN** PlayerOne has drawn seven cards on their laptop
- **WHEN** they press Start a match, type "Friday Bracket, Quarterfinal 2", "PlayerTwo" and "PlayerThree", and press Start
- **THEN** the page is headed "Friday Bracket, Quarterfinal 2" and "PlayerTwo vs PlayerThree", over "Protect a chart"
- **AND** the filter, the map, the buckets and Draw are gone

#### Scenario: out and in again
- **GIVEN** PlayerOne is in match mode, with one chart vetoed
- **WHEN** they press Back in their browser and then "Back to the match"
- **THEN** match mode is there again, with the same chart vetoed

### Requirement: RAND-031 Clear vetoes puts the vetoed charts in a list
Clear vetoes MUST take every vetoed card out of the field and name it in a list under the field, headed "Vetoed"; the
others close up in their order, and with no vetoed card in the field it MUST NOT be pressable. A press on a chart in
the list MUST restore it: it's back in its place, without the veto. The draw MUST keep every card, cleared or not.
When every card is in the list, the field MUST say "Every chart is vetoed".

#### Scenario: thirteen cards, four of them vetoed
- **GIVEN** a match over 13 cards, of which four are vetoed and two protected
- **WHEN** PlayerSix presses Clear vetoes
- **THEN** nine cards are in the field, and the four stand under "Vetoed"
- **AND** the two protected ones still are

#### Scenario: one of them comes back
- **GIVEN** the second and the fifth card of a match were vetoed and cleared
- **WHEN** PlayerSix presses the second one under "Vetoed"
- **THEN** it's the second card again, and not vetoed

### Requirement: RAND-032 A match lasts as long as its draw
The marks, the match's name and who is playing MUST last until the whole draw is dealt anew, or until "Start another
match" begins one over the same cards. A card that's swapped, added or taken out, or a single bucket that's dealt
again, MUST NOT end the match: a new card comes without a mark. The arrow that brings back a draw (see RAND-027) MUST
bring back its match, with its marks.

#### Scenario: a Draw by mistake
- **GIVEN** PlayerOne's match has two protected and two vetoed charts, and they are back at the draw
- **WHEN** they press Draw, which deals seven new cards, and then the arrow
- **THEN** the first seven cards lie there again, and "Back to the match" shows the four marks

#### Scenario: a card nobody can play
- **GIVEN** PlayerOne's match has one protected chart, and another chart turns out to be locked on their machine
- **WHEN** they go back to the draw and swap that one
- **THEN** the match goes on, with the new chart unmarked and the protected one still protected

### Requirement: RAND-012 Only a tournament's staff and the maintainer change a match's cards
Protecting, vetoing, clearing vetoed cards, adding a chart and every other change to the cards of a tournament's match
MUST be done only by someone holding a role on that tournament - the Head TO, a TO or an Assistant - or by the
maintainer, and MUST be refused for anyone else. Who holds those roles is the tournaments' own rule (see TOURN-001),
as is how a Head TO brings helpers in with invite links (see TOURN-005).

| Who | Changes a match's cards |
|---|---|
| the Head TO, a TO or an Assistant of the tournament | yes |
| the maintainer | yes |
| anyone else | no |

#### Scenario: an Assistant runs the draft
- **GIVEN** PlayerTwelve is an Assistant on the tournament "Example Cup", whose match "Round 1" holds Chimera D22
- **WHEN** PlayerTwelve vetoes Chimera
- **THEN** Chimera is vetoed in "Round 1" for everyone who looks at it

#### Scenario: a helper whose role was taken away
- **GIVEN** PlayerFifteen's Assistant role on "Example Cup" was removed while their phone had "Round 1" open
- **WHEN** PlayerFifteen vetoes Chimera on that phone
- **THEN** Chimera stays unmarked for everyone else watching the match

### Requirement: RAND-014 The account purge takes a player's draw and leaves the tournaments' matches
When a player's account is purged, their draw and all its cards MUST be deleted with the rest of their randomizer
data (see PURGE-004), and the matches of a tournament they ran MUST NOT be deleted.

#### Scenario: a purged organizer
- **GIVEN** PlayerFourteen has a draw of their own and is Head TO of "Example Cup", which has two matches
- **WHEN** PlayerFourteen's account is purged
- **THEN** PlayerFourteen's draw is gone
- **AND** "Example Cup" still has both matches

### Requirement: RAND-016 On a phone the page docks its actions
Below 960 pixels wide, and on a tablet held upright, `/ChartRandomizer` MUST dock its controls in the bar above the
bottom nav (see NAV-016), as the table says, and Draw MUST be in it whatever else is open but match mode. On a phone
held on its side the controls MUST stand beside the cards.

| The draw | The bar holds |
|---|---|
| one bucket | its filter, one row of bars for its levels, which folds away with every Draw, and under them the arrow back, the number of cards and Draw |
| several buckets | the arrow back and Draw; a press on a bucket's row brings up that bucket's filter, the whole map and its number |
| in match mode | the arrow back, Protect or Veto, and Clear vetoes |

#### Scenario: a draw on a phone
- **GIVEN** a visitor has a screen 390 pixels wide
- **WHEN** they open `/ChartRandomizer` for the first time
- **THEN** the bar above the bottom nav holds the filter `level between S15-S18`, a row of bars, the arrow back, "3" and "Draw 3"

### Requirement: RAND-017 The Chart Randomizer reads in the page's language
Every word the Chart Randomizer writes, on the page and in whatever opens over it, MUST read in the page's language
(see LANG-002), every message, label and hint the randomizer specs quote included, apart from the refusals that the
tournament specs say read in English. A filter MUST read the same in every language (see PQL-001). Song, chart, mix,
tournament and match names MUST read as written.

#### Scenario: a Spanish reader opens the page
- **GIVEN** a visitor reads the site in Español (España)
- **WHEN** they open `/ChartRandomizer`
- **THEN** the button behind the last card reads "Una más"
- **AND** the filter reads `level between S15-S18`
