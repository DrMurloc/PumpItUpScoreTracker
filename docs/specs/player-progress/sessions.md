---
prefix: SESSION
claims:
  routes: ["/Player/{UserIdParam:guid}/Sessions"]
---
# Sessions - one session of a player, on top of everything before it

## Purpose

`/Player/{UserIdParam:guid}/Sessions` shows one session of a player on top of everything they had passed before it.
Every chart ever passed on the mix is a light in its folder's tower, the session's own are the large ones, and a row
of bars under the towers goes back through every session before. A link can name the session to show, which is how a
Discord session card, the home page's highlights feeds and an import's "View your session" land on the night they
describe. Anyone may read a public player's page; a private player's page is their own alone. What a session is (see
UNDO-004), how a play is classified and numbered (see HISTORY-011, HISTORY-012), what a session's highlights and
milestones are (see HILITE-015), where a score stands among peers (see PEERS-009, PEERS-011), how the towers and the
bars behave (see GAMELIB-022, GAMELIB-023), the Score Breakdown Dialog (see PSCALC-022), the chart details dialog, the
Hardmode switch and its banner (see HARDMODE-015, HARDMODE-016), and the March of Murlocs prompt (see MOMREC-015) each
have their own specs; this one says how the page puts them together.

## Requirements

### Requirement: SESSION-001 Who may open the page
`/Player/{UserIdParam:guid}/Sessions` MUST show a public player's sessions (see VISIBLE-001) to anyone, signed in or
not, and a private player's sessions to that player alone. Anyone else opening a private player's page, and anyone
opening an address whose id names no player, MUST be sent to `/` without the player's name or anything of theirs being
shown. To anybody but the player the page MUST say whose it is, with their avatar and name over the headline, and MUST
NOT speak to the reader as if they were the player.

#### Scenario: a private player's page
- **GIVEN** PlayerTwo's profile is private
- **WHEN** PlayerOne opens PlayerTwo's Sessions page
- **THEN** PlayerOne is sent to `/`
- **AND** PlayerTwo's name is never shown

#### Scenario: your own private page
- **GIVEN** PlayerTwo's profile is private
- **WHEN** PlayerTwo, signed in, opens their own Sessions page
- **THEN** their sessions are shown

### Requirement: SESSION-024 One mix at a time
The page MUST show the sessions of one mix, the first row of the table that applies naming it, and MUST say which with
the count of charts passed on it. A session is one as the fold gathers them (see UNDO-004), which is why several
imports in one evening read as one session. Sessions MUST be ordered by their last play, and the one shown MUST be the
newest unless the address names another (see SESSION-004).

| The first that applies | The mix shown |
|---|---|
| the address names a session the player holds | that session's |
| the player has a session on the mix in view | the mix in view |
| otherwise | the mix of the player's newest session |

#### Scenario: an evening of imports
- **GIVEN** PlayerThree ran three Phoenix 2 imports between 19:00 and 21:30 UTC, and one Phoenix import at 20:00 UTC
- **WHEN** they open their Sessions page with Phoenix 2 in view
- **THEN** the three Phoenix 2 imports are one session, and it is the one shown
- **AND** the Phoenix import is not on the page

#### Scenario: a link to another mix
- **GIVEN** PlayerOne's mix in view is Phoenix 2
- **WHEN** they open the link of a Discord card for PlayerThree's Phoenix session
- **THEN** the page shows that session, on Phoenix

#### Scenario: nothing on the mix in view
- **GIVEN** a visitor's mix in view is Phoenix 2, and PlayerThree has only ever played Rise
- **WHEN** the visitor opens PlayerThree's Sessions page
- **THEN** it shows PlayerThree's newest Rise session

### Requirement: SESSION-025 The first screen comes with the page
The first response MUST carry the headline, the towers, the bars and the numbers of the session shown (see SESSION-026
to SESSION-028), and the live page MUST take their place without moving them once its connection is up. Until then the
bars MUST follow a thumb, and letting go MUST open that session as a new page. A part that is worked out later MUST
find its room already kept. The page MUST ask search engines not to list it. A player with no sessions on any mix MUST
be shown "No sessions yet" over dark towers in place of all of it.

#### Scenario: a slow connection
- **GIVEN** PlayerFour opens their Sessions page on a phone, and the live connection takes three seconds
- **WHEN** the first response arrives
- **THEN** "12 new passes" and its towers are on the screen
- **AND** pulling the bars back shows the towers of earlier sessions

#### Scenario: nothing recorded
- **GIVEN** PlayerFour has never recorded or imported a score
- **WHEN** they open their Sessions page
- **THEN** the page says "No sessions yet"

### Requirement: SESSION-004 A link or a pick names the session shown
An address carrying `?session={id}`, where the id is any stored session the player's sessions hold, MUST show the
session that holds it, wherever in the history it sits. Picking another session, from the bars, the buttons beside the
headline, its card or a story that names it, MUST show that session in place, mark its card "Showing", rewrite the
address to carry its `?session=` without loading a new page, and leave the cards and their page as they were. Plays
from before sessions were kept (see SESSION-031) carry no id, and picking them MUST do nothing but say "Those plays
are from before sessions were kept."

#### Scenario: a link to the second import of a night
- **GIVEN** PlayerFive's Phoenix 2 night of two imports is one session, and it is now twenty sessions back
- **WHEN** they open the link carrying the first import's id
- **THEN** the whole night is shown

### Requirement: SESSION-005 A link to a session that is gone
When the address names a session the player's history does not hold - an undone one, or an id that is not theirs - and
the player has other sessions, the page MUST show the notice in the table above the newest session.

| Notice | Text |
|---|---|
| a linked session the history does not hold | "That session was undone, so it no longer exists. Showing the most recent one instead." |

#### Scenario: a Discord card after an undo
- **GIVEN** PlayerSix undid the import a Discord session card links to
- **WHEN** they open that card's link
- **THEN** the page says the session was undone
- **AND** shows their newest session

### Requirement: SESSION-026 The headline says how much was new
Over the towers the page MUST say which of the player's sessions on the mix it shows, counted from the first one kept,
with its day or its first and last day, and then in large words the first row of the table that applies. Under them it
MUST name what the headline leaves out, the plays and, beside new passes, the better scores, each leading to its place
on the page.

| The session | The headline |
|---|---|
| the player's first on the mix, with new passes | "The first {n} passes" |
| any other with new passes | "{n} new passes" |
| with better scores and no new pass | "{n} better scores" |
| with neither | "{n} plays" |

#### Scenario: a big night
- **GIVEN** PlayerSeven's fortieth Phoenix 2 session, on Wednesday 25 November, holds 55 plays, 40 of them New Passes and 1 an Upscore
- **WHEN** it is shown
- **THEN** it reads "Session 40, Wed 25 Nov" and "40 new passes"
- **AND** under it "55 plays" and "1 better score"

#### Scenario: one play
- **GIVEN** PlayerSeven's session holds one play, an Upscore
- **WHEN** it is shown
- **THEN** it reads "1 better score", and "1 play" under it

### Requirement: SESSION-027 The numbers beside it
The page MUST show the numbers of the table that the mix has and the player holds, each as the session left it, with
what the session added beside it where it added something, and its own past as small steps, one for each session since
its present level began. A number the mix or the player does not have, and the level of a type with no street of its
own (see SESSION-028), MUST NOT be there.

| Number | What it shows |
|---|---|
| "PUMBILITY" | the combined pool as a whole number, the gain written as RATING-015 writes one, the level it is on and what is missing to the next |
| "World" | the estimated place on the official PUMBILITY board (see RANKINGS-018), the combined board's, else the Doubles', else the Singles', as "~#{place}", with the places climbed, the place before and the board's day |
| "Singles level", "Doubles level" | the competitive level and its gain to two decimals, and since when it has been above its whole number |

#### Scenario: a session that moved the pool
- **GIVEN** PlayerEight's session raised their PUMBILITY from 17,718 to 17,740 over two imports
- **WHEN** it is shown
- **THEN** PUMBILITY reads 17,740 and +22, and "DIAMOND LV.4, 60 to LV.5"

#### Scenario: a Singles player
- **GIVEN** PlayerEight has never played a Double
- **WHEN** their session is shown
- **THEN** there is a Singles level and no Doubles level

#### Scenario: an XX session
- **GIVEN** PlayerEight's newest session is a day of XX plays
- **WHEN** it is shown
- **THEN** no number stands beside the headline

### Requirement: SESSION-028 Which folders have a tower
The skyline MUST have a street of towers for Singles and one for what the mix calls its doubles, and in them the
towers the table gives, counted by the charts the player has passed on the mix up to their newest session.

| Folders | Their tower |
|---|---|
| a type with at least a tenth of the player's passes: its hardest level passed and the twelve below it | one for each level passed |
| the levels of that type below those | one together, "to {level}" |
| a level of that type tried and never passed, no more than two levels from its hardest pass | one, empty |
| a type with fewer passes | one for all of them, at the end of the other type's street |
| a type never passed, beside one that was | none |
| co-op charts, whatever their number of players | one together, at the end of the last street |

#### Scenario: only Singles
- **GIVEN** PlayerNine has passed 308 Singles and never played a Double
- **WHEN** their session is shown
- **THEN** there is one street, of Singles

#### Scenario: a single Single
- **GIVEN** PlayerNine has passed 137 Doubles and one Single
- **WHEN** their session is shown
- **THEN** the Single has one tower beside the Doubles, and there is no street of Singles

#### Scenario: a strong player's easy charts
- **GIVEN** PlayerNine's hardest Single passed is an S24, and they have passed charts of every level from S5
- **WHEN** their session is shown
- **THEN** the Singles street begins with one tower "to 11", and S12 to S24 have one each

### Requirement: SESSION-029 Going from session to session
Beside the headline the page MUST offer one session back and one on, each off where there is none, and "Latest" while
an older one is shown. Under the towers the bars (see GAMELIB-023) MUST hold every session of the mix, and on the
player's own page a place at the end for the next one; a button beside the count of charts MUST play the towers from
the first session to the one shown. With one session there MUST be no bars, and with two no button to play.

#### Scenario: back to the latest
- **GIVEN** PlayerTen has 40 sessions and is looking at the 36th
- **WHEN** they press "Latest"
- **THEN** the 40th is shown, and "Latest" is gone

### Requirement: SESSION-032 What each mix can say
The page MUST show the parts of the table on the mixes that have them, and on the others MUST leave each out without a
word or an empty place.

| Part | On |
|---|---|
| towers, bars, plays, sums and session cards | every mix |
| PUMBILITY, competitive levels, titles, folder tiers and grades | Phoenix, Phoenix 2, Rise and Rise Arcade |
| the place in the world | Phoenix and Phoenix 2 |
| plays past the Phoenix best | Phoenix 2 |

#### Scenario: an old mix
- **GIVEN** PlayerTwentyFive has XX plays on three days
- **WHEN** they open their Sessions page with XX in view
- **THEN** it shows their towers, plays and session cards
- **AND** nothing says that something is missing

### Requirement: SESSION-008 While the session's highlights are still being worked out
When the page reads the session, if any of its stored sessions with a recorded arrival time had activity within the
last 4 minutes 5 seconds and is not a sitting still waiting to close, and none of the session's highlights or
milestones has been written yet, the page MUST keep the headline, the towers and the bars, say "What they moved is
still being worked out." under the headline, and show the numbers of SESSION-027 as they stood before the session,
marked "Before this session". It MUST stay so until the page reads the session again, and a session with no stored
session - older plays grouped by day - MUST never show it.

#### Scenario: opened straight after an import
- **GIVEN** PlayerNine's import finished a minute ago and its highlights are not yet written
- **WHEN** they open their Sessions page
- **THEN** the page says what the session moved is still being worked out
- **AND** the towers already show the import's new passes

#### Scenario: a sitting still open
- **GIVEN** a partner tool posted PlayerNine's Rise plays a minute ago into a sitting that has not closed
- **WHEN** they open their Sessions page
- **THEN** the plays show, and nothing says it is still being worked out

### Requirement: SESSION-009 Your own page catches up when the highlights are written
While a signed-in player has their own Sessions page open, each time their session's highlights are written the page
MUST read the sessions again and show the result: the session they picked, if they picked one, and otherwise the
newest. Anyone else's open page MUST show the highlights from its next load.

#### Scenario: the waiting ends
- **GIVEN** PlayerNine is on their own Sessions page, which says that what the session moved is still being worked out
- **WHEN** their session's highlights are written
- **THEN** the page shows what the session moved, and nothing was pressed

#### Scenario: looking at an older session meanwhile
- **GIVEN** PlayerNine picked a session of last week on their own page
- **WHEN** a new import's highlights are written
- **THEN** last week's session is still the one shown

### Requirement: SESSION-010 Titles you're working on
Under "Titles you're working on" the session MUST show one bar per scope it made title progress in (see TITLE-006) - a
Phoenix difficulty level, or a Phoenix 2 pool - naming the title being worked on there and drawing how far the session
moved along it, from its earliest old share to its latest new one, each printed as a whole percent "{old}% → {new}%".
Bars MUST be ordered by the new share, highest first, and a bar whose title has a required rating MUST read "{n} of
{m} rating". The section MUST be absent when the session made no title progress. The Hardmode pools the session moved
MUST be drawn under their own heading, "Hardmode ladders", as HARDMODE-017 says, never under "Titles you're working
on".

#### Scenario: two folders worked on
- **GIVEN** PlayerTen's Phoenix session moved their level 20 title from 40% to 55% and their level 21 title from 70% to 72%
- **WHEN** they open the session
- **THEN** the level 21 bar comes first, reading "70% → 72%", then the level 20 bar reading "40% → 55%"

### Requirement: SESSION-011 Titles you earned
Under "Titles you earned" the session MUST show one strip for each of its milestones (see HILITE-015) other than title
progress, in the table's order: a value that moved several times in the session - a pool, a competitive level, an
estimated place on one board, a folder's standing - MUST be one strip from its earliest old value to its latest new
one, a folder's tier or grade keeping the "from" only where the session ended above it, and each other milestone its
own strip. The section MUST be absent when there is none. A milestone recorded under no stored session, such as a new
weekly place (see HILITE-017), MUST NOT appear (see HILITE-018). On a mix that plays by Phoenix 2's PUMBILITY rules, a
PUMBILITY gain that crossed a PUMBILITY level MUST read as "Level Up" and the level reached, unless the session also
completed a PUMBILITY gem title.

| Milestone | Chip | Line |
|---|---|---|
| PUMBILITY gain | "PUMBILITY" | "{old} → {new} (+{gain})" |
| Singles or Doubles competitive gain | "Competitive" | "Singles {old} → {new}" or "Doubles {old} → {new}", to two decimals |
| title completed | "Title" | "Completed {title}" |
| folder passed in full | "Folder Lamp" | "All {folder} passed" |
| folder progress | "Folder" | "{folder} — {completion}", or "{folder} — {completion} at {grades}", with " 🎉" when it lamped |
| folder grade or plate floor | "Folder Lamp" | "All {folder} at {floor} or better", a grade by its name and a plate by its name without spaces, such as "FairGame" |
| Singles or Doubles PUMBILITY gain | "PUMBILITY" | "Singles {old} → {new} (+{gain})" or "Doubles …" |
| estimated place on an official PUMBILITY board | "Official board" | "PUMBILITY ~#{old} → ~#{new}", the board's type after "PUMBILITY" for Singles or Doubles, or "~#{new}" alone for a first placing |
| a Hardmode pool's gain | "Hardmode" | as its PUMBILITY twin |

#### Scenario: a pool that rose in three imports
- **GIVEN** PlayerEleven's Phoenix night of three imports raised their PUMBILITY from 16,900 to 16,950, then 16,990, then 17,010
- **WHEN** they open the session
- **THEN** one PUMBILITY strip reads "16,900 → 17,010 (+110)"

### Requirement: SESSION-017 The plays, a tab for each kind
Under "Plays", with their count, the session MUST list its plays, breaks included: hardest chart first, a chart's
plays together, newest first. A line above MUST say when they were played, by the server's clock, and where they came
from (see SESSION-033). The tabs of the table MUST narrow the list, each with its count and none for a kind the
session does not have; the first one there MUST be open. Eight plays MUST show at first, five where the page is
narrower than 700 pixels, then a button brings the rest when they are fifty or fewer, else fifty more at a press. Each
play MUST show the chart's difficulty bubble, jacket and song name, its marks (see SESSION-014), its score or stage
break line (see HISTORY-009), its judgment strip when the play has judgments, its standing (see SESSION-016), its
classification (see HISTORY-011) with "+{gain}" for a better score, and what came before it on that chart.

| Tab | Its plays |
|---|---|
| Highlights | new passes and better scores that earned a highlight (see HILITE-004) |
| All plays | all of them |
| New passes, Upscores | those of that classification |
| Played before | those of a chart the player had played in an earlier session |
| Breaks | every play that was not passed |

| When it was played | The line begins |
|---|---|
| at one minute | "{time}." |
| in one evening | "{from} to {to}, {length}." |
| in two or three evenings | each with its day, its times and its count of plays |
| in more | "{n} evenings, {first day} to {last day}." |

#### Scenario: a long session
- **GIVEN** PlayerSeventeen's session holds 23 plays, none with a highlight
- **WHEN** they open the session on a desktop
- **THEN** All plays is open with 8 plays and "Show all 23"

#### Scenario: a session of hundreds
- **GIVEN** PlayerSeventeen's session holds 1,120 plays over 49 evenings
- **WHEN** they open All plays and press "Show 50 more of 1,120"
- **THEN** 58 plays show
- **AND** the line above reads "49 evenings, Tue 21 Jul to Tue 8 Sep."

#### Scenario: a better plate
- **GIVEN** PlayerSeventeen passed an S14 again with the same score and a better plate
- **WHEN** the session is shown
- **THEN** the play is an Upscore that says "The same score with a better plate", with no "+0"

### Requirement: SESSION-013 A highlight sits on the play that earned it
A chart's highlights MUST sit only on the session's plays of that chart classified New Pass or Upscore, in time
order, the newest highlights on the newest of those plays and any highlights beyond their number on the newest one;
a chart's other plays - breaks, repeats, plays that never became the record - MUST carry no mark, and a highlight on a
chart with no such play MUST show nowhere.

#### Scenario: four tries and a pass
- **GIVEN** PlayerThirteen stage broke a D23 four times and then passed it, the pass placing on the official board
- **WHEN** they open the session
- **THEN** only the pass carries the official-board mark

### Requirement: SESSION-014 The marks a play wears
A play's row MUST carry the marks in the table, in its order, each with its tip.

| Mark | When | Tip |
|---|---|---|
| PUMBILITY top 50, with its place "#{n}" | the chart is in the player's PUMBILITY top 50 | "In your PUMBILITY top 50" |
| "+{gain}" | the play added to the player's PUMBILITY | "What this play added to your PUMBILITY" |
| Hardmode fifty, with its place "#{n}" | the chart is in the player's Hardmode fifty | "In your Hardmode fifty" |
| "+{gain}" | the play added to the player's Hardmode pool | "What this play added to your Hardmode pool" |
| nearly complete | the play's folder is nearly complete | "Nearly complete folder" |
| what it rates, one decimal | the play is not broken and not co-op, and what its score rates on the competitive scale is at least 0.05 above the level the batch opened at | "What this score rates, against your level when the session reached it" |
| "~#{place}" | an estimated place on the chart's official board | "Estimated place on the official board" |
| "other mix" | the play is marked "Passed in other mixes" (see HISTORY-011) | "Passed in other mixes" |
| "+{n} over Phoenix" | SESSION-015 | "The first Phoenix 2 score to beat your Phoenix 1 best" |

#### Scenario: a play under the competitive threshold
- **GIVEN** PlayerFourteen's batch opened at 22.48, and their S23 score rates 22.51
- **WHEN** they open the session
- **THEN** the S23 row carries no competitive readout

### Requirement: SESSION-015 Passing your Phoenix 1 best
On a Phoenix 2 session, a play that is not broken MUST be marked "+{n} over Phoenix", n its score less the player's
best passing Phoenix score on the same chart as it stands when the page is read, when the score is above that best and
the play's previous best (see HISTORY-011) is below it or there is none; every other play MUST NOT be marked, and a
Phoenix session's plays never are.

#### Scenario: the first time past
- **GIVEN** PlayerFifteen's Phoenix best on a returning D21 is 955,000, and their Phoenix 2 best on it before tonight is 948,000
- **WHEN** tonight's 961,000 on it is shown
- **THEN** it is marked "+6,000 over Phoenix"

#### Scenario: already past
- **GIVEN** PlayerFifteen's earlier Phoenix 2 pass on that D21 was 961,000
- **WHEN** tonight's 965,000 on it is shown
- **THEN** it carries no "over Phoenix" mark

### Requirement: SESSION-016 Scores are colored by their standing among peers
A play's score that is not broken MUST be colored by where it stands, as the page reads it, among the peers of the
player whose page it is (see PEERS-009), and beside it the page MUST print the standing (see PEERS-011): nothing when
no standing was measured or the play is broken. The plays MUST show before their standings are known, plain, and MUST
NOT move when the standings come.

#### Scenario: a visitor on someone else's page
- **GIVEN** PlayerSixteen chose their rivals as their peers, and PlayerOne opens PlayerSixteen's public Sessions page
- **WHEN** a session is shown
- **THEN** its scores are colored against the competitive default, not PlayerSixteen's rivals

#### Scenario: the colors come later
- **GIVEN** the standings of a session's 55 plays take a second to work out
- **WHEN** PlayerSixteen opens the session
- **THEN** its plays are there at once, and their colors a second later in the same places

### Requirement: SESSION-018 A chart opens its details
A play's song name MUST open the chart details dialog on that chart, on the session's mix, as DETAILS-010 says for
this page; a standing's source MUST open that source's board (see CHARTLB-004).

#### Scenario: a song name
- **GIVEN** PlayerEighteen's session lists District 1 D21
- **WHEN** they choose its song name
- **THEN** the chart details dialog opens on District 1 D21 on the session's mix

### Requirement: SESSION-019 A play's judgments open its breakdown
A play MUST show a judgment strip only when it has judgments; the strip opens the Score Breakdown Dialog as PSCALC-022
says, and is a plain readout on a play it does not open for. The dialog says how close the play was to the next letter
and what would have reached it (see PSCALC-008).

#### Scenario: how close to the next letter
- **GIVEN** PlayerNineteen's session holds a pass of 980,100 with its judgments
- **WHEN** they choose its judgment strip
- **THEN** the Score Breakdown Dialog opens on that play
- **AND** it says how many points the next letter was away

### Requirement: SESSION-030 What all sessions add up to
Under the plays the page MUST show what the player's sessions on the mix add up to, up to and with the one shown: the
numbers of the table, each with what this session added and small bars, one for each session. They MUST count what the
Leaderboards count as a play (see NUMBERS-001), so that all sessions together are the player's own numbers there, and
MUST say since which day. A number that is nothing so far MUST NOT be there. Where the session took one past a round
number, or added the most, second most or third most of any session so far, it MUST say so.

| Number | Counts as | Round every |
|---|---|---|
| "Arrows pressed", "Perfects" | NUMBERS-002 | 250,000 |
| "Time played" | NUMBERS-003 | 10 hours |
| "Plays" | NUMBERS-002 | 500 |
| "Days played" | NUMBERS-002 | 25 |
| "Perfect Games" | the plays that scored 1,000,000 and became the record | 25 |

#### Scenario: past a million and a quarter
- **GIVEN** PlayerTwentyFour had pressed 1,244,015 arrows on Phoenix 2, and tonight's session adds 49,649
- **WHEN** the session is shown
- **THEN** "Arrows pressed" reads 1,293,664, "+49,649" and "past 1,250,000"

#### Scenario: scores a tool posted without judgments
- **GIVEN** none of PlayerTwentyFour's plays came with judgments
- **WHEN** a session is shown
- **THEN** plays, time and days are there, and arrows and Perfects are not

### Requirement: SESSION-022 The session cards
Under "Every session" each session of the mix MUST be a card showing what the table says, eight cards to a page in the
order of SESSION-024, with page buttons only when there is more than one page.

| Part | Shows |
|---|---|
| which and when | "Session {n}", and its last play's date and time in the server's time zone, or its first and last day |
| the night | its new passes over a line and its better scores under it, folder by folder (see GAMELIB-024) |
| counts | its new passes, better scores and plays, counted as SESSION-026 counts them |
| mix and source | its mix's name and its source (see SESSION-033), and its levels for each chart type, as "S17–22, D19–23", a type played at one level alone as "S20" |
| art | the jackets of up to three of its charts, hardest first |
| the session shown | "Showing" |
| while its highlights are being worked out (see SESSION-008) | "Still being worked out" |

#### Scenario: a quiet session
- **GIVEN** PlayerTwentyTwo's session of 12 Singles plays, two of them New Passes
- **WHEN** its card is shown
- **THEN** it reads 2 new, 0 better and 12 plays
- **AND** its picture has two blocks over the line and none under it

### Requirement: SESSION-023 Jumping back to a day
The "Sessions before" date field, which takes a date up to today and can be cleared, MUST limit the session cards to
sessions whose last play came before the start of that date, return the cards to their first page, and leave the
session shown as it was. It MUST be there only when there is more than one page of cards. A date with no session
before it MUST show "No sessions here" and "Nothing was recorded before that day."; clearing the date MUST bring every
session back.

#### Scenario: before the first of the month
- **GIVEN** PlayerTwentyThree's sessions run from 2026-09-03 to 2026-11-20
- **WHEN** they pick 2026-10-01 under "Sessions before"
- **THEN** the first card is their last session of September
- **AND** the cards are on their first page

### Requirement: SESSION-031 Plays from before sessions were kept
Plays that belong to no stored session (see UNDO-003) MUST be told as one group, "Before sessions were kept", whatever
their days: their passes are lights that were there from the start, they are the first bar when the player has any,
and one card after all others, without a number. They MUST count in the sums as far as SESSION-030 lets them, with how
many they are said beside it, and never as a session. A player with nothing else on the mix MUST be shown that group
as if it were their one session.

#### Scenario: years of Phoenix
- **GIVEN** PlayerTwentyFive's Phoenix history holds 1,800 passes on 230 days before sessions were kept, and nine sessions since
- **WHEN** they open their Sessions page on Phoenix
- **THEN** the newest is "Session 9", and the towers hold the 1,800 passes too
- **AND** the cards are nine sessions and one "Before sessions"

#### Scenario: nothing since
- **GIVEN** PlayerTwentyFive played Phoenix only before sessions were kept, and passed 640 charts
- **WHEN** they open their Sessions page on Phoenix
- **THEN** it reads "Before sessions were kept" and "640 new passes", over their towers

### Requirement: SESSION-033 A source has one name everywhere
The plays' line, the session cards and the Score Breakdown Dialog MUST name a source as the table says; a session's is
the source most of its plays came from, the dialog's the play's own. The plays' line MUST add the game tag the import
read, where there is one.

| A play's source | Its name |
|---|---|
| an official import | "Official import" |
| a spreadsheet upload | "CSV upload" |
| a backfill | "Backfill" |
| any other | "Play session" |

#### Scenario: an import
- **GIVEN** PlayerTwentySix's session holds 40 plays of a Phoenix 2 import that read the game tag SIXMAIN
- **WHEN** it is shown
- **THEN** the line over its plays ends "Official import from the card SIXMAIN, Phoenix 2"

### Requirement: SESSION-020 With Hardmode off, the page leaves Hardmode out
Where the player whose page it is has Hardmode off (`Universal__HardmodeOptIn`), the page MUST leave out the
Hardmode facts HARDMODE-015 names, which on this page are the "💀" mark and the Hardmode gain on plays and cards, the Hardmode strips, "Hardmode ladders" and the
Hardmode headline on session cards, so a chart whose only highlight was its Hardmode place drops out of "Highlights"; whose switch
is read, and when, is HARDMODE-015's.

#### Scenario: a visitor follows the owner's switch
- **GIVEN** PlayerTwenty has Hardmode off, and a visitor with Hardmode on opens PlayerTwenty's Sessions page
- **WHEN** a session that moved PlayerTwenty's Hardmode pool is shown
- **THEN** no Hardmode strip or mark is shown

### Requirement: SESSION-021 Two offers on your own page alone
On their own Sessions page a signed-in player MUST be shown the March of Murlocs prompt (see MOMREC-015) for the
session shown and, when the mix in view is Phoenix 2, the Hardmode banner (see HARDMODE-016); anyone else viewing the
page MUST be shown neither.

#### Scenario: a visitor
- **GIVEN** PlayerOne opens PlayerTwentyOne's public Sessions page
- **WHEN** a session is shown
- **THEN** no March of Murlocs prompt and no Hardmode banner is shown
