---
prefix: MERGE
claims:
  routes: [/Account/Merge]
  api: [GET Login/{providerName}/Verify, GET Login/{providerName}/Verify/Callback]
  events: [AccountsMergedEvent]
---
# Merge Accounts - keeping one account when you have two

## Purpose

A player who ended up with two PIU Scores accounts - one made with Discord and one with PIUGAME, say - merges them in
Merge another account, a setting inside Ways to sign in on `/Account`, which `/Account/Merge` opens. They pick the
other account, prove it is theirs by signing in with one of its sign-in methods, choose which account to keep, and
confirm by typing the name of the one being deleted. Every sign-in method then works on the account they keep; the
other account is hidden at once and deleted by the account purge once 30 days have passed (see PURGE-001), and until
then the account kept can undo the merge from the Account page. This spec owns what a merge moves to the account kept
and the merge notices at the top of `/Account`. Signing in itself is the sign-in spec's, Ways to sign in is the
sign-in methods spec's, and the purge is the account purge spec's. Discord, Google, Facebook and the official PIU site
answer the sign-ins a merge asks for; their behavior is not described here.

## Requirements

### Requirement: MERGE-001 A merge runs in four steps, with both accounts in its window
`/Account/Merge` MUST open Merge another account, a setting inside Ways to sign in, for every signed-in player, saying
"For when you ended up with two. Every way to sign in opens the one you keep. Scores don't move: the other one's go with
it.", and a visitor who is not signed in MUST be sent to `/Login`. The merge MUST run the steps in the table in order,
its window showing both accounts from the first step to the last, "Your two accounts", the player's own marked "This
account". While a merge that kept the player's account can still be undone, the address MUST open Your merge instead
(see MERGE-014), unless it names an account other than the one merged.

| Step | What it says | What the player does |
|---|---|---|
| Pick | "Its username" | picks the other account (see MERGE-002) |
| Prove | "Show that {name} is yours" | signs in with one of the other account's sign-in methods (see MERGE-004) |
| Choose | "Keep the one with the scores you want. You type a name before anything happens." | presses Keep this account on one of the two accounts (see MERGE-007) |
| Confirm | what moves to the account kept, and what goes with the other | types the name of the account being deleted and presses Merge Accounts (see MERGE-008) |

#### Scenario: a visitor who is not signed in
- **GIVEN** a visitor is not signed in
- **WHEN** they open `/Account/Merge`
- **THEN** they are sent to `/Login`

### Requirement: MERGE-002 The other account is picked by search or arrives with an invitation
Opened with no account named, the merge MUST start on Pick, whose field, "Its username", MUST search as the player
types: it MUST offer up to ten public accounts - the one whose id is the text typed first, then those whose username
contains the text typed, in username order - never the player's own account, and an empty field MUST offer nothing; a
search that finds nobody MUST say "No public account has that in its name.", and the step MUST say that a private
account isn't listed and is reached by connecting one of its ways to sign in. Picking an account MUST move on to
Prove, or straight to Choose when the player has already proven it (see MERGE-004). Each way in below MUST open the
merge, and an invitation MUST open it on the account the invitation is about, coming back to the address in the table
after a merge that keeps the player's account (see MERGE-012). A private account is never offered by the search.

| Way in | Where | Comes back to |
|---|---|---|
| Merge another account (see SIGNMETH-003) | Ways to sign in, on the Account page | the Account page |
| Review and merge, on the notice that a sign-in method belongs to another account (see MERGE-003) | the Account page | the Account page |
| Review and merge, on the notice "An account with game tag {0} already exists, is that you?" (see SETUP-008) | `/Setup` | `/Setup` |
| Review and merge, on the same notice (see IMPORT-018) | Import Scores (`/UploadPhoenixScores`) | Import Scores |

#### Scenario: searching for a second account
- **GIVEN** PlayerOne is signed in, and the public accounts "PlayerOneAlt" and "PlayerOneThree" exist
- **WHEN** they type "PlayerOne" into "Its username"
- **THEN** "PlayerOneAlt" and "PlayerOneThree" are offered
- **AND** PlayerOne's own account is not

#### Scenario: a private second account
- **GIVEN** PlayerTwo's second account "PlayerTwoAlt" is private
- **WHEN** PlayerTwo types "PlayerTwoAlt" into "Its username"
- **THEN** nothing is offered

### Requirement: MERGE-003 The Account page invites a merge when a sign-in method belongs to another account
The top of `/Account`, or on a narrow screen the open sheet of Ways to sign in (see ACCOUNT-021), and never both, MUST
show "This sign-in method belongs to another account" and "You can merge the two accounts." with a Review and merge
button that opens the merge on that other account, when connecting a Discord or Google sign-in method another account
holds lands the player there (see SIGNMETH-005), or when connecting a PIUGAME sign-in method in Ways to sign in finds it
held by another account (see SIGNMETH-008).

#### Scenario: connecting a Discord sign-in another account holds
- **GIVEN** PlayerOne's other account holds the Discord sign-in PlayerOne just connected in Ways to sign in
- **WHEN** the Account page opens after the connection
- **THEN** it shows "This sign-in method belongs to another account"
- **AND** it offers Review and merge, which opens the merge on the other account, its address `/Account/Merge?with={the other account's id}`

### Requirement: MERGE-004 A merge needs a recent sign-in with one of the other account's sign-in methods
Merge another account MUST offer to merge only after a recent sign-in with one of the other account's sign-in methods,
and that proof MUST lapse after a short time. Until the player has such a proof, the merge MUST stay on Prove, under
"Sign in to it one of its own ways. You stay signed in as {username}.", the other account's card reading "Its scores
show once you've proved it's yours."; with it, the merge MUST go on to Choose. Prove MUST offer Discord, Facebook,
Google and PIUGAME whichever of them the other account has, since the page does not say which those are, and MUST name
that account only while it is public. "Another account" MUST go back to Pick.

#### Scenario: a proof finished in the provider's flow
- **GIVEN** PlayerOne is signed in, and their other account holds a Google sign-in
- **WHEN** they finish signing in with that Google sign-in from the Prove step
- **THEN** the merge opens on Choose for the two accounts

#### Scenario: a proof from a day ago
- **GIVEN** PlayerOne proved their other account yesterday and did not merge
- **WHEN** they open the merge on that account today
- **THEN** it shows Prove

### Requirement: MERGE-005 A provider sign-in for the Prove step keeps the player signed in as they are
The Prove step's Discord, Google and Facebook sign-ins MUST start at `GET Login/{providerName}/Verify` and come back
to `GET Login/{providerName}/Verify/Callback`, and neither MUST change which account the browser is signed in to.
Both MUST answer as the table says.

| The request | Answer |
|---|---|
| a method other than Discord, Google or Facebook, at either address | `400` |
| a visitor who is not signed in, at either address | sent to `/Login` |
| `Verify` from a signed-in player | handed to that provider, carrying the address to come back to |
| `Verify/Callback` with no answer from the provider | `400` |
| `Verify/Callback` with the provider's answer | sent back to the address the merge gave, or to `/Account` when it gave none |

#### Scenario: a method PIU Scores does not have
- **GIVEN** PlayerOne is signed in
- **WHEN** they open `GET Login/Twitter/Verify`
- **THEN** the answer is `400`

#### Scenario: coming back from the provider
- **GIVEN** PlayerOne is signed in and started a Discord sign-in from the Prove step
- **WHEN** Discord sends them back to `GET Login/Discord/Verify/Callback`
- **THEN** they are back on the merge
- **AND** they are still signed in to PlayerOne's account

### Requirement: MERGE-006 A PIUGAME sign-in method is proven on the page
Among its ways to sign in (see MERGE-004) the Prove step MUST offer "Sign in with PIUGAME", which opens a dialog with a
username field, a password field and "Sign in", under a notice that the username and password go straight to the
official PIU site and are never stored (see IMPORT-014). The button MUST be disabled until both fields hold text and
while a check runs, and the password field MUST be emptied after every check. A failed merge proof MUST show a message
and go no further.

#### Scenario: a failed proof
- **GIVEN** PlayerTwo is on the Prove step for an account that holds a PIUGAME sign-in method
- **WHEN** they sign in with a password the official PIU site refuses
- **THEN** a message is shown and the merge stays on Prove
- **AND** the password field is empty

### Requirement: MERGE-007 Choose shows the two accounts side by side
The Choose step MUST show in the window one card for each account, the player's own first, with its avatar, its name
(its game tag, or its username when it has none), the ways to sign in it is "Opened by", what the table lists, and a
Keep this account button. The card of the account with more records, every mix counted, MUST carry a "Most history"
tag, and neither card MUST carry it when the totals are equal; the page MUST NOT choose for the player. While
MERGE-009 refuses the merge, neither card MUST offer Keep this account.

| Row | Shows |
|---|---|
| each mix either account holds records on, newest first | the account's records on that mix, 0 when it has none |
| Oldest | the date of its earliest record on any mix, or "–" when it has none |
| Newest | the date of its latest record on any mix, or "–" when it has none |
| Total Rating | its Phoenix Total Rating |

#### Scenario: the account with more history
- **GIVEN** PlayerOne's account holds 1,200 Phoenix records, and their other account 2,300 on Phoenix 2 and none on Phoenix
- **WHEN** the merge reaches Choose
- **THEN** the other account's card carries "Most history"
- **AND** both cards offer Keep this account

### Requirement: MERGE-008 Confirm shows both accounts as they will be, and asks for a name
After Keep this account, the window MUST read "Your two accounts, afterwards": the account kept opened by every
sign-in method of both, and the other marked "This account will be deleted", opened by nothing, with "Hidden at once,
and deleted on {date} with everything still in it.", the day 30 days away. Under it the page MUST list what moves to
the account kept and what goes with the other (see MERGE-010), its records named by count and mix. When the account
not kept is the one signed in, it MUST say "You're signed in to {name}, so you're signed out. Sign in again to go on
as {the account kept}." Merge Accounts MUST be enabled only while the text typed under "Type {name} to confirm", with
spaces at either end ignored and in any letter case, equals the name of the account not kept, and MUST be disabled
while the merge runs. Cancel MUST go back to Choose and make no change.

#### Scenario: the name typed in another case
- **GIVEN** PlayerOne chose to keep their own account, and the other account's game tag is "PLAYERONEALT"
- **WHEN** they type " playeronealt " into the field
- **THEN** Merge Accounts is enabled

#### Scenario: a name that does not match
- **GIVEN** PlayerOne chose to keep their own account, and the other account's game tag is "PLAYERONEALT"
- **WHEN** they type "PLAYERONE" into the field
- **THEN** Merge Accounts stays disabled

### Requirement: MERGE-009 A merge is refused while either account is part of an earlier merge still waiting to be deleted
A merge MUST be refused, with no change to either account, while either account is the kept or the not-kept account of
an earlier merge that is neither undone (see MERGE-015) nor past its account's first purge pass (see PURGE-009). Once
the other account is proved (see MERGE-004), the page MUST say so before a choice is made: "These two can't be merged
yet", which of the two is part of an earlier merge, until when that one can be undone, and "Nothing has changed on
either account."

#### Scenario: a second merge within 30 days
- **GIVEN** PlayerOne kept their account in a merge 5 days ago that has not been undone
- **WHEN** they prove a third account is theirs
- **THEN** the page says "These two can't be merged yet" with the day that merge can last be undone
- **AND** neither account can be picked to keep

### Requirement: MERGE-010 What a merge moves to the account kept
A merge MUST move to the account kept exactly what the table lists, at once, and MUST leave everything else the
account not kept holds - its scores, play history, ratings, titles, lists, community memberships and every other
record - with that account until the account purge deletes it (see MERGE-013).

| What the account not kept has | After the merge |
|---|---|
| every sign-in method it holds | held by the account kept, which they now sign in to |
| the community tools it made | moved to the account kept, but for those that stay behind (see SHARE-011) |
| the official board players linked to it | linked to the account kept |

#### Scenario: signing in with the merged-away method
- **GIVEN** PlayerOne kept their Discord account in a merge with their PIUGAME account
- **WHEN** they sign in with PIUGAME
- **THEN** they are signed in to the account they kept

#### Scenario: scores stay behind
- **GIVEN** PlayerOne's account not kept holds 300 Phoenix records the account kept does not
- **WHEN** the merge completes
- **THEN** the account kept holds none of those 300 records

### Requirement: MERGE-011 The account not kept is hidden at once
A merge MUST, at once, make the account not kept private, clear its game tag and end every sign-in it holds (see
SIGNIN-010), and MUST publish `UserUpdatedEvent` for it as it was just saved (see ACCOUNT-006). It MUST then record
the merge with its deletion date 30 days after the merge, and publish `AccountsMergedEvent` with the fields in the
table.

| `AccountsMergedEvent` field | Carries |
|---|---|
| `SurvivorUserId` | the account kept |
| `RetiredUserId` | the account not kept |

#### Scenario: the hidden account
- **GIVEN** PlayerOne's public account "PlayerOneAlt" has the game tag "P1ALT"
- **WHEN** PlayerOne merges it into their other account and keeps the other
- **THEN** "PlayerOneAlt" is private and has no game tag
- **AND** `AccountsMergedEvent` names PlayerOne's other account as `SurvivorUserId`

### Requirement: MERGE-012 Where the player lands after a merge
After a merge the page MUST show "Accounts merged". After a merge that keeps the current account, the merge MUST return
the player to the page of PIU Scores that opened it, or to Your merge on the Account page (see MERGE-014) when it was
given none or the address is not one; after one that retires it, the player MUST be signed out, the sign-in page saying
"You kept {name}. Sign in again to go on with it: every way you had opens it now.".

#### Scenario: keeping the account signed in
- **GIVEN** PlayerOne opened the merge from Ways to sign in and keeps their own account
- **WHEN** they press Merge Accounts
- **THEN** "Accounts merged" is shown and they land on Your merge

#### Scenario: keeping the other account
- **GIVEN** PlayerOne is signed in to the account they choose not to keep
- **WHEN** they press Merge Accounts
- **THEN** they are signed out, and the sign-in page says that they kept the other account

### Requirement: MERGE-013 The account not kept is deleted once its 30 days have passed
The account not kept MUST stay hidden until the account purge takes it, at the first run of `process-account-purges`
at or after its deletion date, 30 days after the merge (see PURGE-001); the purge then deletes it and everything it
still holds (see PURGE-004, PURGE-008).

#### Scenario: past the deletion date
- **GIVEN** PlayerOne merged on 2026-11-01 and did not undo it
- **WHEN** `process-account-purges` runs at 11:30 UTC on 2026-12-02
- **THEN** the account not kept begins to be deleted
- **AND** the Account page no longer shows the merge's notice or its Undo Merge

### Requirement: MERGE-014 The Account page shows each merge waiting to be deleted
For every merge that involves the signed-in player and is neither undone nor past its account's first purge pass, the
top of `/Account` MUST show "Merged account data is deleted on {0}.", with the merge's deletion date written short in
the page's language, and, only when the player's account is the one kept, "Until then {name} can be brought back." and
Undo Merge, which opens Your merge, a setting inside Ways to sign in; while that is open, its notice MUST NOT stand at
the top. Its window MUST show both accounts, the one not kept "Hidden", and the page MUST say what an undo gives back
and what stays (see MERGE-015), with Undo Merge, which MUST be disabled while an undo runs.

#### Scenario: the account kept sees Undo Merge
- **GIVEN** PlayerOne kept their account in a merge on 2026-11-01
- **WHEN** they open `/Account` on 2026-11-10
- **THEN** the page says the merged account data is deleted on 2026-12-01
- **AND** Undo Merge is offered

### Requirement: MERGE-015 Undo Merge gives the account not kept back its sign-in methods and profile
Undo Merge MUST move every sign-in method the merge moved back to the account not kept, give that account back the
Public setting and game tag it had before the merge, publish `UserUpdatedEvent` for it as it was just saved (see
ACCOUNT-006), stop the account purge from ever deleting that account, and show "Merge undone". It MUST NOT move back
the community tools or official board players the merge moved (see MERGE-010). An undo MUST be refused when the
player's account is not the one kept, once the merge is undone, and once the account's first purge pass has run (see
PURGE-009).

#### Scenario: undoing a merge
- **GIVEN** PlayerOne merged their public PIUGAME account "P1ALT" into their Discord account 5 days ago
- **WHEN** they press Undo Merge
- **THEN** "P1ALT" holds its PIUGAME sign-in method again, and is public with the game tag "P1ALT"
- **AND** "Merge undone" is shown
