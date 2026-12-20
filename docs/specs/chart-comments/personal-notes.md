---
prefix: NOTE
---
# Personal notes - notes on a chart only you can read

## Purpose

A personal note is something a signed-in player writes on a chart for themselves alone: a reminder of which foot
leads a drill, or where to breathe before a hold. Notes live beside a chart's comments, on the `Notes` chip of the
Comments tab and as `Personal Notes` on the step chart's comment panel, wherever the chart details dialog offers
those (see DETAILS-008 and DETAILS-009). A note is the one thing a player writes on a chart that nobody else ever
reads: it has none of a comment's public side - no votes, replies, reports, moderators or translation - and a
content-locked account keeps writing them. What a comment on the `Public` chip or a community's chip reaches, and
everything else the Comments tab does, belongs to the chart comments spec (see COMMENT-002); how the step chart shows
comments and notes alike is the step chart comments spec's.

## Requirements

### Requirement: NOTE-001 Only the player who wrote a note ever reads it
A personal note MUST be listed, counted and shown to the signed-in player who wrote it, and to nobody else, on every
surface that lists a chart's comments, as the table says.

| Who | What they get of a player's notes |
|---|---|
| the player who wrote them, signed in | every one of them, on the `Notes` chip, and on the step chart those that point at a second |
| any other player, on any chip, in any sort | none |
| a community's moderators | none |
| the maintainer | none; the maintainer's own notes are theirs alone too |
| a signed-out visitor | none; there is no `Notes` chip, and the step chart shows no notes |

#### Scenario: another player reads the chart
- **GIVEN** PlayerOne keeps a note "left foot leads the 2:01 drill" on Conflict S20
- **WHEN** PlayerTwo reads Conflict S20's comments on `Public`, on each of their communities' chips and on `Notes`
- **THEN** PlayerOne's note is in none of them

#### Scenario: the maintainer
- **GIVEN** PlayerOne keeps a note on Conflict S20
- **WHEN** the maintainer opens Conflict S20's `Comments` tab
- **THEN** no chip and no list shows PlayerOne's note

### Requirement: NOTE-002 Notes is every signed-in player's own chip
The Comments tab MUST offer every signed-in player a `Notes` chip, second in the chips (see COMMENT-003), and MUST NOT
offer one to a signed-out visitor. Standing on `Notes`, the composer MUST read "Add a note…", show no avatar, say "Only
you can see this" in place of the line that names a comment's audience and author, and save with `Save note`; a note
MUST take the same text a comment takes (see COMMENT-009), its links shown and warned about as a comment's are (see
CLINK-002, CLINK-007). With no notes on the chart, the list MUST read "Notes you write here are only ever visible to
you."

#### Scenario: the first note on a chart
- **GIVEN** PlayerThree has no notes on Paradoxx D26
- **WHEN** they choose `Notes` on its `Comments` tab
- **THEN** the list reads "Notes you write here are only ever visible to you."
- **AND** the composer reads "Add a note…" and saves with `Save note`

### Requirement: NOTE-003 A note asks nothing first, and a content lock does not stop it
A signed-in player MUST be able to save a note on any chart without belonging to any community and without being
asked to agree to the comment rules that public and community comments ask for first (see COMMENT-010). An account
under a content lock MUST still save, edit and delete its notes (see ACCOUNT-017), its `Notes` chip keeping its
composer while its other chips read as COMMENT-002 says.

#### Scenario: a locked account
- **GIVEN** PlayerFour's account is under a content lock
- **WHEN** they save a note on Conflict S20
- **THEN** the note is saved and listed on their `Notes` chip
- **AND** their `Public` chip reads "You can't post here right now."

#### Scenario: a player who never agreed to the rules
- **GIVEN** PlayerFive has never agreed to the comment rules
- **WHEN** they choose `Notes` on a chart's `Comments` tab
- **THEN** the composer is there, with no rules card

### Requirement: NOTE-004 A note's row, and the order notes read in
A note's row MUST show no avatar and no author name: only its age, "(edited)" once it has been edited, its time chip
when it points at a second of the chart (see STEPCMT-006), its words, and a `⋯` menu holding `Edit` and `Delete`. It
MUST NOT show a vote count, `Reply`, `Report` or a moderator's shield. The `Notes` list MUST read newest first and MUST
offer no `Sort` menu.

#### Scenario: two notes
- **GIVEN** PlayerSix saved "bpm ramps at 1:40" on Monday and "left foot leads the drill" on Tuesday on the same chart
- **WHEN** they open its `Notes` chip
- **THEN** "left foot leads the drill" reads first
- **AND** neither row shows a vote count, `Reply` or an avatar

### Requirement: NOTE-005 Nobody votes on, answers, reports or removes a note
A note MUST NOT be voted on, replied to, reported, or removed by a moderator - the maintainer included; only its
author MUST be able to edit or delete it.

#### Scenario: the maintainer's own note
- **GIVEN** the maintainer keeps a note on Conflict S20
- **WHEN** they open their `Notes` chip on that chart
- **THEN** the note's row carries `Edit` and `Delete` and no moderator's shield

### Requirement: NOTE-006 A note is never translated
A note MUST NOT be handed to the translation pipeline, when it is saved or when it is edited (see CXLATE-001), and
MUST always show in the words its author wrote, with no translation mark, no "Queued for translation" and no `Show
original`; the `Notes` chip MUST offer no `Read in` menu (see CXLATE-010).

#### Scenario: a note on a site that translates comments
- **GIVEN** comment translation is working and PlayerSeven reads the site in Korean
- **WHEN** they save the note "left foot leads the drill"
- **THEN** the note is not handed to the translation pipeline
- **AND** it reads "left foot leads the drill" on their `Notes` chip

### Requirement: NOTE-007 Editing and deleting a note
A note's `Edit` and `Delete` MUST work as COMMENT-015 and COMMENT-016 say for a comment: a saved edit replaces the
words, keeps the second the note points at and marks it "(edited)", and `Delete` asks "Delete this comment?" on the
row first. A deleted note MUST leave nothing in its place, on the `Notes` chip or on the step chart, since nothing
answers a note, and MUST NOT come back.

#### Scenario: deleting a note
- **GIVEN** PlayerEight keeps one note on Conflict S20
- **WHEN** they choose `Delete` and confirm it
- **THEN** their `Notes` chip on Conflict S20 reads "Notes you write here are only ever visible to you."

### Requirement: NOTE-008 Notes on the step chart
A note MUST be able to point at a second of the chart, as a comment can (see STEPCMT-001), and the player's own notes
that do MUST show on the step chart for them alone, whichever chip it shows (see STEPCMT-003), as the table says; a
signed-out visitor MUST see none.

| Where | What a note does there |
|---|---|
| the strip | a marker of its own, apart from any comment on the same second, in the color the strip gives the player's own runs (see STEPCMT-004); its card reads "Your note" (see STEPCMT-005) |
| the panel | "Only you" where a comment shows its author, with no vote and no reply count (see STEPCMT-009); its thread link opens the `Comments` tab on `Notes` with the note focused (see STEPCMT-015) |
| the filter | lists `Personal Notes` once the player has a note at a second of this chart (see STEPCMT-007); when `Public` has nothing at a second and the player's notes do, the panel opens on `Personal Notes` (see STEPCMT-008) |
| the composer | always lists `Personal Notes`; on it the field reads "Note on 0:33…" for the second picked and saves with `Save note` (see STEPCMT-011) |

#### Scenario: a note among public comments
- **GIVEN** PlayerNine keeps a note at 1:06 of Conflict S20, and a public comment sits at 0:29
- **WHEN** they read the step chart's comment panel on `Public`
- **THEN** the strip shows the public comment at 0:29 and their note at 1:06
- **AND** the panel reads "Only you" on the note

### Requirement: NOTE-009 Where notes go when an account is merged or purged
A merge MUST NOT move a note: the notes of the account not kept MUST stay with it until the account purge deletes them
(see MERGE-010), and the purge MUST delete every note with every earlier wording of it (see PURGE-004). Other than by
the purge, a note MUST be deleted only by its author, one at a time.

#### Scenario: a merge
- **GIVEN** PlayerTen keeps notes on their PIUGAME account and keeps their Discord account in a merge
- **WHEN** the merge completes
- **THEN** the Discord account's `Notes` chips hold none of those notes
