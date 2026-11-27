---
prefix: SESSION
claims:
  routes: ["/Player/{UserIdParam:guid}/Sessions"]
---
# Sessions - a player's latest session in full, and every one before it

## Purpose

`/Player/{UserIdParam:guid}/Sessions` is one player's play history told session by session. The newest session is
shown in full at the top: where it came from, what it moved - PUMBILITY, competitive level, titles, folders - the
scores that stood out, and every play it holds. Below it, every session is a card, eight to a page, and choosing a
card shows that session in full instead. A link can name the session to show, which is how a Discord session card,
the home page's highlights feeds and an import's "View your session" land on the night they describe. Anyone may read
a public player's page; a private player's page is their own alone. What a session is (see UNDO-004), how a play is
classified and numbered (see HISTORY-011, HISTORY-012), what a session's highlights and milestones are (see
HILITE-015), where a score stands among peers, the Score Breakdown Dialog (see PSCALC-022), the chart details dialog,
the Hardmode switch and its banner (see HARDMODE-015, HARDMODE-016), and the March of Murlocs prompt each have their
own specs; this one says how the page puts them together.

## Requirements

### Requirement: SESSION-001 Who may open the page
`/Player/{UserIdParam:guid}/Sessions` MUST show a public player's sessions to anyone, signed in or not, and a private
player's sessions to that player alone. Anyone else opening a private player's page, and anyone opening an address
whose id names no player, MUST be sent to `/` without the player's name or anything of theirs being shown. The page
MUST be headed by the player's avatar and "{name} — Sessions", captioned "Your most recent session, in full".

#### Scenario: a private player's page
- **GIVEN** PlayerTwo's profile is private
- **WHEN** PlayerOne opens PlayerTwo's Sessions page
- **THEN** PlayerOne is sent to `/`
- **AND** PlayerTwo's name is never shown

#### Scenario: your own private page
- **GIVEN** PlayerTwo's profile is private
- **WHEN** PlayerTwo, signed in, opens their own Sessions page
- **THEN** their sessions are shown

### Requirement: SESSION-002 Every mix's sessions, newest first
The page MUST list the player's sessions on every mix together, whatever the mix in view, each session one as the
fold gathers them - a mix's stored sessions until eight hours pass without one (see UNDO-004) - which is why several
imports in one evening read as one session. Sessions MUST be ordered by their last play's date, newest first, and the
session shown in full MUST be the newest one unless a link or a card names another (SESSION-004). Below the session
cards the page MUST say "Score history begins with journaling (June 2026) — older plays aren't shown."

#### Scenario: an evening of imports
- **GIVEN** PlayerThree ran three Phoenix 2 imports between 19:00 and 21:30 UTC, and one Phoenix import at 20:00 UTC
- **WHEN** they open their Sessions page
- **THEN** the three Phoenix 2 imports are one session and the Phoenix import is another
- **AND** both are listed whatever the mix in view

### Requirement: SESSION-003 The first read, and a player with no sessions
Until the page's first read of the sessions returns, the header MUST show with one card in place of the session and
its history, reading "Reading the session and where each score stands among peers."; the card MUST go when the read
returns. A player with no sessions MUST be shown "No sessions recorded yet." in place of the session and its cards.

#### Scenario: nothing recorded
- **GIVEN** PlayerFour has never recorded or imported a score
- **WHEN** they open their Sessions page
- **THEN** the page says "No sessions recorded yet."

### Requirement: SESSION-004 A link or a card names the session shown in full
An address carrying `?session={id}`, where the id is any stored session the player's sessions hold, MUST show in full
the session that holds it, wherever in the history it sits. Choosing a session card - by click, Enter or Space - MUST
show that session in full, mark its card "Showing", rewrite the address to carry its `?session=` without loading a new
page, and leave the cards and their page as they were. A card for plays older than stored sessions - a calendar day's
group (see UNDO-003) - carries no id, and choosing it MUST do nothing.

#### Scenario: a link to the second import of a night
- **GIVEN** PlayerFive's Phoenix 2 night of two imports is one session, and it is now twenty sessions back
- **WHEN** they open the link carrying the first import's id
- **THEN** the whole night is shown in full

### Requirement: SESSION-005 A link to a session that is gone
When the address names a session the player's history does not hold - an undone one, or an id that is not theirs -
and the player has other sessions, the page MUST show the notice in the table above the newest session, shown in full.

| Notice | Text |
|---|---|
| a linked session the history does not hold | "That session was undone, so it no longer exists. Showing your most recent one instead." |

#### Scenario: a Discord card after an undo
- **GIVEN** PlayerSix undid the import a Discord session card links to
- **WHEN** they open that card's link
- **THEN** the page says the session was undone
- **AND** shows their newest session in full

### Requirement: SESSION-006 The session's header
The session shown in full MUST open with the source label of the source most of its plays came from, as the table
says, then its mix's name and its last play's date and time in the server's time zone, followed by " · {n} min" when
its first to last play span 5 minutes or more, and the session's three counts: "Passes", its plays classified New
Pass, "Upscores", those classified Upscore, and "Plays", every play it holds (see HISTORY-011). The session cards and
the Score Breakdown Dialog MUST word a source the same way, the dialog naming the play's own source.

| A play's source | Its label |
|---|---|
| an official import | "Official Import" |
| a spreadsheet upload | "CSV Upload" |
| a backfill | "Backfill" |
| any other | "Play Session" |

#### Scenario: a long import
- **GIVEN** PlayerSeven's Phoenix 2 session holds 40 imported plays from 21:05 to 22:47, 6 of them New Passes and 9 Upscores
- **WHEN** they open their Sessions page
- **THEN** the header reads "Official Import", then "Phoenix 2", the time of the 22:47 play and " · 102 min"
- **AND** the counts read 6 Passes, 9 Upscores and 40 Plays

### Requirement: SESSION-007 The band: PUMBILITY and competitive level
Below the header the session MUST show the band in the table, read on the session's mix, whether or not the session
moved anything. Where a value moved several times in the session, it MUST span the session: its earliest old value to
its latest new one. A player with no ratings on the session's mix - every player on XX and the older mixes - MUST
still be shown the band, reading PUMBILITY 0 and both competitive levels 1.00.

| Part | Shows |
|---|---|
| "PUMBILITY" | the combined pool's latest value the session reached, or the player's current pool when the session moved none, as a whole number; the gain beside it when above 0, written as RATING-015 writes a gain; "From {old}" when the session moved it |
| "World" | the player's current estimated place on the official PUMBILITY board as "~#{place}", when they have one; "▲ {n}" when the earliest place the session's combined-board milestones started from is n places below it; "official board · as of {date}" with the board's date |
| "Competitive" | "Singles" and "Doubles", each the player's current competitive level to two decimals, with "▲ {gain}" to two decimals when the session moved it |

#### Scenario: a session that moved the pool
- **GIVEN** PlayerEight's session raised their PUMBILITY from 17,120 to 17,170 over two imports
- **WHEN** they open the session
- **THEN** the band reads 17,170 with its gain, and "From 17,120"

#### Scenario: an XX session
- **GIVEN** PlayerEight's newest session is a day of XX plays
- **WHEN** they open their Sessions page
- **THEN** the band reads PUMBILITY 0, and Singles 1.00 and Doubles 1.00 under "Competitive"

### Requirement: SESSION-008 While the session's highlights are still being worked out
When the page reads the session, if any of its stored sessions with a recorded arrival time had activity within the
last 4 minutes 5 seconds and is not a sitting still waiting to close, and none of the session's highlights or
milestones has been written yet, the
page MUST show one card reading "Working out what this session moved — your titles, your pool, and where each score
stands among players at your level." in place of the title bars, the milestones and the highlighted scores, keeping
the header, the band and All plays. The card MUST stay until the page reads the session again, and a session with no
stored session - older plays grouped by day - MUST never show it.

#### Scenario: opened straight after an import
- **GIVEN** PlayerNine's import finished a minute ago and its highlights are not yet written
- **WHEN** they open their Sessions page
- **THEN** the card stands where the titles and highlights go
- **AND** All plays already lists the import's plays

#### Scenario: a sitting still open
- **GIVEN** a partner tool posted PlayerNine's Rise plays a minute ago into a sitting that has not closed
- **WHEN** they open their Sessions page
- **THEN** the plays show without the card

### Requirement: SESSION-009 Your own page catches up when the highlights are written
While a signed-in player has their own Sessions page open, each time their session's highlights are written the page
MUST read the sessions again and show the result, keeping in full the session they chose, if they chose one, and
otherwise showing in full the first session of the page of cards they are on, under their "Before" date when one is
set (see SESSION-023). Anyone else's open page MUST show the highlights from its next load.

#### Scenario: the card gives way
- **GIVEN** PlayerNine is on their own Sessions page with the working-out card showing
- **WHEN** their session's highlights are written
- **THEN** the card is replaced by the titles, milestones and highlights it stood in for

#### Scenario: reading the second page of cards
- **GIVEN** PlayerNine is on the second page of their session cards and has chosen no card
- **WHEN** a new import's highlights are written
- **THEN** the session shown in full becomes the first session of that second page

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

### Requirement: SESSION-012 Highlights, or the scores that mattered
When any play of the session that is not broken carries a highlight, the session MUST show "Highlights", one card per
such chart, hardest chart first; otherwise it MUST show "Scores that mattered", up to six of its plays that are not
broken, hardest first, and nothing when it has none. Both sections MUST be captioned "Colored by your standing among
your peers", and a broken play MUST appear in neither. A chart's card MUST show its newest highlighted play's score,
carrying every mark its highlighted plays earned that night, its PUMBILITY gain and Hardmode gain each summed over
them.

#### Scenario: a pass and its upscore
- **GIVEN** PlayerTwelve passed an S22 at 941,000, earning its first-pass mark, then upscored it to 958,000 in the same session
- **WHEN** they open the session
- **THEN** one Highlights card shows the S22 at 958,000
- **AND** the card carries both plays' marks

#### Scenario: a session nothing was highlighted in
- **GIVEN** PlayerTwelve's session holds a stage-broken D24 and passes on an S19 and an S17, none highlighted
- **WHEN** they open the session
- **THEN** "Scores that mattered" lists the S19, then the S17
- **AND** the D24 is in All plays alone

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
A play's row MUST carry the marks in the table, in its order, each with its tip; a Highlights card MUST carry the same
marks on its jacket, except the two gains, which ride its score line as gain chips, and "over P1", which it prints
under its score.

| Mark | When | Tip |
|---|---|---|
| "👑", or "👑 #{n}" with its place | the chart is in the player's PUMBILITY top 50 | "In your PUMBILITY top 50" |
| "+{gain}" | the play added to the player's PUMBILITY | "What this play added to your PUMBILITY" |
| "💀", or "💀 #{n}" | the chart is in the player's Hardmode fifty | "In your Hardmode fifty" |
| "+{gain}" | the play added to the player's Hardmode pool | "What this play added to your Hardmode pool" |
| "📁" | the play's folder is nearly complete | "Nearly complete folder" |
| "{rating} (+{over})", one decimal each | the play is not broken and not co-op, and what its score rates on the competitive scale is at least 0.05 above the level the batch opened at | "What this score rates, against your level when the session reached it" |
| "🆕", or "🆕 #{n}" | one of the player's first passes in the folder | "One of your first passes in this folder" |
| "🌐 ~#{place}" | an estimated place on the chart's official board | "Estimated place on the official board" |
| "🎯 {n}", n the attempts before the clear plus one (see HISTORY-012) | at least one attempt came before the clear | "Attempts before this clear" |
| "🔁" | the play is marked "Passed in other mixes" (see HISTORY-011) | "Passed in other mixes" |
| "+{n} over P1" | SESSION-015 | "The first Phoenix 2 score to beat your Phoenix 1 best" |

#### Scenario: a play under the competitive threshold
- **GIVEN** PlayerFourteen's batch opened at 22.48, and their S23 score rates 22.51
- **WHEN** they open the session
- **THEN** the S23 row carries no competitive readout

### Requirement: SESSION-015 Passing your Phoenix 1 best
On a Phoenix 2 session, a play that is not broken MUST be marked "+{n} over P1", n its score less the player's best
passing Phoenix score on the same chart as it stands when the page is read, when the score is above that best and the
play's previous best (see HISTORY-011) is below it or there is none; every other play MUST NOT be marked, and a
Phoenix session's plays never are.

#### Scenario: the first time past
- **GIVEN** PlayerFifteen's Phoenix best on a returning D21 is 955,000, and their Phoenix 2 best on it before tonight is 948,000
- **WHEN** tonight's 961,000 on it is shown
- **THEN** it is marked "+6,000 over P1"

#### Scenario: already past
- **GIVEN** PlayerFifteen's earlier Phoenix 2 pass on that D21 was 961,000
- **WHEN** tonight's 965,000 on it is shown
- **THEN** it carries no "over P1" mark

### Requirement: SESSION-016 Scores are colored by their standing among peers
A play's score that is not broken MUST be colored by where it stands, as the page reads it, among the peers of the
player whose page it is: the peers that player chose when they are the viewer, and the competitive default for
everyone else. Beside it the page MUST print the standing as "#{place} of {cohort} peers", or "PG · {n} of {m} peers
have it" for a Perfect Game other peers also hold, and nothing when no standing was measured or the play is broken.
Where the viewer's score colors are "Peer standing · judgement spectrum" (`Universal__ScoreColors`), a Highlights card
MUST also wear the rarity ring of its standing's band.

#### Scenario: a visitor on someone else's page
- **GIVEN** PlayerSixteen chose their rivals as their peers, and PlayerOne opens PlayerSixteen's public Sessions page
- **WHEN** a session is shown
- **THEN** its scores are colored against the competitive default, not PlayerSixteen's rivals

### Requirement: SESSION-017 All plays
Under "All plays", with the count of plays beside it, the session MUST list every play it holds, breaks included:
hardest chart first, a chart's plays together, newest first. The first eight MUST show, then "Show all {n} plays",
which shows the rest. Adjacent plays of one chart MUST be joined by a dotted rail. Each play MUST show the chart's
difficulty bubble, jacket and song name, its "Attempt {N}" caption (see HISTORY-012), its marks (SESSION-014), its
score or stage break line (see HISTORY-009), its judgment strip when the play has judgments, its standing
(SESSION-016), and its classification as a chip - "New Pass", "Upscore", "Break" or "Played" (see HISTORY-011) -
with "+{gain}" over its previous best under an Upscore.

#### Scenario: a long session
- **GIVEN** PlayerSeventeen's session holds 23 plays
- **WHEN** they open the session
- **THEN** All plays shows 8 plays and "Show all 23 plays"

### Requirement: SESSION-018 A chart opens its details
A play's song name, or a Highlights card's jacket (by click, Enter or Space), MUST open the chart details dialog on
that chart, on the session's mix, as DETAILS-010 says for this page; a standing's source MUST open that source's board
(see CHARTLB-004).

#### Scenario: a song name
- **GIVEN** PlayerEighteen's session lists District 1 D21
- **WHEN** they choose its song name
- **THEN** the chart details dialog opens on District 1 D21 on the session's mix

### Requirement: SESSION-019 A play's judgments open its breakdown
A play MUST show a judgment strip only when it has judgments, on its row and on its Highlights card alike; the strip
opens the Score Breakdown Dialog as PSCALC-022 says, and is a plain readout on a play it does not open for. The dialog
says how close the play was to the next letter and what would have reached it (see PSCALC-008).

#### Scenario: how close to the next letter
- **GIVEN** PlayerNineteen's session holds a pass of 980,100 with its judgments
- **WHEN** they choose its judgment strip
- **THEN** the Score Breakdown Dialog opens on that play
- **AND** it says how many points the next letter was away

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
On their own Sessions page a signed-in player MUST be shown the March of Murlocs prompt for the session shown in full
and, when the mix in view is Phoenix 2, the Hardmode banner (see HARDMODE-016), each as its own spec describes; anyone
else viewing the page MUST be shown neither.

#### Scenario: a visitor
- **GIVEN** PlayerOne opens PlayerTwentyOne's public Sessions page
- **WHEN** a session is shown in full
- **THEN** no March of Murlocs prompt and no Hardmode banner is shown

### Requirement: SESSION-022 The session cards
Under "Session history" each session MUST be a card showing what the table says, eight cards to a page in the order
of SESSION-002, with page buttons only when there is more than one page.

| Part | Shows |
|---|---|
| when | its last play's date and time in the server's time zone, as "ddd d MMM · h:mm tt" |
| mix and source | its mix's name and its source label (SESSION-006) |
| art | the jackets of up to three of its charts, hardest first, then "+{n}" for the rest |
| counts | "Pass", "Up" and "Plays", counted as SESSION-006 counts them, and its levels per chart type, as "S17–S22 · D19–D23", a type played at one level alone as "S20" |
| headline | up to two of its milestones, the first kinds in this order: title completed as "🏆 {title}", PUMBILITY gain as "📈 +{gain}", folder passed in full as "🎉 {folder}", folder grade floor and plate floor as "🏆" with the folder and floor joined by "\|", the floor written as SESSION-011 writes it, Hardmode gain as "💀 +{gain}"; one movement per value as SESSION-011 spans it |
| no headline | "Recorded before session capture" |
| the session shown in full | "Showing" |

#### Scenario: a quiet old session
- **GIVEN** PlayerTwentyTwo's session from before highlights were captured holds 12 plays
- **WHEN** its card is shown
- **THEN** it shows its jackets and counts
- **AND** reads "Recorded before session capture"

### Requirement: SESSION-023 Jumping back with Before
The "Before" date picker, which takes a date up to today and can be cleared, MUST limit the session cards to sessions
whose last play came before the start of that date, return the cards to their first page, and leave the session shown
in full as it was. A date with no session before it MUST show "No sessions here" and "Nothing was recorded before that
date."; clearing the date MUST bring every session back.

#### Scenario: before the first of the month
- **GIVEN** PlayerTwentyThree's sessions run from 2026-09-03 to 2026-11-20
- **WHEN** they pick 2026-10-01 under "Before"
- **THEN** the first card is their last session of September
- **AND** the cards are on their first page
