---
prefix: BUILTON
---
# What a session built on - its cards, its sentence and the stories behind them

## Purpose

A session on the Sessions page (see SESSION-024) is more than its plays: it completes a title that was weeks in
coming, puts a third chart into a folder, passes a chart that had held out for a month, or takes a first place on a
weekly chart. This spec says which of those things stand as cards under the towers and in which order, how each says
what came before it, what the sentence beside the headline says, what a session's card in the list says of it, and the
story that opens behind each card, tower and number. What a milestone is and when one is recorded (see HILITE-015),
what a title asks for (see TITLE-002, TITLE-004), the tier and the grade a folder holds (see FOLDER-003, FOLDER-004),
how a play is classified (see HISTORY-011), the Weekly Charts (see WEEKLY-009), the Daily Step (see DAILY-005),
Hardmode and its switch (see HARDMODE-002, HARDMODE-015) and how a way up and a chart's tries are drawn (see
GAMELIB-025, GAMELIB-026) have their own specs.

## Requirements

### Requirement: BUILTON-001 A card stands for what the session moved, and for nothing else
Under "What it built on", with the mix's name, the page MUST show a card for each thing in the table that the session
shown did on its mix. What it did not move MUST have no card, and a session that moved none of it MUST have no such
section. A run the player ended with a Stage Pass (see HISTORY-007) MUST NOT count as a fail. In a player's first
session on the mix, or over the plays from before sessions were kept where there are any (see SESSION-031), the
heading MUST be "Where it starts".

| Card | When the session |
|---|---|
| where it starts | stands under that heading and passed a chart |
| a title | completed a rung of a ladder of titles (see TITLE-006) |
| other titles | completed titles that stand on no ladder, [CO-OP] rungs, or a Phoenix title that is the only one of its level |
| the first of a level | passed a chart of a type above every level of it the player had passed on the mix |
| the second or the third of a folder | holds a pass that earned Folder debut as the second or the third (see HILITE-009) |
| a folder further on | took a folder to a higher tier with a new pass in it |
| a better grade | raised the grade a folder holds, without a higher tier |
| passed after a fail | passed, for the first time on the mix, a chart an earlier session had failed |
| still open | failed, and never passed, a chart first tried in an earlier session and now played three times or more |
| a level of PUMBILITY | brought PUMBILITY to a higher level (see TITLE-005) and completed no PUMBILITY title |
| a title in the making | moved a ladder without completing a rung of it (see BUILTON-006) |
| a whole level | took the player's competitive level of a type past a whole number for the first time |
| past the Phoenix best | holds plays that SESSION-015 marks |
| better scores | holds Upscores |
| Weekly Charts | got a place on a weekly chart (see BUILTON-018) |
| Daily Step | got a place on a Daily Step (see BUILTON-019) |
| Hardmode | raised the player's Hardmode pool, their Hardmode switch being on (see BUILTON-020) |

#### Scenario: an evening with three things
- **GIVEN** PlayerOne's session completed [D] ADVANCED LV.10, passed an S21 that an earlier session had failed, and has 4 Upscores
- **WHEN** it is shown
- **THEN** "What it built on" holds a card for the title, one for the S21 and one for the 4 better scores
- **AND** nothing there speaks of their folders, whose tiers and grades stayed, or of Weekly Charts, which it had none of

#### Scenario: nothing moved
- **GIVEN** PlayerOne's session holds three plays of charts they had passed with better scores before
- **WHEN** it is shown
- **THEN** there is no "What it built on"

### Requirement: BUILTON-002 The biggest thing with a past leads, large
The heaviest card that has a past MUST stand first, and large: one that earlier sessions added to, that took tries, or
that tells of a first. Where no card has one, the heaviest MUST stand first in the size of the others. After the first
card MUST come those for what the session was entered in: Weekly Charts, Hardmode, the Daily Step. One of these MUST
lead only when it weighs more than 890, or when nothing else that weighs more than 410 has a past; Weekly Charts have
one from three charts on. The rest MUST follow by weight, as the table gives it.

| Card | Weight |
|---|---|
| where it starts | 995 |
| a folder passed in full | 990 |
| a title of the [P.B] ladder | 960 |
| the first of a level | 950, or 890 when that chart was passed on another mix before |
| a title of another ladder | 900 |
| the second or the third of a folder | 870 at the player's hardest level of that type, else 690 and the level |
| a level of PUMBILITY | 860 |
| a folder further on | 760 and the percent of its tier |
| other titles | 780 when one says BREAKER, MASTER or EXPERT, else 600 |
| a whole level | 560, and 100 for each level gained |
| passed after a fail | 500, and up to 180 more: 12 for each play it took, 1 for each day since the first, and the chart's level |
| the card of a quiet session (see BUILTON-004) | 495 for the folder, 494 for the chart |
| past the Phoenix best | 450, and 6 for each, up to twelve |
| a better grade | 430, and 8 for each folder, up to nine |
| a title in the making | 420, 60 for its whole share when moved, and 40 for its whole share when reached |
| better scores | 410, and 9 for each, up to twelve |
| still open | 402, and a tenth for each play it took |
| Weekly Charts | 895 with a first place, 770 with a second or a third, else 640 |
| Hardmode | 893 when a rung of its ladder was reached, else 620 |
| Daily Step | 860 when first of several, else 560 |

#### Scenario: a title before a chart that took nine tries
- **GIVEN** PlayerTwo's session completed [S] EXPERT LV.2 and passed an S23 on the 9th play, 40 days after the first
- **WHEN** it is shown
- **THEN** the title stands first and large, and the S23 after it

#### Scenario: one better score
- **GIVEN** PlayerTwo's session holds one Upscore on a chart whose first pass was their only other play of it, and no pass
- **WHEN** it is shown
- **THEN** that chart's own way up stands first and large (see BUILTON-004)

#### Scenario: Weekly Charts under a title
- **GIVEN** PlayerTwo's session completed [D] ADVANCED LV.10, has first places on 4 of 5 Weekly Charts, and brought three D24 passes
- **WHEN** it is shown
- **THEN** the title stands first, the Weekly Charts second, and the D24s after them

### Requirement: BUILTON-003 A few of a kind, and one card for the rest
Of the kinds in the table no more cards MUST stand than it says, the heaviest of the kind; the others of that kind
MUST share one card that counts them, unless only one is left, which keeps its own. All titles that stand on no
ladder, all folders with a better grade, all plays past the Phoenix best and all better scores MUST share one card for
each of these. The card of the titles MUST name the rarest first (see TITLE-018), and the card of the scores the one
that gained the most.

| Kind | Cards of their own | The card for the rest | Its weight |
|---|---|---|---|
| passed after a fail | 3 | "{n} more passed after a fail" | 498 |
| a folder further on | 3 | "{n} more folders moved up" | 759 |
| still open | 2 | "{n} more are still open" | 401 |
| the second or the third of a folder | 2 | none | - |

#### Scenario: a large import
- **GIVEN** PlayerThree's session passed 13 charts that earlier sessions had failed
- **WHEN** it is shown
- **THEN** three of them have a card, and one card says "10 more passed after a fail"

### Requirement: BUILTON-004 A quiet session has a card too
When a session that isn't the first holds a new pass and no other card with a past stands but Weekly Charts, Hardmode
or a chart still open, one MUST show the folder of its hardest new pass filling up, session by session, with how many
of its charts are passed. When it holds a better score and still no card with a past stands, one MUST show how the
chart that gained the most got from its first pass to this score, with the next letter grade ahead; as the only better
score, it MUST NOT have a second card.

#### Scenario: one new pass
- **GIVEN** PlayerFour's session holds one play, their 29th S20 passed of 131, and nothing else moved
- **WHEN** it is shown
- **THEN** a card says "1 more Single 20" and "29 of 131", with a step for each session that passed an S20

#### Scenario: one better score
- **GIVEN** PlayerFour's session holds one play that took their S18 from 963,610 to 964,100
- **WHEN** it is shown
- **THEN** a card says "+490" and "now 964,100", and how far S is

### Requirement: BUILTON-005 A title says what it took
The card of a completed title MUST say how many days it came after the rung below it, how many sessions added to it
since, what the next rung is, how much of it is done and how much is missing. With no rung below it completed in an
earlier session, it MUST say from which rung up they were completed in this one, or that it is the ladder's first.
Several rungs of one ladder MUST be one card, the highest's. Where a rung was never recorded as completed, the session
whose pool reached its requirement MUST count as its session. On Phoenix, where a rating is recorded only while a
title is in the making, the card MUST NOT say how many sessions added to it, and MUST speak of the next rung only when
the session recorded how much of that one is done.

#### Scenario: 54 days
- **GIVEN** PlayerFive completed [D] ADVANCED LV.9 on 2 October, and 20 sessions have raised their Doubles PUMBILITY since
- **WHEN** the session of 25 November that completed LV.10 is shown
- **THEN** its card says "54 days", "after LV.9" and "20 sessions added to it since 2 Oct."

#### Scenario: a Phoenix title
- **GIVEN** PlayerFive completed Advanced Lv. 7 on 12 July and Advanced Lv. 8 on 28 July, on Phoenix
- **WHEN** the session of 28 July is shown
- **THEN** its card says "16 days" and "after Lv. 7"
- **AND** it does not say how far Advanced Lv. 9 is

#### Scenario: a whole ladder in one import
- **GIVEN** PlayerFive's second session completed [S] INTERMEDIATE LV.3 to LV.10
- **WHEN** it is shown
- **THEN** one card says LV.10, "8" and "rungs in one session"

### Requirement: BUILTON-006 A title in the making stands only when it moved
A ladder the session moved without completing a rung MUST have a card when its rating rose by at least one point, and
MUST NOT have one otherwise. The [P.B] ladder MUST have none, since PUMBILITY stands among the numbers (see
SESSION-027), and neither MUST a ladder of a type without a street of its own (see SESSION-028).

#### Scenario: a hair
- **GIVEN** PlayerSix's session raised their Singles PUMBILITY from 14,820.31 to 14,820.74
- **WHEN** it is shown
- **THEN** there is no card for that ladder

#### Scenario: two Singles in a Doubles player's history
- **GIVEN** PlayerSix has passed 137 Doubles and 2 Singles, and tonight's second Single raised their Singles PUMBILITY by 340
- **WHEN** the session is shown
- **THEN** there is no card for a Singles title in the making

### Requirement: BUILTON-007 How days are counted
The time between two plays MUST be counted in whole days of 24 hours, with "Same day" for none on one date and "Next
day" for none over a midnight. A first of a level that is older than the first of the level below MUST say no time.
The time between two titles MUST be counted from date to date, each title on the last evening of its session, an
evening ending when six hours pass without a play.

#### Scenario: after midnight
- **GIVEN** PlayerSeven first tried an S22 at 23:40 and passed it at 00:20
- **WHEN** the session is shown
- **THEN** its card says "Next day" and "after the first try"

#### Scenario: an old pass that a check found
- **GIVEN** PlayerSeven's first D16 is of September, and a Score check brings their first D20, a pass of January
- **WHEN** the session is shown
- **THEN** the card of the D20 counts no days

### Requirement: BUILTON-008 A folder is told by how much of it is passed today
A folder's card MUST say how many of its charts were passed by the end of the session, of how many the folder has when
the page is read, how many of them the session added and when the first was passed. The tier its card names MUST count
as reached in that session, on the card and in the folder's story, also where the folder has grown since: its line
stands no higher than what is passed, and the story says how many more reach the one after it. A grade a folder holds
MUST be told as FOLDER-004 has it, with the part of the folder it holds across.

#### Scenario: a tier
- **GIVEN** PlayerEight's session passed 8 D20s on top of 49, and the D20 folder has 142 charts
- **WHEN** it is shown
- **THEN** a card says "D20 is 40% passed", "57 of 142" and "8 more on top of 49."

#### Scenario: a folder that grew
- **GIVEN** PlayerEight's session took S18 to 20% with 42 of its charts passed, and the folder holds 214 charts since a patch
- **WHEN** they open the card's story
- **THEN** it says "42 of 214 passed." and "44 more for 40%."

### Requirement: BUILTON-009 The sentence beside the headline
Under the headline the page MUST say, in at most two sentences, how the session's new passes compare and then the
heaviest of its cards, as the table says, the first two rows that apply. It MUST NOT name a chart twice, and several
titles MUST be one sentence with their number. While what the session moved is being worked out it MUST say that
instead (see SESSION-008).

| When | It says |
|---|---|
| it's the first session on the mix | "This is where it starts." |
| no earlier session has more new passes, or one or two have more and none has as many, and there are at least four earlier ones | "The most of any session so far.", "No session so far has more." when one has as many, or "The 2nd most of any session so far." |
| for each card, the heaviest first | what it stands for, such as "[D] ADVANCED LV.10 is complete, 54 days after LV.9." |
| no card has a sentence | the chart it got furthest on, or the hardest it passed or played again, and the arrows it added |

#### Scenario: a big night
- **GIVEN** PlayerNine's session has the most new passes of their 40, completed [D] ADVANCED LV.10 54 days after LV.9, and brought a third D24
- **WHEN** it is shown
- **THEN** it says "The most of any session so far. [D] ADVANCED LV.10 is complete, 54 days after LV.9."

#### Scenario: an evening of breaks
- **GIVEN** PlayerNine's session holds five plays, all broken, one of them the furthest they ever got on an S25
- **WHEN** it is shown
- **THEN** it says how far they got on it, and how far they had got before

### Requirement: BUILTON-010 A few cards first
Where the page is narrower than 700 pixels four cards MUST show at first, and six where it is wider, with "Show {n}
more" when there are more. A press on it MUST show them all and MUST take the reader to the first new one.

#### Scenario: nine cards on a phone
- **GIVEN** PlayerTen's session has nine cards
- **WHEN** they open it on a phone
- **THEN** four show, and "Show 5 more"

### Requirement: BUILTON-011 A session's card in the list says its two biggest things
Each card under "Every session" (see SESSION-022) MUST say in a few words the two heaviest things its session moved
that have a sentence (see BUILTON-009), Hardmode among them, with what it added to PUMBILITY second unless a PUMBILITY
level or title is among them. Charts still open, several weekly charts without a first place, and a Daily Step it was
not first of several on MUST be passed over. A session with none of it MUST be told by the chart it got furthest on,
or the hardest it passed or played again.

#### Scenario: a title and a gain
- **GIVEN** PlayerEleven's session completed [D] ADVANCED LV.10 and raised PUMBILITY by 22.4
- **WHEN** its card is shown
- **THEN** it says "[D] ADVANCED LV.10, PUMBILITY +22"

### Requirement: BUILTON-012 A press opens the story behind it
Each card, each tower and each of the numbers beside the headline MUST open its story, over the page on a screen
narrower than 700 pixels and beside it on a wider one. Back, Escape and its × MUST close it and leave the reader on
what they had pressed. A story MUST be told as of the session shown.

#### Scenario: on a phone
- **GIVEN** PlayerTwelve pressed the card of [D] ADVANCED LV.10 on their phone
- **WHEN** they press Back
- **THEN** the story closes, and the page stands where it was, on that card

#### Scenario: an older session
- **GIVEN** PlayerTwelve is looking at a session of October, when 21 of their D24s were passed, and has 40 now
- **WHEN** they press the D24 tower
- **THEN** its story tells of 21

### Requirement: BUILTON-013 What each card's story holds
A card's story MUST hold what the table says, each chart in it opening as SESSION-018 says. In every story a score
MUST wear its color (see SESSION-016), and neither it nor a play's judgments MUST open anything.

| Card | Its story |
|---|---|
| a title | its way up; its pool, where it has one, how many hold the title (see TITLE-018), the other titles completed with it; how long each rung took; the sessions that built it |
| a title in the making | its way up; how long each rung took, the one being worked on still counting; the sessions that built it |
| other titles | each with how many hold it |
| the first of a level | that chart, and the first one of the level below |
| the second or the third of a folder, a folder further on, where it starts, a quiet session's folder | the folder's story (see BUILTON-014) |
| a better grade | each folder's grades from session to session, and that a grade can drop when the folder reaches its next part |
| passed after a fail, still open | every play of the chart: its day and time, how far it got or its score, its judgments |
| a level of PUMBILITY, a whole level | the number's story (see BUILTON-015) |
| past the Phoenix best | each play, with the Phoenix best it beat and by how much |
| better scores, a quiet session's chart | each with the score before, this one and the gain |
| a card for the rest of a kind | each of them |
| Weekly Charts, the Daily Step, Hardmode | as BUILTON-021 says |

#### Scenario: a chart that took five tries
- **GIVEN** PlayerThirteen passed an S21 on the 5th play, after two stage breaks in October and two broken runs in November
- **WHEN** they open its story
- **THEN** it lists five plays with their days, the first two saying how far into the song they got

### Requirement: BUILTON-014 A tower's story
A tower's story MUST say how many of its folder's charts are passed of how many, the first one and its day, and how
many more reach the next tier, and MUST hold the folder's bar of letter grades (see FOLDER-006), its way up, the
charts new in the session, each with which one of the folder it was, those tried in the session and still open, and
the sessions that built it. Opened from the card of a folder's second or third, it MUST show the folder's first ones
in the place of the session's new charts. A tower of several folders MUST be told as one, without the bar. A folder
nothing was passed in MUST say so and list what was tried.

#### Scenario: a folder in October
- **GIVEN** PlayerFourteen had passed 57 of the 142 D20s by the session shown, 8 of them in it
- **WHEN** they press the D20 tower
- **THEN** the story says "57 of 142 passed." and "29 more for 60%."
- **AND** lists the 8 under "New in this session"

### Requirement: BUILTON-015 A number's story
PUMBILITY's story MUST say the pool and what it was before the session, the level and what is missing to the next, its
way up since the gem it stands on, the plays that added to it with their place in the fifty, how long each gem took,
and the sessions that built it. A competitive level's MUST say what it is made of (see RATING-008), on Rise naming
Half-Doubles, and since when it is past its whole number as SESSION-027 has it, with its way up and its sessions. The
place in the world MUST say which board it was worked out against (see RATING-010) and what it was after each session,
with a board's day only where SESSION-027 gives one, and that a place can fall between two.

#### Scenario: the pool
- **GIVEN** PlayerFifteen's session raised PUMBILITY from 17,718 to 17,740 with three plays
- **WHEN** they press PUMBILITY
- **THEN** the story says 17,740, from 17,718, and lists the three with what each added

### Requirement: BUILTON-016 The sessions behind a story lead to themselves
Where a story lists the sessions that built something, it MUST list every one that added to it up to the one shown,
newest first, each with its number, its day and what it added, and MUST say how many they are. On Phoenix, which does
not record every one, it MUST say "Sessions that added to it" and no number, and a session that completed a title MUST
stand there without what it added. A press on one MUST show that session (see SESSION-004) and close the story, after
which Back leads to the session the reader came from, and "Before sessions were kept" MUST NOT be pressable.

#### Scenario: following a title back
- **GIVEN** the story of PlayerSixteen's title lists 20 sessions
- **WHEN** they press the seventh
- **THEN** the page shows that session, its towers and its cards

### Requirement: BUILTON-018 Weekly Charts
On a mix with a weekly board (see WEEKLY-001) a session that got a place on it MUST have a card that says the places,
the best first, with each chart's jacket; on how many it was first; in how many weeks in a row the player has entered
one; and how many they have entered so far, with the first places among them. Both MUST count every entry up to the
session's last week, also one that was typed by hand or whose place was never noted. The place MUST be the one the
session got when its score entered.

#### Scenario: entries from before places were noted
- **GIVEN** PlayerSeventeen entered 28 weekly charts on Phoenix before places were noted, first on none, and tonight's session got a 6th place
- **WHEN** it is shown
- **THEN** its card says "29 so far"

#### Scenario: four first places
- **GIVEN** PlayerSeventeen's session got four 1st places and a 2nd on Weekly Charts, their thirteenth week in a row with one
- **WHEN** it is shown
- **THEN** its card says "1st on 4 of 5 Weekly Charts" and "13 weeks" "in a row"

### Requirement: BUILTON-019 The Daily Step
On a mix with a Daily Step (see DAILY-001) a session that got a place on one MUST have a card that says the entry's
place, as its score gives it among those that are on the day's board today, of how many, the chart, and how many the
player has entered so far, ones typed by hand among them. Two Daily Steps in one session MUST share one card, with the
better place. For a Limbo Day (see DAILY-004) it MUST say that the lowest pass won.

#### Scenario: a rival who left
- **GIVEN** PlayerEighteen came 2nd of 2 on a finished day, and the 1st has deleted their account since
- **WHEN** the session is shown
- **THEN** its card says "1st" and "of 1"

#### Scenario: a Limbo Day
- **GIVEN** PlayerEighteen's session got 1st of 3 on a Limbo Day's S8
- **WHEN** it is shown
- **THEN** its card says "1st" and "of 3", names the chart, and says "where the lowest pass won"

### Requirement: BUILTON-020 Hardmode, for a player who has it on
On Phoenix 2 a session that raised a player's Hardmode pool MUST have a card when the player's Hardmode switch is on
(see HARDMODE-015): the next rung of the ladder the pool is climbing, how much of it is done and was before, the pool,
what the session added and its way up. A session that reached a rung MUST name that rung, and what the next one is.
With the switch off, and on every other mix, nothing on the page MUST speak of Hardmode but the offer of HARDMODE-016.

#### Scenario: climbing
- **GIVEN** PlayerNineteen has Hardmode on, and their session raised their Hardmode pool from 14,300 to 14,641
- **WHEN** it is shown
- **THEN** a card says [P.B] GOLD, "86%", "from 72%" and "14,641 rating, +341."

#### Scenario: switched off
- **GIVEN** PlayerNineteen turned Hardmode off after that session
- **WHEN** they open the session again
- **THEN** there is no such card, and no Hardmode mark on any play

### Requirement: BUILTON-021 The stories of what a session was entered in
The stories of these three MUST hold what the table says.

| Card | Its story |
|---|---|
| Weekly Charts | the charts entered week by week, first places bright; each chart of the session with its score, the place it got, and where it stands now or stood when its week ended; the twelve weeks before that have one; a link to `/WeeklyCharts` |
| Daily Step | every one so far that a session holds a play for, with its day, score and place |
| Hardmode | the pool and the player's place on PIU Scores (see BOARDS-004); a bar for each Hardmode ladder the session moved (see HARDMODE-017); the plays that added to it with their place in the fifty; the sessions that built it |

#### Scenario: a week that has ended
- **GIVEN** PlayerTwenty's session of 25 November got 1st on a weekly chart, and the week ended with them 3rd of 41
- **WHEN** they open its story in December
- **THEN** the chart says 1st, and "Ended 3rd of 41"

### Requirement: BUILTON-022 Which session a place belongs to
A place on a weekly chart MUST belong to the player's newest session that held a play of that chart when the place was
taken (see HILITE-017), and one on a Daily Step to the newest that held a play of its chart on the board's day. A
place whose score was typed onto the board and is no play of any session MUST belong to none.

#### Scenario: an entry typed by hand
- **GIVEN** PlayerTwentyOne recorded 981,000 from a weekly chart's card, and no session holds a play of that chart
- **WHEN** they open their newest session
- **THEN** it says nothing of that chart
