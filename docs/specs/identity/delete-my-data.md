---
prefix: DELDATA
claims:
  routes: [/Account/Data/Delete]
  events: [ContributionsDeletionRequestedEvent]
---
# Your Data: Delete - deleting chosen data now, or your account after seven days

## Purpose

Delete scores and other data, a setting inside Your data on `/Account`, is where a signed-in player deletes their own
data; `/Account/Data/Delete` opens it. It first points them at Undo an import, which takes back one import or play
session (see UNDO-005), and at the broken personal bests (see BEST-012); its delete form stays inert until they say
they really want to delete, and its window shows what would be left. The form deletes chosen score items on chosen
mixes, and chosen contributions on every mix, at once and for good. Every player but the maintainer can go on from
there to schedule their whole account for deletion: the account is hidden and signed out at once, and the deletion can
be cancelled from the Account page. The account purge takes the account at the first run of `process-account-purges`
at or after its seven days are up, deleting its data then and removing the account a week later, once its scores are
gone, and never takes one cancelled before that first run (see PURGE-001, PURGE-008). A player who created a community
hands it on, or deletes it, before they can ask. This spec owns what being scheduled for deletion means; what each
score item removes is the personal bests spec's (see BEST-013), and what the purge deletes is the account purge spec's
(see PURGE-004).

## Requirements

### Requirement: DELDATA-001 Deleting is done in a setting of the player's own Account page
`/Account/Data/Delete` MUST open Delete scores and other data, a setting inside Your data (see ACCOUNT-025), on the
signed-in player's own data, saying "What you pick goes at once and for good. Undoing an import is the gentler way,
and it's the first thing here." A visitor who is not signed in MUST be sent to `/Login`.

#### Scenario: a visitor who is not signed in
- **GIVEN** a visitor is not signed in
- **WHEN** they open `/Account/Data/Delete`
- **THEN** they are sent to `/Login`

### Requirement: DELDATA-002 Undo is offered before anything is deleted
Under its window the setting MUST start with "Had a bad import?" and "Undoing puts your scores back the way they were
before it. Nothing is lost.", with an "Undo an import instead" button that opens Undo an import (see UNDO-005), then
the broken personal bests (see BEST-012), then the "No, I want to permanently delete data" box above the delete form.

#### Scenario: a player who imported the wrong card
- **GIVEN** PlayerOne opens `/Account/Data/Delete` after a wrong-card import
- **WHEN** they press "Undo an import instead"
- **THEN** Undo an import opens

### Requirement: DELDATA-003 The delete form stays inert until the box is ticked
The delete form - the mix chips, the Scores and Contributions items, the consequence notice and its buttons - MUST
stay on the page, dimmed, with none of its controls answering a click or a tap, until the player ticks "No, I want to
permanently delete data"; unticking it MUST make the form inert again. "Delete my account" below the form MUST NOT
depend on the box.

#### Scenario: the box unticked
- **GIVEN** PlayerTwo has not ticked "No, I want to permanently delete data"
- **WHEN** they click the Phoenix 2 chip
- **THEN** no mix is chosen

#### Scenario: the box ticked
- **GIVEN** PlayerTwo has ticked "No, I want to permanently delete data"
- **WHEN** they click the Phoenix 2 chip
- **THEN** Phoenix 2 is chosen and its chip reads as selected

### Requirement: DELDATA-004 The mix chips offer every mix
Under "Which mix" the page MUST offer a chip for every mix that can hold scores, oldest mix first, as the table says,
and any number of chips MUST be choosable at once. A chip MUST name its mix and, when the player holds records on it,
their count of records there beside its name, written with digit grouping; the counts MUST be read when the setting
opens and again after a delete and after broken personal bests are removed.

| Control | What it does |
|---|---|
| The chips shown at first | XX, Phoenix, Phoenix 2, Rise and Rise Arcade, and every other mix on which the player holds records |
| "More Mixes" | shown while some mix is hidden; shows the chips of every mix |
| "All mixes" | chooses every mix and shows every chip |
| "Clear" | shown while any mix is chosen; chooses none and unticks every Scores item |

#### Scenario: an older mix with no records
- **GIVEN** PlayerThree holds 1,204 Phoenix 2 records and none on Prex
- **WHEN** they open `/Account/Data/Delete`
- **THEN** the Phoenix 2 chip reads "Phoenix 2" and "1,204"
- **AND** no Prex chip shows until they press "More Mixes"

### Requirement: DELDATA-005 The Scores items need a mix
The "Scores" section MUST list "Best scores", "Play history", "Rating history", "Session roundups & highlights" and
"Milestones", with "Best scores" ticked at first, beside "pick a mix first" while no mix is chosen and "selected mixes
only" once one is. Its items MUST NOT be tickable while no mix is chosen, and choosing no mix any more MUST untick all
of them. Below the items the section MUST say "Your PUMBILITY, titles, folder lamps and player stats are calculated
from these. They reset on their own, and you can't keep them." What each item deletes on each chosen mix is
BEST-013's, RATING-018's and HILITE-020's.

#### Scenario: clearing the mixes
- **GIVEN** PlayerFour has Phoenix chosen with "Best scores" and "Play history" ticked
- **WHEN** they unchoose Phoenix
- **THEN** the section reads "pick a mix first"
- **AND** no Scores item is ticked

### Requirement: DELDATA-006 The Contributions items cover every mix
The "Contributions" section, captioned "always all mixes", MUST be closed when the setting opens, MUST list the six
items below with none ticked, and MUST be tickable whatever mixes are chosen. An item MUST delete, on every mix, what
the table gives, and nothing a different item names.

| Item | What goes |
|---|---|
| "Chart difficulty ratings" | every difficulty rating the player gave a chart (see TIERS-024) |
| "Chart preference ratings" | every preference rating the player gave a chart |
| "Co-op ratings" | every difficulty rating the player gave a player's part of a co-op chart |
| "Weekly & Daily Step entries" | as WEEKLY-023 says |
| "Tournament results" | the player's tournament sessions and their photos, qualifier submissions, tournament registrations and tournament roles, but not their March of Murlocs sessions (see QUAL-024) |
| "Community memberships" | the player's membership of every community and their highlights in community feeds (see CMTY-015) |

#### Scenario: deleting one contribution
- **GIVEN** PlayerFive has rated chart difficulties and holds this week's S21 entry
- **WHEN** they delete "Chart difficulty ratings" alone
- **THEN** their difficulty ratings are gone
- **AND** their S21 entry stays on the board

### Requirement: DELDATA-007 What a delete resets is said, and crossed out, before it is pressed
Above the delete button the setting MUST show "This can't be undone" with the line the table gives for what is chosen,
and what the choice takes MUST be crossed out in the window as it is chosen (see DELDATA-017).

| What is chosen | The line |
|---|---|
| nothing | "Pick what should go, and it's crossed out above before you press." |
| "Best scores" with every mix chosen | "Your PUMBILITY, your titles and your folder progress are reset everywhere." |
| "Best scores" with some mixes chosen | "Your PUMBILITY, your titles and your folder progress are reset on {mixes}. Other mixes are untouched.", the chosen mixes named one after the other |
| anything else | "What you picked goes, and nothing else does." |

#### Scenario: one mix chosen
- **GIVEN** PlayerSix has "Best scores" ticked with Phoenix chosen and other mixes left out
- **WHEN** they read the line
- **THEN** it says "Your PUMBILITY, your titles and your folder progress are reset on Phoenix. Other mixes are untouched."

### Requirement: DELDATA-008 The delete button names what it deletes
The delete button MUST read as the table says, and MUST be off while the box is unticked, while a delete is running,
and while nothing is chosen - nothing is chosen when no Contributions item is ticked and either no Scores item is
ticked or no mix is chosen. A "Cancel" button beside it MUST open Your data.

| What is chosen | The button reads |
|---|---|
| nothing | "Select what to delete" |
| "Best scores" not ticked, or no mix chosen | "Delete the data I selected" |
| "Best scores" ticked with every mix chosen | "Delete all my scores" |
| "Best scores" ticked with some mixes chosen | "Delete my {mixes} scores", the chosen mixes' names joined by commas |

#### Scenario: best scores on one mix
- **GIVEN** PlayerSeven has ticked the box and "Best scores", with Phoenix 2 chosen and every other mix left out
- **WHEN** they read the delete button
- **THEN** it reads "Delete my Phoenix 2 scores"

### Requirement: DELDATA-009 A delete runs at once and cannot be undone
Pressing the delete button MUST delete the ticked Scores items on the chosen mixes (see BEST-013), then ask for the
ticked Contributions items to go, say "Your data has been deleted" in the window's corner, and leave the form with no
mix chosen, no item ticked and the box unticked. The score items MUST be gone before the page says so; each
contribution MUST be deleted afterwards by the feature that keeps it. Asking for contributions MUST publish
`ContributionsDeletionRequestedEvent` once, as the table says, and only when a Contributions item was ticked.

| `ContributionsDeletionRequestedEvent` field | Value |
|---|---|
| `UserId` | the player |
| `Items` | every Contributions item ticked |

#### Scenario: scores and a contribution together
- **GIVEN** PlayerEight has ticked "Best scores" with Phoenix chosen, and "Co-op ratings"
- **WHEN** they press "Delete my Phoenix scores"
- **THEN** their Phoenix records are gone and the page says "Your data has been deleted"
- **AND** exactly one `ContributionsDeletionRequestedEvent` goes out, its `Items` "Co-op ratings" alone

#### Scenario: no contribution ticked
- **GIVEN** PlayerEight has ticked "Play history" with Phoenix 2 chosen and no Contributions item
- **WHEN** they press "Delete the data I selected"
- **THEN** no `ContributionsDeletionRequestedEvent` is published

### Requirement: DELDATA-010 Every player but the maintainer may ask to delete their account
Below the delete form, every signed-in player but the maintainer MUST be offered "Delete my account", under "Everything
goes: scores, history, votes, tournament results, communities, and the account itself.", which opens Delete your
account; the maintainer MUST NOT be offered it, `/Account?open=leave` MUST open Delete scores and other data for them,
and a request to delete the maintainer's account MUST be refused and change nothing.

#### Scenario: the maintainer's page
- **GIVEN** the maintainer is signed in
- **WHEN** they open `/Account/Data/Delete`
- **THEN** "Delete my account" is not offered

### Requirement: DELDATA-011 A creator hands on each community first
An account that is the creator of any community other than World and the country communities MUST NOT be scheduled for
deletion. For such a player Delete your account MUST read those communities each time it opens and, in place of the way
to confirm, show them in its window, "Who runs what you made", each with its count of members, banned players left out,
and of admins, and say "Hand over your communities first" and "You're the creator of {count} communities. Someone has to
own them, so pick a new creator for each, or delete it if you're the only one left.", with "Communities you've only
joined are fine. You can't transfer those, and they don't block anything." Each community MUST offer what the table
gives, on the spot, under its name, a link to its Members page; once none is left, the setting MUST go on to the way to
confirm (see DELDATA-012). The communities and their members MUST be read again after every "Make Creator", one that
failed included, before a community is deleted, and when the deletion is confirmed: somebody who is no longer a member
MUST NOT be offered again, a community somebody joined in between MUST NOT be deleted, nor one whose members are still
being read when the setting is left, and one the player became creator of in between MUST bring this back.

| The community | What it offers |
|---|---|
| has other members | "Choose a new creator", from its members, its admins marked; the one picked shows in the window with "{name} becomes the creator of this community and you become an admin. There is only one creator seat, so you can't take it back yourself.", and "Make Creator" does it (see MEMBERS-010) |
| has only the creator | "Delete Community", which first asks "Delete this community and everything in it?" |

#### Scenario: a creator asks to delete their account
- **GIVEN** PlayerNine created the community Step Club, with 12 members and 2 admins, and has joined World and their country
- **WHEN** they open Delete your account
- **THEN** it reads "Hand over your communities first" and shows Step Club with 12 members and 2 admins
- **AND** it offers no way to confirm the deletion

#### Scenario: the last community handed over
- **GIVEN** PlayerNine created Step Club and no other community, and picked PlayerTen as its new creator
- **WHEN** they press "Make Creator"
- **THEN** PlayerTen is the creator of Step Club and PlayerNine an admin of it
- **AND** the setting asks for PlayerNine's username, to confirm the deletion

#### Scenario: the member picked has left
- **GIVEN** PlayerNine picked PlayerTen, the only other member of Step Club, who has left it since
- **WHEN** they press "Make Creator"
- **THEN** the page says "That didn't work."
- **AND** Step Club offers "Delete Community"

### Requirement: DELDATA-012 The deletion is confirmed by typing the username
For a player who is the creator of no community but World and the country communities, Delete your account MUST open
with "Everything goes: scores, history, votes, tournament results, communities, and the account itself. You have seven
days to change your mind." and, in its window "What happens, and when", what follows as soon as they confirm, until
when they can sign in and cancel, with the day written out, and what is left after that. When they own registered
tools it MUST say "Your community tools stop working", each tool as "{name}: {n} players lose access.", and "They go
on working until {date}." (see SHARE-012). Under a field labelled "Type {username} to confirm" its "Delete my account"
button MUST stay off until the field holds the username, spaces around it and letter case ignored; "Cancel" MUST go
back to Your data and empty the field.

#### Scenario: a username typed in lower case
- **GIVEN** PlayerTen's username is "PlayerTen" and they created no community
- **WHEN** they type "playerten " in the field
- **THEN** "Delete my account" turns on

### Requirement: DELDATA-013 Confirming schedules the deletion seven days out and signs out
Confirming MUST schedule the account for deletion seven days from that moment, make it private with no game tag, end
every sign-in it has (see SIGNIN-010), and sign the player out, landing on `/Login` (see SIGNIN-011), their recent pages
gone from that browser (see RECENT-011). The sign-in page MUST then say "Your account is deleted on {date}", the date
written long with its weekday, and "You're signed out and hidden. Sign in before then to cancel.". Confirming again for
an account already scheduled MUST change nothing but sign the player out.

#### Scenario: scheduling a deletion
- **GIVEN** PlayerEleven, public with the game tag ELEVEN, created no community
- **WHEN** they confirm the deletion at 12:00 UTC on 2026-11-20
- **THEN** their account is scheduled for deletion at 12:00 UTC on 2026-11-27
- **AND** it is private with no game tag, and they land on `/Login` signed out

### Requirement: DELDATA-014 What an account scheduled for deletion may and may not do
While an account is scheduled for deletion (see DELDATA-013), and until it is cancelled (see DELDATA-016), it MUST
be treated as the table says. It MUST leave World and its country community only when the purge runs.

| While scheduled | What happens |
|---|---|
| Signing in again | works as for any account |
| `/Account` | shows the deletion and its "Cancel deletion" (see ACCOUNT-012) |
| Delete your account | shows "The week you're in", from the day it was confirmed to its last day, and "Cancel deletion" in place of the way to confirm |
| Every page it opens | raises the deletion notice (see DELDATA-015) |
| Creating a community | refused, and the page fails as a failure inside the live connection does (see PAGE-008) |
| Being made a community's creator (see MEMBERS-010) | refused; the Members page says "Could not transfer the community.", in English in every locale |
| Registering a tool (see CONSOLE-005) | refused with "Your account is scheduled for deletion, so you can't register a tool right now. Cancel the deletion first if you've changed your mind.", in English in every locale |

#### Scenario: registering a tool during the window
- **GIVEN** PlayerTwelve's account is scheduled for deletion and they have signed in again
- **WHEN** they try to register a tool
- **THEN** they are told "Your account is scheduled for deletion, so you can't register a tool right now. Cancel the deletion first if you've changed your mind."
- **AND** no tool is registered

### Requirement: DELDATA-015 Every page warns an account scheduled for deletion
While a signed-in player's account is scheduled for deletion, every page that carries the app bar (see NAV-001) MUST
open a notice each time it loads, titled "This account is scheduled for deletion", showing the time left as the table
says above "until everything is deleted", then "Your account is hidden right away and permanently deleted on {date}.
Sign in before then to cancel.", the date of the scheduled deletion written long in the page's language. "Not now"
MUST close the notice and "Go to account page" MUST open `/Account`; the deletion MUST NOT be cancelled by either
button or by signing in.

| Time left | Shown as |
|---|---|
| a day or more | "{days} days, {hours} hours" |
| less than a day | "{hours} hours, {minutes} minutes" |
| none | "any moment now" |

#### Scenario: signing in on the fifth day
- **GIVEN** PlayerThirteen's account is scheduled for deletion 2 days and 5 hours from now
- **WHEN** they sign in and their home page opens
- **THEN** the notice reads "2 days, 5 hours" above "until everything is deleted"
- **AND** their account is still scheduled for deletion

#### Scenario: dismissing the notice
- **GIVEN** PlayerThirteen pressed "Not now" on the notice
- **WHEN** they open `/Charts`
- **THEN** the notice opens again

### Requirement: DELDATA-016 Cancelling puts the profile back as it was
Cancelling a scheduled deletion (see ACCOUNT-012) MUST end the schedule and put the account's Public setting and game
tag back to what they were when the deletion was confirmed; an account not scheduled MUST be left as it is. Every
refusal in DELDATA-014 MUST lift with the schedule. That an account cancelled before the purge first takes it is
never purged is PURGE-001's rule.

#### Scenario: changing their mind
- **GIVEN** PlayerFourteen was public with the game tag FOURTEEN when they confirmed their deletion
- **WHEN** they press "Cancel deletion" on the third day
- **THEN** their account is public with the game tag FOURTEEN
- **AND** it is no longer scheduled for deletion

### Requirement: DELDATA-017 The window shows what would be left
The window of Delete scores and other data MUST show a bar for each mix the player holds records on, as long as its
count of records, with the count, the broken ones as a part of the bar and in words, and what those records earned: on a
mix with PUMBILITY, the PUMBILITY, the count of folder lamps, and the PUMBILITY level where the mix has Phoenix 2's
rules or else the highest title of its ladder, whatever is 0 left out. Its heading MUST read "What's kept about you"
while nothing is chosen and "What would be left" once something is. As soon as something is chosen, the window MUST show
what would go as gone: with "Best scores", the count of each chosen mix as 0 and what its records earned crossed out;
any other item, its name crossed out, a Contributions item under "On every mix". A chosen mix without records MUST have
a row too, with 0 and those names crossed out, once anything but "Best scores" is ticked for it. With no row to show the
window MUST read "No scores are kept.".

#### Scenario: Phoenix 2 chosen
- **GIVEN** PlayerFifteen holds 2,314 Phoenix 2 records and 412 XX records, with "Best scores" ticked
- **WHEN** they choose Phoenix 2
- **THEN** the window reads "What would be left", with 0 for Phoenix 2, its PUMBILITY crossed out, and 412 for XX
- **AND** nothing is deleted yet

#### Scenario: a mix whose records are gone already
- **GIVEN** PlayerFifteen holds no Phoenix records any more, and its play history is still kept
- **WHEN** they choose Phoenix with "Play history" ticked alone
- **THEN** Phoenix stands in the window with 0 and "Play history" crossed out
