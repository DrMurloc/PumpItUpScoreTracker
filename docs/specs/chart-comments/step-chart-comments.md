---
prefix: STEPCMT
---
# Step chart comments - comments on a second of the step chart

## Purpose

A comment or a personal note can point at one second of a chart. Wherever a chart's step chart carries the comment
panel - the Step chart section of the chart page (see CPAGE-015) and the `Steps` tab of the Chart Details dialog (see
DETAILS-008) - each comment that points at a second shows as a comment marker beside the
arrows and as a dot on the whole-chart map, and a panel laid over the bottom of the step chart reads the comment nearest
the middle of the view. A signed-in player double-clicks or double-taps a spot to write about it there, and the
Comments tab shows each such comment's second as a time chip that leads back to the step chart (see DETAILS-013). The
panel reads each comment in the language CXLATE-011 gives, and its links behave as CLINK-007 says. The step chart
itself, its sections and its markers for where runs ended have their own spec (see STEPS-009, STEPS-014), as do the
comment chips, votes, replies, links, moderation and translation every comment shares.

## Requirements

### Requirement: STEPCMT-001 A comment may point at one second of the chart
A comment or a personal note MUST be able to point at one second of its chart, kept to the thousandth of a second, and
MUST point at the second the table gives it; a reply MUST carry no second of its own, and an edit MUST keep the second
the comment was posted with.

| Comment | Its second |
|---|---|
| posted from the step chart's panel, a personal note included | the second picked (see STEPCMT-010) |
| posted from the Comments tab | none: it is about the whole chart |
| a reply | none of its own; the thread is about its root's second |
| an edited comment | unchanged |

#### Scenario: an edit
- **GIVEN** PlayerOne's comment on Altale S21 points at 29 seconds
- **WHEN** PlayerOne edits its words
- **THEN** it still points at 29 seconds

### Requirement: STEPCMT-002 A comment's second is the same on every mix
A comment that points at a second MUST sit at that second on the step chart of every mix that shows the chart,
whichever mix's step chart it was posted from, because a comment belongs to the chart (see COMMENT-001) and the markers
are read by chart alone.

#### Scenario: posted on Phoenix 2, read on Phoenix
- **GIVEN** PlayerTwo posted a public comment at 33 seconds from Altale S21's Phoenix 2 step chart
- **WHEN** a visitor opens Altale S21's Phoenix page
- **THEN** its step chart carries that comment's marker at 33 seconds

### Requirement: STEPCMT-003 Which comments the step chart carries
The step chart MUST carry the comments of the one comment chip in view that point at a second, together with the
reader's own personal notes that point at a second, whatever the chip in view; it MUST NOT carry anyone else's personal
notes, a comment about the whole chart, a deleted comment or a reply. A signed-out reader MUST see the Public chip's
comments alone. The carried comments MUST be in order of their second, comments on the same second oldest first, and
each MUST bring its living replies for their count.

#### Scenario: your notes in every chip
- **GIVEN** Altale S21 has a public comment at 29 seconds, PlayerThree's note at 66 seconds and PlayerFour's note at 10 seconds
- **WHEN** PlayerThree reads its step chart on the Public chip
- **THEN** it carries markers at 29 and 66 seconds
- **AND** none at 10 seconds

### Requirement: STEPCMT-004 Comment markers on the step chart and the map
Each second the step chart carries comments on MUST show one comment marker, drawn as the table says, and a dot on the
left edge of the whole-chart map, gold for a note and the mix's primary color for the marker the panel is showing; the
map's right edge keeps the markers for where runs ended (see STEPS-016). Comments of the chip in view and the reader's
notes on the same second MUST each have their own marker, and two comments share one only when they point at exactly
the same second. The comment markers MUST sit in a column of their own on the rail beside the strip, and on a strip too
narrow for the rail (see STEPS-009) in a slim lane past the strip's edge that stops short of the box's edge.

| What | How it is drawn |
|---|---|
| A comment marker | a speech bubble with a tick from the strip's edge, in the mix's muted ink, brighter while pointed at |
| Several comments on one second | one bubble reading ×N |
| The reader's own note | in gold, the color of the reader's own runs |
| The marker the panel is showing | filled in the mix's primary color, with a hairline across the arrows at its second; a note's stays gold and unfilled, its hairline gold |
| A second being written about | a "+" bubble and a hairline in the mix's primary color, and on a strip that fits the rail its time beside the arrows |
| A second the Comments tab's time chip pointed at, or in Chart Details one chosen on the song's line (see DETAILS-013), with no marker of the chip in view there | a hairline across the arrows at that second |

#### Scenario: two comments on one quad
- **GIVEN** PlayerOne and PlayerTwo each posted a public comment at 33.455 seconds on Altale S21
- **WHEN** a visitor reads its step chart on the Public chip
- **THEN** one marker reads ×2 at that second

### Requirement: STEPCMT-005 Pointing at a comment marker shows its card
Pointing at a comment marker MUST show a card with the marker's time, its first comment's author - "Your note" for the
reader's own note - and age (see STEPCMT-009), the comment's first 140 characters, cut with "…" when it is longer, and
for a comment that is not a note "▲" and its votes, followed by its replies when it has any; a marker for several
comments MUST add "+" and how many more it holds. Pointing at an empty spot of the strip, where the panel is not in the
way and nothing is being written, MUST show a hairline with the second a double-click there would pick (see
STEPCMT-010).

#### Scenario: a stack
- **GIVEN** a marker at 33 seconds holds PlayerOne's comment with 4 votes and 2 replies, and PlayerTwo's, posted after it
- **WHEN** a visitor points at it
- **THEN** the card reads 0:33, PlayerOne, the comment's words and "▲ 4 · 2 replies · +1"

### Requirement: STEPCMT-006 A second is written in minutes and seconds
A comment's second MUST be written as minutes, a colon and two-digit seconds, rounded down to the whole second, on the
panel, its composer, a marker's card, the strip while a second is picked or pointed at, and the time chip that a
comment pointing at a second wears on the Comments tab; only the comment that starts a thread MUST wear the time chip.

#### Scenario: a fraction of a second
- **GIVEN** a comment points at 66.2 seconds
- **WHEN** a visitor reads it on the Comments tab
- **THEN** its time chip reads 1:06

### Requirement: STEPCMT-007 The bar under the section chips
For a signed-in reader, a bar MUST sit under the step chart's section chips with the line "Double-click a spot to leave
a comment", or "Double-tap a spot to leave a comment" on a device without a pointer that hovers, and a filter on its
right; in the Chart Details dialog on a phone held on its side it MUST sit under the strip instead. A signed-out reader
MUST see no bar. The filter MUST be shown only when at least one of the reader's comment
chips holds a comment that points at a second on this chart - the reader's own notes alone counting for Personal Notes -
and MUST list only those chips, each by its name alone: "Public", "Personal Notes" or the community's name. The filter
MUST name the chip in view and show it in the mix's primary color in its list, and its glyph MUST turn gold on Personal
Notes. The counts behind the filter MUST be read when the panel loads and again after each post from it.

#### Scenario: a chart with only public comments
- **GIVEN** PlayerOne is signed in and Altale S21's only comment that points at a second is public
- **WHEN** PlayerOne opens the filter
- **THEN** it lists "Public" alone

#### Scenario: a chart with nothing on it
- **GIVEN** no comment on Altale S21 points at a second, in any of PlayerOne's chips
- **WHEN** PlayerOne opens Altale S21's step chart
- **THEN** the bar shows the gesture line and no filter

### Requirement: STEPCMT-008 The chip the panel opens on, and switching it
The panel MUST open on the Public chip, except that a signed-in reader whose Public chip holds no comment that points at
a second here while another of their chips does MUST open on the first such chip in the filter's list. Choosing a chip
in the filter, or in the composer (see STEPCMT-011), MUST change the chip in view for both, reload the step chart's
markers for it and leave a second being written about in place, so the comment goes to the new chip.

#### Scenario: only your notes
- **GIVEN** PlayerThree's note at 66.2 seconds is the only comment on Altale S21 that points at a second
- **WHEN** PlayerThree opens its step chart
- **THEN** the filter reads "Personal Notes"
- **AND** the panel shows the note at 1:06

### Requirement: STEPCMT-009 The panel reads the comment nearest the middle
The panel MUST lie over the bottom of the step chart, from the strip's left edge to the whole-chart map's right edge,
the strip given the panel's height as extra room at its end, and MUST show the comment nearest the middle of the view
above it, the first comment the step chart carries until the step chart has said which is nearest, and "Nothing here
yet." when the step chart carries none. Tapping a marker MUST center it and show its first comment; ‹ and › MUST walk
every comment the step chart carries in order, the reader's notes among them, scroll the strip to each and stop at the
first and the last. After a marker tap or a ‹ › press the panel MUST keep that comment until the next wheel, touch
scroll or key press on the strip, and while a second is being written about it MUST NOT follow the strip at all. For
the comment shown, the panel MUST read as the table says; in the Chart Details dialog on a phone held on its side it
MUST read in one row, without the age and the foot, until a tap on the body unfolds it.

| Part | Reads |
|---|---|
| Head | ‹ ›, the time chip (gold for a note), its place in its marker as `1/2` when the marker holds several, the author's name or "Only you" for a note, and its age |
| Age | "just now" under a minute, then "{0}m ago", "{0}h ago" and "{0}d ago" under 30 days, then the date as `yyyy-MM-dd`; left out of a panel 300 pixels wide or narrower |
| Body | two lines, unfolded and folded again by a tap on it |
| Foot, for a comment that is not a note | "▲" and its votes, then "No replies", "1 reply" or "{0} replies" |
| Foot | "Open thread ›" on the chart page, "Open in Comments ›" in the Chart Details dialog (see STEPCMT-015) |

#### Scenario: the stepper through a stack
- **GIVEN** the panel shows PlayerOne's comment at 33 seconds, the first of two there, and PlayerTwo's is second
- **WHEN** the reader presses ›
- **THEN** the panel shows PlayerTwo's comment, reading `2/2`

### Requirement: STEPCMT-010 Picking a second to write about
Double-clicking a spot of the strip, double-tapping it - two taps within 320 milliseconds and 24 pixels - or pressing
Enter while the strip has the keyboard's focus, which picks the middle of the view, MUST pick a second to write about,
as the table says, and a double-click or double-tap on a comment marker MUST NOT. The strip MUST keep its pan and pinch
on a touch screen while giving up the browser's own double-tap zoom.

| Where the spot is | The second picked |
|---|---|
| within 0.12 seconds of an arrow row or the start of a hold | that row's or hold's second, the nearest one |
| anywhere else | the spot's own second to the nearest 0.05, kept between one second before the first note and the end of the last note |

#### Scenario: two players mean the same quad
- **GIVEN** a quad on Altale S21 sits at 33.455 seconds, with no other arrow row within 0.12 seconds of 33.5
- **WHEN** PlayerOne double-clicks 33.5 seconds
- **THEN** the second picked is 33.455

### Requirement: STEPCMT-011 The panel's composer
A second picked by a signed-in reader MUST turn the panel into a composer: its head the time chip, a chip listing every
one of the reader's comment chips, and ✕, which leaves the composer; below it the line "Comment on {0}…" with the button
"Comment", or "Note on {0}…" with "Save note" on Personal Notes, the chip's glyph turning gold there. The panel MUST say
"You can't post here right now." instead of the composer where the chip in view does not take the reader's posts (see
COMMENT-002), and MUST show the comment rules for the reader to accept first where the Comments tab would (see
COMMENT-010, COMMENT-011). In Chart Details the composer MUST also have `Cancel` and say who will read the comment, and
what doesn't fit the panel MUST scroll in it.

#### Scenario: writing a note
- **GIVEN** PlayerOne picked 33.455 seconds and the chip in view is Personal Notes
- **WHEN** the composer opens
- **THEN** it reads "Note on 0:33…" with the button "Save note"

### Requirement: STEPCMT-012 A post from the panel
Posting from the composer MUST post the comment to the chip in view at the second picked, then close the composer,
reload the markers and the filter's counts, and show the new comment, centered. A post that is refused MUST show the
refusal's own sentence as a warning and leave the composer open, with the words typed gone, and in Chart Details still
in it.

#### Scenario: a public comment
- **GIVEN** PlayerOne picked 33.455 seconds on the Public chip
- **WHEN** they post "This quad is a bracket."
- **THEN** the panel shows their comment at 0:33
- **AND** the step chart carries its marker at that second

### Requirement: STEPCMT-013 A signed-out reader is asked to sign in
A second picked by a signed-out reader MUST show "Sign in to comment on {0}", linking to the sign-in page with no
return address (see SIGNIN-008), and ✕, and no composer and no chip.

#### Scenario: a double-tap while signed out
- **GIVEN** a visitor who is not signed in reads Altale S21's step chart
- **WHEN** they double-tap 33.455 seconds
- **THEN** the panel reads "Sign in to comment on 0:33"

### Requirement: STEPCMT-014 Voting from the panel
A signed-in reader MUST be able to vote for, and take back their vote on, the comment the panel shows when it is
someone else's and not a note, as COMMENT-014 allows, and the vote MUST be off for their own comment and for a
signed-out reader; a refused vote MUST show the refusal's own sentence as a warning.

#### Scenario: your own comment
- **GIVEN** the panel shows PlayerOne's own public comment
- **WHEN** PlayerOne reads the panel
- **THEN** its vote is off

### Requirement: STEPCMT-015 Open thread leads to the comment's thread
The panel's thread link MUST lead to the comment shown on the Comments tab, focused, standing in the comment's own chip
- `Notes` for a note, the chip in view otherwise: on the chart page "Open thread" MUST open the Chart Details dialog on
its Comments tab for the chart on the page's mix (see CPAGE-015), and in the dialog "Open in Comments" MUST switch to
its Comments tab (see DETAILS-013).

#### Scenario: a note from the chart page
- **GIVEN** the panel on Altale S21's Phoenix page shows PlayerThree's note
- **WHEN** PlayerThree chooses "Open thread"
- **THEN** the Chart Details dialog opens on Comments, on the `Notes` chip, with the note focused
