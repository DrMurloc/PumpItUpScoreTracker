---
prefix: DELDATA
claims:
  routes: [/Account/Data/Delete]
  events: [ContributionsDeletionRequestedEvent]
---
# Your Data: Delete - deleting chosen data now, or your account after seven days

## Purpose

`/Account/Data/Delete` is where a signed-in player deletes their own data. It first points them at Undo, which takes
back one import or play session (see UNDO-005), and at the broken personal bests card (see BEST-012); its delete form
stays inert until they say they really want to delete. The form deletes chosen score items on chosen mixes, and chosen
contributions on every mix, at once and for good. Below it, every player but the maintainer can schedule their whole
account for deletion: the account is hidden and signed out at once, and the deletion can be cancelled from the Account
page. The account purge takes the account at the first run of `process-account-purges` at or after its seven days are
up, deleting its data then and removing the account a week later, once its scores are gone, and never takes one
cancelled before that first run (see PURGE-001, PURGE-008). A player who created a community hands it on, or deletes
it, before they can ask. This spec owns what being scheduled for deletion means; what each score item removes is the
personal bests spec's (see BEST-013), and what the purge deletes is the account purge spec's (see PURGE-004).

## Requirements

### Requirement: DELDATA-001 Your Data: Delete is a signed-in player's own page
`/Account/Data/Delete` MUST show the signed-in player's own data under the heading "Your Data", beside a switch of
"Undo", opening `/Account/Data/Undo`, and "Delete", filled while this page is open. A visitor who is not signed in
MUST get no form: the page fails as a failure inside the live connection does (see PAGE-008).

#### Scenario: a visitor who is not signed in
- **GIVEN** a visitor is not signed in
- **WHEN** they open `/Account/Data/Delete`
- **THEN** no delete form is shown
- **AND** the error bar appears

### Requirement: DELDATA-002 Undo is offered before anything is deleted
The page MUST open with a card reading "Had a bad import?" and "Undoing puts your scores back the way they were before
it. Nothing is lost." with an "Undo an import instead" button to `/Account/Data/Undo`, then the broken personal bests
card (see BEST-012), then the "No — I want to permanently delete data." box above the delete form.

#### Scenario: a player who imported the wrong card
- **GIVEN** PlayerOne opens `/Account/Data/Delete` after a wrong-card import
- **WHEN** they press "Undo an import instead"
- **THEN** `/Account/Data/Undo` opens

### Requirement: DELDATA-003 The delete form stays inert until the box is ticked
The delete form - the mix chips, the Scores and Contributions items, the consequence notice and its buttons - MUST stay
on the page, dimmed, with none of its controls answering a click or a tap, until the player ticks "No — I want to
permanently delete data."; unticking it MUST make the form inert again. The "Delete your account" card below the form
MUST NOT depend on the box.

#### Scenario: the box unticked
- **GIVEN** PlayerTwo has not ticked "No — I want to permanently delete data."
- **WHEN** they click the Phoenix 2 chip
- **THEN** no mix is chosen

#### Scenario: the box ticked
- **GIVEN** PlayerTwo has ticked "No — I want to permanently delete data."
- **WHEN** they click the Phoenix 2 chip
- **THEN** Phoenix 2 is chosen and its chip reads as selected

### Requirement: DELDATA-004 The mix chips offer every mix
Under "Which mix" the page MUST offer a chip for every mix that can hold scores, oldest mix first, as the table says,
and any number of chips MUST be choosable at once. A chip MUST name its mix and, when the player holds records on it,
their count of records there in brackets, the count written with digit grouping; the counts MUST be read when the page
opens and again after the broken personal bests card removes records.

| Control | What it does |
|---|---|
| The chips shown at first | XX, Phoenix, Phoenix 2, Rise and Rise Arcade, and every other mix on which the player holds records |
| "More Mixes" | shown while some mix is hidden; shows the chips of every mix |
| "All mixes" | chooses every mix and shows every chip |
| "Clear" | shown while any mix is chosen; chooses none and unticks every Scores item |

#### Scenario: an older mix with no records
- **GIVEN** PlayerThree holds 1,204 Phoenix 2 records and none on Prex
- **WHEN** they open `/Account/Data/Delete`
- **THEN** the Phoenix 2 chip reads "Phoenix 2 (1,204)"
- **AND** no Prex chip shows until they press "More Mixes"

### Requirement: DELDATA-005 The Scores items need a mix
The "Scores" section MUST be open when the page opens and MUST list "Best scores", "Play history", "Rating history",
"Session roundups & highlights" and "Milestones", with "Best scores" ticked at first, beside "— pick a mix first"
while no mix is chosen and "— selected mixes only" once one is. Its items MUST NOT be tickable while no mix is chosen,
and choosing no mix any more MUST untick all of them. Below the items the section MUST say "Your Pumbility, titles,
folder lamps and player stats are calculated from these — they reset on their own. You can't keep them." What each
item deletes on each chosen mix is BEST-013's, RATING-018's and HILITE-020's.

#### Scenario: clearing the mixes
- **GIVEN** PlayerFour has Phoenix chosen with "Best scores" and "Play history" ticked
- **WHEN** they unchoose Phoenix
- **THEN** the section reads "— pick a mix first"
- **AND** no Scores item is ticked

### Requirement: DELDATA-006 The Contributions items cover every mix
The "Contributions" section, captioned "— always all mixes", MUST be closed when the page opens, MUST list the six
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

### Requirement: DELDATA-007 The page says what a delete resets before it is pressed
Above the delete button the page MUST show "This can't be undone" with the line the table gives for the mixes chosen.

| Mixes chosen | The line |
|---|---|
| none, or every mix | "Deleting every mix resets your Pumbility, your titles and your folder progress everywhere." |
| some but not every mix | "Deleting your {mixes} scores resets your Pumbility, your titles and your folder progress for that mix. Other mixes are untouched.", the chosen mixes' names joined by commas |

#### Scenario: one mix chosen
- **GIVEN** PlayerSix has Phoenix chosen and other mixes left out
- **WHEN** they read the notice
- **THEN** it says "Deleting your Phoenix scores resets your Pumbility, your titles and your folder progress for that mix. Other mixes are untouched."

### Requirement: DELDATA-008 The delete button names what it deletes
The delete button MUST read as the table says, and MUST be off while the box is unticked, while a delete is running,
and while nothing is chosen - nothing is chosen when no Contributions item is ticked and either no Scores item is
ticked or no mix is chosen. A "Cancel" button beside it MUST open `/Account`.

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
ticked Contributions items to go, say "Your data has been deleted", and leave the form with no mix chosen, no item
ticked and the box unticked. The score items MUST be gone before the page says so; each contribution MUST be deleted
afterwards by the feature that keeps it. Asking for contributions MUST publish `ContributionsDeletionRequestedEvent`
once, as the table says, and only when a Contributions item was ticked.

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
Below the delete form, every signed-in player but the maintainer MUST see a "Delete your account" card reading
"Everything goes — scores, history, votes, tournament results, communities, and the account itself." with a "Delete
my account" button; the maintainer MUST NOT see the card, and a request to delete the maintainer's account MUST be
refused and change nothing.

#### Scenario: the maintainer's page
- **GIVEN** the maintainer is signed in
- **WHEN** they open `/Account/Data/Delete`
- **THEN** no "Delete your account" card is shown

### Requirement: DELDATA-011 A creator hands on each community first
An account that is the creator of any community other than World and the country communities MUST NOT be scheduled
for deletion. Pressing "Delete my account" MUST read those communities first, and when there are any, the dialog MUST
be titled "Hand over your communities first", say "You're the creator of {count} communities. Someone has to own them,
so pick a new creator for each — or delete it, if you're the only one left.", list each with "{n} members · {n}
admins" and the button the table gives, add "Communities you've only joined are fine — you can't transfer those, and
they don't block anything.", and offer only "Close". The communities MUST be read again when the deletion is
confirmed, and one the player became creator of in between MUST turn the dialog into this list.

| The community | Its button, to the community's Members page (see MEMBERS-001) |
|---|---|
| has other members | "Choose a new creator" (see MEMBERS-010) |
| has only the creator | "Delete Community" |

#### Scenario: a creator asks to delete their account
- **GIVEN** PlayerNine created the community Step Club, with 12 members and 2 admins, and has joined World and their country
- **WHEN** they press "Delete my account"
- **THEN** the dialog reads "Hand over your communities first" and lists Step Club with "12 members · 2 admins" and "Choose a new creator"
- **AND** it offers no way to confirm the deletion

### Requirement: DELDATA-012 The deletion is confirmed by typing the username
For a player who is the creator of no community but World and the country communities, "Delete my account" MUST open
a dialog titled "Delete your account" reading "Everything goes — scores, history, votes, tournament results,
communities, and the account itself.", then, when they own registered tools, "Your community tools stop working" and
each tool as "{name} — {n} players lose access" (see SHARE-012), then a field labelled "Type {username} to
confirm". Its "Delete my account" button MUST stay off until the field holds the username, spaces around it and
letter case ignored; "Cancel" MUST close the dialog and empty the field.

#### Scenario: a username typed in lower case
- **GIVEN** PlayerTen's username is "PlayerTen" and they created no community
- **WHEN** they type "playerten " in the field
- **THEN** the dialog's "Delete my account" button turns on

### Requirement: DELDATA-013 Confirming schedules the deletion seven days out and signs out
Confirming MUST schedule the account for deletion seven days from that moment, make it private with no game tag, end
every sign-in it has (see SIGNIN-010), and sign the player out, landing on `/Login` (see SIGNIN-011), their recent pages
gone from that browser (see RECENT-011). Confirming again for an account already scheduled MUST change nothing but sign
the player out.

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
| The Profile tab of `/Account` | shows the deletion and its "Cancel deletion" (see ACCOUNT-012) |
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
