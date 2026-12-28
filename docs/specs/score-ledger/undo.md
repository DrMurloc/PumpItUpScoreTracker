---
prefix: UNDO
claims:
  routes: [/Account/Data/Undo]
  events: [ScoreSessionUndoneEvent]
---
# Undo - what a session is, and taking one import or play session back

## Purpose

Every way scores reach PIU Scores on a Phoenix-scored mix - an official import, a sitting from a partner tool, a burst
of typed scores, a spreadsheet upload - is kept as a stored session: a row saying when the scores arrived, by the
server's clock, which the plays' own dates cannot say. A player's Sessions page (see SESSION-024) and the sessions API
(see SCOREAPI-008) join a mix's stored sessions back together on an eight-hour rule, so five imports in one evening
read as one session. Undo, on Your Data (see DELDATA-001), works one stored session at a time: a signed-in player
picks one, sees what it will do, and confirms; PIU Scores removes that session's plays and rebuilds every chart it
touched from the plays that remain, so a wrong-card import goes and everything else stays. Deleting a whole mix's
scores is Your Data's Delete (see BEST-013), not Undo. What a record is and which way in may lower one is BEST-002 and
BEST-003.

## Requirements

### Requirement: UNDO-001 Each way scores arrive opens a stored session
Apart from the plays UNDO-003 names, every play PIU Scores keeps on a Phoenix-scored mix MUST belong to one stored
session of one player on one mix, opened as the table says, and the stored session MUST record, by the server's
clock, when it began and its latest activity - its start at first, moved on each time its scores are announced and,
for a sitting, each time its plays arrive.

| Way in | Its stored session |
|---|---|
| An official import - Import, Import and check or the deep scan, from the page or the v1 import API | one per run, opened when the run starts, naming the game tag and card the run reads |
| A sitting through `POST api/v2/players/me/plays` | one per sitting (see PLAYAPI-016) |
| The Record Score form and `POST api/phoenixScores` | one shared by both, opened by the first submission and kept as UNDO-002 says |
| The spreadsheet upload, in Import options or on Rise's Import Scores page | one, opened by the first row saved and kept as UNDO-002 says |

#### Scenario: an import run names its card
- **GIVEN** PlayerOne's card shows the game tag PLAYERONE
- **WHEN** PlayerOne runs Import on Phoenix 2
- **THEN** a stored session for Phoenix 2 opens when the run starts, naming PLAYERONE and the card

### Requirement: UNDO-002 Typed scores share a stored session until eight hours pass without one
For the Record Score form, `POST api/phoenixScores` and the spreadsheet upload, a submission MUST join the player's
open stored session for that mix and that way in, and MUST open a new one when there is none, when more than eight
hours have passed since the last submission, or when the server has restarted since. Typed scores and uploaded rows
MUST NOT share a stored session with each other. Every submission MUST keep the session open, including one that
changes no record and a walk-off (see BEST-006), which can open a stored session that holds no play; a submission on
a legacy mix MUST open none.

#### Scenario: two uploads in one evening
- **GIVEN** PlayerTwo uploaded a spreadsheet on Phoenix at 19:00 UTC
- **WHEN** they upload another on Phoenix at 22:00 UTC the same day
- **THEN** both uploads' scores are in one stored session

#### Scenario: the next morning
- **GIVEN** PlayerTwo's last typed score on Phoenix was at 22:00 UTC
- **WHEN** they type another at 07:00 UTC the next day
- **THEN** it opens a new stored session

### Requirement: UNDO-003 Older plays and legacy mixes have no stored session
A play recorded before stored sessions were kept, and every score on a legacy mix, MUST belong to no stored
session; on reads such plays MUST be grouped by mix and calendar day of their play date, and MUST NOT appear on Undo.

#### Scenario: a legacy upload
- **GIVEN** PlayerThree uploads XX letter grades
- **WHEN** they open `/Account/Data/Undo`
- **THEN** no session for that upload is listed

### Requirement: UNDO-004 A session is a mix's stored sessions until eight hours pass without one
Every read that shows a player's sessions - the Sessions page (see SESSION-024) and
`GET api/v2/players/{playerId}/sessions` (see SCOREAPI-008) - MUST fold that player's stored sessions into sessions,
one mix at a time and whatever way their scores arrived: taken in the order they began, a stored session MUST join the
session before it when it began no more than eight hours after that session's latest recorded activity, an overlap
included, and MUST start a new session otherwise. The fold MUST go by when the scores arrived, never by the plays' own
dates. A stored session with no recorded arrival time and a calendar-day group of older plays (see UNDO-003) MUST each
stand alone. A session MUST span its first to its last play by the plays' own dates, and the fold MUST store nothing.

#### Scenario: five imports in an hour
- **GIVEN** PlayerFour ran five Phoenix 2 imports between 20:00 and 21:00 UTC
- **WHEN** their Sessions page is read
- **THEN** the five imports are one session

#### Scenario: an import and a sitting on the same night
- **GIVEN** PlayerFour's partner tool closed a Phoenix 2 sitting at 18:00 UTC
- **WHEN** they run a Phoenix 2 import at 21:00 UTC
- **THEN** the sitting and the import read as one session

#### Scenario: an old play inside an import
- **GIVEN** PlayerFour's 21:00 UTC import brings a play dated three weeks earlier
- **WHEN** their Sessions page is read
- **THEN** the import joins no session from three weeks earlier

#### Scenario: a different mix
- **GIVEN** PlayerFour imported Phoenix at 20:00 UTC
- **WHEN** they import Phoenix 2 at 20:30 UTC
- **THEN** the two imports are two sessions

### Requirement: UNDO-005 Undo an import lists every stored session, one at a time
`/Account/Data/Undo` MUST open Undo an import, a setting inside Your data (see ACCOUNT-025), saying "Takes back only
the scores one import or play session added, and puts back what you had before it. The others aren't touched, newer
ones included, and you can undo them in any order." It MUST list each of the signed-in player's stored sessions on its
own row under "Every import and play session", every mix together, newest first by when it began, unfolded (see
UNDO-004), six at first and the rest behind "Show {n} more". A row MUST show its kind, the game tag the import read,
with the card's id shown when the row is pointed at, the date and time it began, the mix, "{0} new, {1} improved", and
"{0} scores", the number of new and improved charts the session was announced with. Pressing a row MUST pick it (see
UNDO-008). Below the list the page MUST say "Scores from before PIU Scores kept imports apart can't be undone: only
the day they were played is known. You can still delete them.", "delete them" opening `/Account/Data/Delete`.

| Stored session | Kind shown |
|---|---|
| An official import | PIUGAME |
| A spreadsheet upload | CSV Upload |
| Typed scores, `POST api/phoenixScores` and a sitting | Manual entry |

#### Scenario: an import from the wrong card
- **GIVEN** PlayerFive's newest stored session is a Phoenix 2 import that read the game tag NOTMINE
- **WHEN** they open `/Account/Data/Undo`
- **THEN** the first row shows PIUGAME, NOTMINE and Phoenix 2

### Requirement: UNDO-006 With nothing to undo the page says so
A player with no stored session MUST see "Nothing to undo yet" and "From now on, every import and play session shows
up here and you can undo any of them. Scores you already had can still be deleted." with a "Go to Delete" button that
opens `/Account/Data/Delete` (see DELDATA-001).

#### Scenario: a player with only older scores
- **GIVEN** PlayerSix's scores all predate stored sessions
- **WHEN** they open `/Account/Data/Undo`
- **THEN** the page reads "Nothing to undo yet"
- **AND** the page offers "Go to Delete"

### Requirement: UNDO-007 Only the player's own session, and only from 2026-08-01, can be undone
A stored session MUST be undone only for the player it belongs to and only when it began at or after 05:00 UTC on
2026-08-01; a row that began earlier MUST read "Too old to undo" and MUST NOT be pickable. An undo asked for any other
session, or one that does not exist, MUST change nothing and say "That session can't be undone. It's gone from the
list, so it was probably undone somewhere else.", and what another player's session would give back MUST never be
shown. A visitor who is not signed in MUST be sent to `/Login`.

#### Scenario: a session already undone elsewhere
- **GIVEN** PlayerSeven has Undo an import open in two tabs and undoes a session in the first
- **WHEN** they confirm the same session's undo in the second tab
- **THEN** the second tab says "That session can't be undone. It's gone from the list, so it was probably undone somewhere else."
- **AND** no record changes

### Requirement: UNDO-008 The window says what the undo will do to each score before it does it
Picking a session MUST show, in the window "Your scores, once it's undone", how many scores go back, go away and stay,
and the charts themselves, each with its score now and what is left of it, as the table says, worked out by the undo's
own rule (see UNDO-010), so that what the window shows is what the undo does. Five charts MUST show at first, four on a
phone, those that go back before those that go away, and "Show all {n}" the rest. A chart the undo leaves as it is
without a later play having beaten the session's MUST NOT be listed, nor one whose record would change in nothing but
its date or its source; one whose plate alone would change MUST be. Under the window the page MUST ask, naming the kind,
the game tag, when the session began and its mix, and saying "Scores you've added since this import stay exactly as they
are.", "Only scores go back. Your avatar, your game tag and the ways you sign in stay as they are." and "Your PUMBILITY
and titles are worked out again, and what this session earned goes with it.", with "Undo this import" and "Cancel".
While an undo runs it MUST NOT be possible to start another.

| In the window | The charts | A chart's line |
|---|---|---|
| "{n} go back" | whose record on the session's mix the undo would set to another play | its score now, or "No score" where it has no record, then the grade and score it goes back to |
| "{n} go away" | the undo would leave without a record on that mix | its score now, then "No score" |
| "{n} stay, beaten since" | the session gave a record that a later play has beaten | its score, and "stays" |

#### Scenario: a first import
- **GIVEN** PlayerEight's Phoenix 2 import brought their records on three charts, one of which they had a lower Phoenix 2 score on before
- **WHEN** they pick that import
- **THEN** the window reads "1 goes back" and "2 go away"
- **AND** the first chart's line ends in the score they had before

#### Scenario: beaten since
- **GIVEN** PlayerEight's record on a D23 rose to 950,000 in session A and to 985,000 in a later session B
- **WHEN** they pick session A
- **THEN** the D23 is listed as staying, at 985,000

### Requirement: UNDO-009 Undoing an official import warns that importing brings it back
For an official import the question MUST also say "Importing again will bring these scores straight back." with "Also
forget my saved PIUGAME password", ticked each time an import is picked; when the undo succeeds with it ticked, every
PIUGAME password the player saved MUST be forgotten (see IMPORT-017). For any other kind the question MUST show
neither.

#### Scenario: undo and forget
- **GIVEN** PlayerNine saved their PIUGAME password and imported from the wrong card
- **WHEN** they undo that import with "Also forget my saved PIUGAME password" left ticked
- **THEN** the import is undone
- **AND** no PIUGAME password is saved for them any more

### Requirement: UNDO-010 An undo removes the session's plays and rebuilds what they touched
Confirming MUST delete every play in the stored session, stage breaks included, and then, for each chart those plays
were on - a chart they touched only with stage breaks included - set the player's record on that mix from the plays
that remain on the same mix, whatever session they belong to and whichever is newer, and whether or not each ever
became the record: walking them by play date, the oldest MUST start as the record, a play by the Record Score form,
`POST api/phoenixScores` or the spreadsheet upload MUST replace the record as it stands, any other play MUST replace
it only where it ranks higher (see BEST-002), and a stage break MUST never become it. "Record broken scores as your
best" MUST NOT be read: a remaining broken play may become the record, and a broken record the player withdrew (see
BEST-012) MUST come back when a remaining play makes it the best. The rebuilt record MUST carry the winning play's
score, plate, broken state, date, way in and judgments. A chart with no such play left MUST lose its record on that
mix, a record that no play in the history backs included. Other sessions, older or newer, MUST NOT change, and
undoing several sessions MUST leave the same records whatever order they are undone in.

#### Scenario: a later import keeps its score
- **GIVEN** PlayerTen's record on a D23 rose to 950,000 in session A and to 985,000 in a later session B, over a 910,000 from before both
- **WHEN** they undo session A
- **THEN** their D23 record is 985,000

#### Scenario: a typed correction outlives the undo
- **GIVEN** PlayerTen typed 880,000 on an S20 after an import set 990,000 there, and a later import brought 900,000
- **WHEN** they undo the later import
- **THEN** their S20 record is 880,000

#### Scenario: a chart first played in the session
- **GIVEN** PlayerTen's only play of an S17 is in the session they undo
- **WHEN** the undo runs
- **THEN** they hold no record on that S17

#### Scenario: the same chart on Phoenix
- **GIVEN** PlayerTen holds 970,000 on a returning song's chart on Phoenix and first played it on Phoenix 2 in the session they undo
- **WHEN** the undo runs
- **THEN** they hold no Phoenix 2 record on that chart
- **AND** their Phoenix record on it is still 970,000

#### Scenario: a break that was never the record
- **GIVEN** PlayerTen does not record broken scores as their best, a week-old Phoenix 2 import kept a broken 700,000 on an S21 in their play history without making it their record, and today's import brought a passing 820,000 there
- **WHEN** they undo today's import
- **THEN** their Phoenix 2 record on that S21 is the broken 700,000

### Requirement: UNDO-011 The running season is rebuilt the same way
Where the session's mix has seasons (Phoenix 2) and the season running when the undo happens is not sealed (see
SEASON-004), the undo MUST also set the seasonal personal best (see SEASON-006) of that season on each chart the
session's plays were on, from the remaining official-import plays on that mix whose play dates fall inside the season,
by UNDO-010's ranking. With none left, that seasonal personal best MUST be removed, unless its date lies outside the
season, which keeps it. A sealed season, any earlier season and a mix without seasons MUST NOT change.

#### Scenario: a typed score never seats a season
- **GIVEN** PlayerEleven's seasonal personal best on a D21 came from an import dated inside this season, and their only other play of it this season is one they typed
- **WHEN** they undo that import
- **THEN** they hold no seasonal personal best on that D21
- **AND** their all-time record on it is the typed score

### Requirement: UNDO-012 After an undo the session is gone and everything built on it catches up
A successful undo MUST delete the stored session itself, so it leaves Undo and every session read; the next typed
score or upload MUST open a new stored session (see UNDO-002) rather than join the undone one, and charts the undo
rebuilt MUST drop out of an announcement still waiting to go (see BATCH-015). The player's stats, PUMBILITY and titles
on that mix MUST then be worked out again from the rebuilt records (see RATING-002, TITLE-013), and the session's
highlights and milestones MUST be removed (see HILITE-020).

#### Scenario: typing right after an undo
- **GIVEN** PlayerTwelve typed scores on Phoenix an hour ago and has just undone that session
- **WHEN** they type another score on Phoenix
- **THEN** it opens a new stored session, listed on Undo

### Requirement: UNDO-013 An undo publishes what it did
A successful undo MUST publish `ScoreSessionUndoneEvent` once, as the table says, and then a `PlayerScoresUpdatedEvent`
for the player and mix carrying no score changes, even when the session held no play. A refused undo (see
UNDO-007) MUST publish neither.

| `ScoreSessionUndoneEvent` field | Value |
|---|---|
| `UserId` | the player |
| `SessionId` | the stored session undone |
| `Mix` | the session's mix |

#### Scenario: an undo on Phoenix
- **GIVEN** PlayerThirteen has a Phoenix import they want gone
- **WHEN** they undo it
- **THEN** `ScoreSessionUndoneEvent` is published once with their id, that session's id and Phoenix

### Requirement: UNDO-014 The page says how the undo went and lists what is left
After a confirmed undo the window MUST say "{0} charts went back to what you had, and {1} went away.", its corner
"Import undone" whatever the session's kind; after a refused one it MUST say what UNDO-007 says, its corner "Nothing
changed". The question MUST close either way, and the list MUST be read again.

#### Scenario: a manual entry undone
- **GIVEN** PlayerFourteen's newest stored session is a Manual entry
- **WHEN** they undo it
- **THEN** the window's corner reads "Import undone"
- **AND** the session is no longer listed
