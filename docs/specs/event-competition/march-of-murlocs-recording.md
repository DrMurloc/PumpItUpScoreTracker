---
prefix: MOMREC
claims:
  routes: ["/MarchOfMurlocs/Record/{BoardId:guid}", "/MarchOfMurlocs/Session/{SessionId:guid}/Edit"]
---
# March of Murlocs recording - drafting, importing and publishing a session

## Purpose

A player records a March of Murlocs session on one March of Murlocs board as a draft: by hand, chart by chart, or by
importing a stretch of their recent plays. The draft saves as they go and only they can see it. Publishing puts the
session on its board and freezes it; a published session can only be deleted and recorded again, and a player may
record and publish as many sessions in a season as they like, each holding its own place (see MOM-013). Which charts a
session takes, what each pays and how a session's total is counted are the March of Murlocs spec's (see MOM-011 and
MOM-012); this spec says how a player enters them, what the page tells them, and the prompt My Sessions shows a player
under their own session. One session's breakdown, the Planner and the season page's own Record buttons (see MOM-020)
have their own specs.

## Requirements

### Requirement: MOMREC-001 A session is its recorder's alone
`/MarchOfMurlocs/Session/{SessionId}/Edit` MUST show a draft or a session only to the signed-in player who recorded
it. A signed-out visitor, another player, and an address naming no session MUST all be shown the same
notice, "That session is not yours, or no longer exists.", and nothing about the session. Another player MUST NOT be
able to read, change, publish or delete a player's draft or session.

#### Scenario: someone else's draft
- **GIVEN** PlayerOne has a draft on the Phoenix 2 Doubles board
- **WHEN** PlayerTwo opens that draft's address
- **THEN** the page says "That session is not yours, or no longer exists."
- **AND** none of PlayerOne's charts are shown

### Requirement: MOMREC-002 A Record link opens or resumes the one draft on a board
`/MarchOfMurlocs/Record/{BoardId}` MUST open the signed-in player's draft on that board, making a new empty draft
when they have none, and MUST then replace its own address with the draft's
`/MarchOfMurlocs/Session/{SessionId}/Edit`, so a reload stays on the same draft. A Record link MUST
resume the player's newest draft on that board rather than open another; a published session MUST NOT count as a
draft, so after publishing, a Record link opens a new one. The link MUST open a draft on any board that still exists, whether or not its season
is live; on a board that is gone, and for a signed-out visitor, it MUST show the notice of MOMREC-001.

#### Scenario: coming back to a half-entered session
- **GIVEN** PlayerOne entered 12 charts into a draft on the Phoenix Doubles board and closed the tab
- **WHEN** they follow "Record a session" for that board again
- **THEN** the page shows the same draft with its 12 charts

#### Scenario: a second session in a season
- **GIVEN** PlayerOne has published a session on the Phoenix 2 Doubles board and has no draft there
- **WHEN** they follow a Record link for that board
- **THEN** a new, empty draft opens
- **AND** the published session stays on the board

### Requirement: MOMREC-003 The draft's header, and the bar its song time fills
A draft MUST open with the board's mix, "March of Murlocs" linking to `/MarchOfMurlocs`, the season's name and the
board's chart type, the chip "Draft · only you can see this", the title "Record your session" and the line "Add every
chart in order. Nothing reaches the board until you publish; the draft saves as you go." Under them a bar MUST show
the session's song time against the board's window as h:mm:ss, the chart count, and either "{time} open" or, once the
song time has reached the window, "Window full" with the note "Nothing more can start."; until then the note MUST read
"A chart may start until the bar is full; the last one may run over and counts in full." The bar MUST fill with the
song time before the last chart and mark the last chart's share separately, never past the bar's end.

#### Scenario: a full window
- **GIVEN** PlayerOne's Phoenix Doubles draft holds 1:46:10 of songs and the window is 1:45:00
- **WHEN** they open the draft
- **THEN** the bar reads "1:46:10", "of 1:45:00" and "Window full"
- **AND** the note reads "Nothing more can start."

### Requirement: MOMREC-004 Entering a chart by hand
The entry row MUST offer the chart picker, a "Score" field and a "Result" list, and an "Add" button that works once a
chart is picked. The picker MUST offer the charts of the board's mix and chart type only, searched as every chart
picker is (see SEARCH-006). "Result" MUST list "Broken" first, then every plate by name; it MUST start on "Broken" and
keep the last choice from one chart to the next. Enter in the "Score" field MUST add the chart as "Result" says, and
Shift+Enter MUST add it as broken whatever "Result" says. A score outside 0 to 1,000,000 MUST be refused with "A score
is a number from 0 to 1,000,000." and the field kept as typed. Once a chart is added, the chart and score MUST clear.

#### Scenario: Shift+Enter
- **GIVEN** PlayerOne has picked Gargoyle D23 with "Result" on Superb Game
- **WHEN** they type 912000 in "Score" and press Shift+Enter
- **THEN** Gargoyle D23 enters the draft at 912,000 as a broken score
- **AND** the picker and the score field are empty again

### Requirement: MOMREC-005 What the page says about each chart entered
Entering a chart MUST end in one of the outcomes below and say so, the session taking or refusing charts as MOM-012
says. While the picked chart is already in the session, the entry row MUST say "Already in this session at {score}. A
higher score replaces it; a lower one is discarded." and nothing more. A chart whose earlier play was replaced MUST wear
"replaced {earlier score}" on its row until the page is left or reloaded.

| What happened | The page says |
|---|---|
| the chart is new to the session | nothing more; its row appears |
| the chart was in it, and the new score is higher | "That beats your earlier play of this chart, which is replaced." |
| the chart was in it, and the new score is no higher | "Your earlier play of this chart scores higher, so it stays." |
| the window is full and the chart is not in the session | "That chart cannot be added — the session is already full." |
| the chart is of the other chart type, not on the board's mix, or pays nothing on this board even at a perfect score | "That chart is worth nothing on this board, so it cannot be added." |

#### Scenario: a better repeat
- **GIVEN** PlayerOne's draft holds Gargoyle D23 at 948,000
- **WHEN** they enter Gargoyle D23 at 961,000
- **THEN** the page says "That beats your earlier play of this chart, which is replaced."
- **AND** Gargoyle D23's row wears "replaced 948,000"

### Requirement: MOMREC-006 The session's rows
"Your session" MUST show the session's points and chart count, then one row per chart in the order entered: its
position, its difficulty, its jacket, its song, its score with grade and plate, its song's length as m:ss and its
points as "{n} pts". The last chart MUST wear "closing chart" when the session's song time is past the window. An empty
session MUST say "No charts yet.". In a draft each row MUST carry a remove button that takes that one chart out.

#### Scenario: the chart that ran over
- **GIVEN** PlayerOne's draft holds 31 charts whose songs add up to 1:47:02, against a 1:45:00 window
- **WHEN** they open the draft
- **THEN** the 31st row wears "closing chart"
- **AND** no other row does

### Requirement: MOMREC-007 A video link
A draft MUST offer "Video link (optional)", saved once typing pauses. A full address MUST be kept as the session's
video, an empty field MUST clear it, and anything else MUST be refused with a warning that begins "The video link needs
to be a full address", leaving the link already saved in place.

#### Scenario: a typo
- **GIVEN** PlayerOne's draft already carries a video link
- **WHEN** they change the field to "example.com/abc", which names no scheme
- **THEN** the page warns that the video link needs to be a full address
- **AND** the draft keeps its earlier link

### Requirement: MOMREC-008 Import recent plays reads the player's own plays of the last seven days
"Import recent plays" MUST open a dialog over the plays PIU Scores holds for the draft's player on the board's mix,
read as the table says, whatever way each play arrived. The dialog MUST NOT start an official import; with no plays to
show it MUST say "No recent plays to import. Run Import Scores first, then come back.", and the entry row MUST carry
"Missing tonight? Run Import Scores first." linking to Import Scores.

| The player's plays | In the dialog |
|---|---|
| played within the 7 days before the dialog opens | read, at most the 300 most recent, the oldest dropped |
| played earlier | not read |
| of a chart the mix's catalog does not hold | dropped |
| a stage break (see HISTORY-007) | shown dimmed, marked "Stage break", never added |
| of the board's other chart type | shown dimmed, marked "Singles" or "Doubles", never added |
| any other | shown with its score, grade and plate |

#### Scenario: no plays this week
- **GIVEN** PlayerOne's last Phoenix 2 play was nine days ago
- **WHEN** they open "Import recent plays" on their Phoenix 2 Doubles draft
- **THEN** the dialog says "No recent plays to import. Run Import Scores first, then come back."

### Requirement: MOMREC-009 The plays split into blocks at breaks over fifteen minutes
The dialog MUST list the plays oldest first, split into blocks wherever more than 15 minutes pass between one song's end
and the next play's start, the gap printed between blocks as "{m:ss} gap". Each block MUST show its first play's start
and last song's end, "{n} plays", its song time, its rest, "mixed" when it holds both chart types, and "selected"
when it lies inside the selection. The dialog MUST open with the block holding the most charts of the board's chart
type whose song time, measured on the block alone, does not run out before its last chart, the later block winning a
tie, and the last block when none qualifies. Choosing a play MUST move the nearer end of the selection to it, the start
winning when both are as near.

#### Scenario: the night's real block
- **GIVEN** PlayerOne's plays this week hold a block of 4 Doubles plays on Monday and a block of 30 on Wednesday
- **WHEN** they open "Import recent plays" on their Phoenix 2 Doubles draft
- **THEN** the Wednesday block is selected

### Requirement: MOMREC-010 The checks under a selection
Under the selection the dialog MUST run the checks below, leaving out stage breaks and the other chart type, and its
foot MUST show the selection's chart count and points - each chart of the board's type counted once, the charts the
draft already holds included, and priced at a grade multiplier of 1 (see MOM-011), not at the scores played - and "Add
{n} charts", which MUST be refused while the song time runs out before the last chart or the selection holds no chart
of the board's type. The song time MUST count each chart once and add the draft's own song time, leaving out the
charts the draft already holds.

| Check | Passes | Otherwise |
|---|---|---|
| song time, with the draft's own songs | "{time} of songs — fits." or, when only the last chart runs over, "fits; only the last chart runs over." | "over {window} before the last chart. Trim an end." and adding is refused |
| first play to last song's end | "inside the window.", which it also reads whenever the song time check refuses | "longer than the window. Your longest break inside it was {m:ss}, before {song} at {time}." as a warning only |
| stage breaks in the selection | nothing | "{n} stage breaks skipped: {songs}." |
| plays of the other chart type | nothing | "{n} plays of the other chart type skipped." |
| a chart played more than once | nothing | "{n} repeat plays — only your best on each chart is added." |

#### Scenario: two blocks stitched together
- **GIVEN** PlayerOne selects two blocks of Doubles plays with 52:30 of songs, first play to last song's end 2:10:00, the longest break 41:15 before Gargoyle
- **WHEN** the checks run
- **THEN** the song time check passes
- **AND** the dialog warns "longer than the window. Your longest break inside it was 41:15, before Gargoyle at" the time Gargoyle started

### Requirement: MOMREC-011 Adding the selection
"Add {n} charts" MUST read the player's plays again and enter each one played from the selection's first play to its
last, oldest first, as the table says; the draft MUST be saved only when a chart was added or replaced. The page MUST
then say "{n} added", counting replacements too, followed by " · {n} replaced a better play", " · {n} kept" and
" · {n} skipped" for each that is not zero. An imported entry MUST keep the time it was played.

| A play in the selection | What happens |
|---|---|
| a stage break, of the other chart type, or with no score | skipped |
| its chart cannot be taken (see MOM-012) | skipped |
| its chart is new to the session | added at its score, broken or not, with its plate, or Rough Game when the play has none |
| its chart is in the session at a lower score | replaces it, and the row wears "replaced {earlier score}" |
| its chart is in the session and the play scores no higher | the session keeps its earlier play |

#### Scenario: a repeat in the night
- **GIVEN** PlayerOne's selection holds Slam D24 at 955,000 and, later, Slam D24 at 971,000, and a stage break on Arcana Force
- **WHEN** they choose "Add 1 charts" on an empty draft
- **THEN** Slam D24 enters once, at 971,000
- **AND** the page says "2 added · 1 replaced a better play · 1 skipped"

### Requirement: MOMREC-012 Publishing puts the session on its board
"Publish" MUST be refused while the draft holds no chart. It MUST first ask "Publish this session?", saying "Goes on the
{mix} {chart type} board now, recorded as played now.", "Cannot be edited afterwards — delete and record again
instead." and "Public on the board even if your profile is private.", with "Publish" and "Back". Publishing MUST stamp
the session with the moment it was published, put it on its board (see MOM-013) and leave the stamp alone if it is
published again.

#### Scenario: publishing a night
- **GIVEN** PlayerOne's Phoenix 2 Doubles draft holds 30 charts worth 412,340 points
- **WHEN** they choose "Publish" and confirm
- **THEN** the session is on the Phoenix 2 Doubles board at 412,340 points, recorded at that moment

### Requirement: MOMREC-013 A published session is frozen
A published session's page MUST replace the entry row, the budget bar, the remove buttons, the video field and the
footer with the chip "on the board", the title "On the board.", "Published.", its points and chart count, "Frozen: to
change it, delete and record again.", and "Download image" (opening the session's breakdown with its image dialog
open), "Breakdown" and "Season". No chart, score or video of a published session MUST change.

#### Scenario: an attempt to edit
- **GIVEN** PlayerOne published a session of 30 charts
- **WHEN** they open its `/Edit` address
- **THEN** the page shows "On the board." and the 30 charts, with no way to add or remove one

### Requirement: MOMREC-014 Discarding a draft, and taking a session off its board
A draft MUST offer "Discard draft", which asks "Discard this draft?" with "Everything you have entered goes with it.
Nothing was on the board yet."; a published session MUST offer "Delete this session", which asks "Take this session off
the board?" with "It comes off the {mix} {chart type} board and everyone below it moves up one.", its points and chart
count, and "Record it again from the season page. This cannot be undone.". Confirming either - "Discard" or "Delete" -
MUST delete the session and every chart in it and open `/MarchOfMurlocs`; "Back" MUST leave it as it was.

#### Scenario: fixing a typo after publishing
- **GIVEN** PlayerOne's published Phoenix Doubles session is 2nd on its board
- **WHEN** they choose "Delete this session" and confirm
- **THEN** the session is gone from the board and the session ranked 3rd is now 2nd
- **AND** the page shows `/MarchOfMurlocs`

### Requirement: MOMREC-015 The March of Murlocs prompt on My Sessions
On their own Sessions page (see SESSION-021), a signed-in player MUST be shown the March of Murlocs prompt under the
session shown in full, worked out from the boards of the live season (see MOM-014) on that session's mix and from the
session's first to last play, as the table says; with no live season, or no board on the session's mix, the page MUST
show no prompt.

| The session | The prompt |
|---|---|
| a published session of theirs on one of those boards holds a chart imported with a play time inside it | the "March of Murlocs session" chip alone: its place on its board (see MOM-013) as "{place} on {chart type}" and "{n} points", linking to its breakdown (see MOMBRK-001) |
| any other | the link "Record as a March of Murlocs session" (see MOMREC-017), and, when the session holds a stretch that would make a session (see MOMREC-016), the "This looks like a March of Murlocs session." callout as well |

#### Scenario: a session already recorded
- **GIVEN** PlayerOne imported a Phoenix 2 night and published it as the 3rd of 12 sessions on the Phoenix 2 Doubles board, at 398,150 points
- **WHEN** they open that session on their Sessions page
- **THEN** the prompt reads "March of Murlocs session" and "3rd on Doubles · 398,150 points"
- **AND** no callout is shown

#### Scenario: a night not yet recorded
- **GIVEN** PlayerTwo's Phoenix 2 session holds a stretch that would make a session, and no published session of theirs holds a play from it
- **WHEN** they open that session on their Sessions page
- **THEN** the callout "This looks like a March of Murlocs session." is shown
- **AND** the link "Record as a March of Murlocs session" is shown too

### Requirement: MOMREC-016 The callout finds a session-shaped stretch
The callout MUST appear when, among the session's plays - at most its 300 most recent - some stretch of plays of one
chart type, stage breaks left out, each starting no later than the board's window after the stretch's first play,
leaves less than 50 minutes of the window unfilled by their songs, plays of the other type counting as rest. The fullest
such stretch MUST be the one shown, Doubles winning a tie. The callout MUST show the chart type, the stretch's first
play and last song's end, its "Charts", its song time "of songs", its rest as "rest in 1:45", and its stage breaks when
it holds any, with "Record it", which opens a Record link (see MOMREC-002) for the board of that chart type.

#### Scenario: a Doubles night
- **GIVEN** PlayerOne's Phoenix 2 session holds 31 Doubles plays filling 61:30 of songs inside the 1 hour 45 minute window, and 2 stage breaks among them
- **WHEN** they open it on their Sessions page
- **THEN** the callout shows Doubles, 31 "Charts", "1:01:30" "of songs" and "43:30" "rest in 1:45"
- **AND** it shows 2 "stage breaks"

### Requirement: MOMREC-017 The quiet link's board
The "Record as a March of Murlocs session" link MUST open a Record link (see MOMREC-002) for the live season's board on
the session's mix of the chart type a callout would have named, else its Doubles board, else its only board.

#### Scenario: a restful night
- **GIVEN** PlayerOne's Phoenix session holds 8 Singles plays across three hours
- **WHEN** they open it on their Sessions page
- **THEN** the link "Record as a March of Murlocs session" opens a draft on the live season's Phoenix Doubles board
