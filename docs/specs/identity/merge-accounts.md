---
prefix: MERGE
claims:
  routes: [/Account/Merge]
  api: [GET Login/{providerName}/Verify, GET Login/{providerName}/Verify/Callback]
  events: [AccountsMergedEvent]
---
# Merge Accounts - keeping one account when you have two

## Purpose

A player who ended up with two PIU Scores accounts - one made with Discord and one with PIUGAME, say - merges them
on `/Account/Merge`. They pick the other account, prove it is theirs by signing in with one of its sign-in methods,
choose which account to keep, and confirm by typing the name of the one being deleted. Every sign-in method then
works on the account they keep; the other account is hidden at once and deleted by the account purge once 30 days
have passed (see PURGE-001), and until then the account kept can undo the merge from the Account page. This spec owns
what a merge moves to the account kept and the merge notices at the top of `/Account`. Signing in itself is the
sign-in spec's, the Sign-In Methods tab is the sign-in methods spec's, and the purge is the account purge spec's.
Discord, Google, Facebook and the official PIU site answer the sign-ins the wizard asks for; their behavior is not
described here.

## Requirements

### Requirement: MERGE-001 `/Account/Merge` is for signed-in players and runs in four steps
`/Account/Merge` MUST be open to every signed-in player, under the heading "Merge Accounts", and a visitor who is
not signed in MUST be sent to `/Login`. The wizard MUST run the steps in the table in order, each step replacing the
one before on the same page.

| Step | Heading or prompt | What the player does |
|---|---|---|
| Pick | "Choose the account to merge with" | picks the other account (see MERGE-002) |
| Prove | "Verify the other account" | signs in with one of the other account's sign-in methods (see MERGE-004) |
| Choose | "Choose which account to keep" | presses Keep this account on one of the two accounts (see MERGE-007) |
| Confirm | "This account will be deleted" | types the name of the account being deleted and presses Merge Accounts (see MERGE-008) |

#### Scenario: a visitor who is not signed in
- **GIVEN** a visitor is not signed in
- **WHEN** they open `/Account/Merge`
- **THEN** they are sent to `/Login`

### Requirement: MERGE-002 The other account is picked by search or arrives with an invitation
Opened with no account named, the wizard MUST start on Pick, whose Username field MUST search as the player types:
it MUST offer up to ten public accounts - the one whose id is the text typed first, then those whose username
contains the text typed, in username order - never the player's own account, and an empty field MUST offer nothing. Picking an
account MUST move the wizard on to Prove, or straight to Choose when the player has already proven it (see
MERGE-004). Each way in below MUST open the wizard, and an invitation MUST open it on the account the invitation is
about, coming back to the address in the table after a merge that keeps the player's account (see MERGE-012). A
private account is never offered by the search.

| Way in | Where | Comes back to |
|---|---|---|
| Merge another account (see SIGNMETH-003) | the Account page's Sign-In Methods tab | the Account page |
| Review and merge, on the notice that a sign-in method belongs to another account (see MERGE-003) | the top of the Account page | the Account page |
| Review and merge, on the notice "An account with game tag {0} already exists, is that you?" (see SETUP-008) | `/Setup` | `/Setup` |
| Review and merge, on the same notice | Import Scores (`/UploadPhoenixScores`) | Import Scores |

#### Scenario: searching for a second account
- **GIVEN** PlayerOne is signed in, and the public accounts "PlayerOneAlt" and "PlayerOneThree" exist
- **WHEN** they type "PlayerOne" into the Username field
- **THEN** "PlayerOneAlt" and "PlayerOneThree" are offered
- **AND** PlayerOne's own account is not

#### Scenario: a private second account
- **GIVEN** PlayerTwo's second account "PlayerTwoAlt" is private
- **WHEN** PlayerTwo types "PlayerTwoAlt" into the Username field
- **THEN** nothing is offered

### Requirement: MERGE-003 The Account page invites a merge when a sign-in method belongs to another account
The top of `/Account` MUST show "This sign-in method belongs to another account, you can merge the two accounts"
with a Review and merge button that opens the wizard on that other account, when connecting a Discord or Google sign-in
method another account holds lands the player there (see SIGNMETH-005), or when connecting a PIUGAME sign-in method on the Sign-In Methods tab finds it held by another
account (see SIGNMETH-008).

#### Scenario: connecting a Discord sign-in another account holds
- **GIVEN** PlayerOne's other account holds the Discord sign-in PlayerOne just connected on the Sign-In Methods tab
- **WHEN** the Account page opens after the connection
- **THEN** it shows "This sign-in method belongs to another account, you can merge the two accounts"
- **AND** it offers Review and merge, a link to `/Account/Merge` on the other account

### Requirement: MERGE-004 A merge needs a recent sign-in with one of the other account's sign-in methods
The merge wizard MUST offer to merge only after a recent sign-in with one of the other account's sign-in methods,
and that proof MUST lapse after a short time. Until the player has such a proof, the wizard MUST stay on Prove,
under "Sign in with one of that account's methods to prove it's yours"; with it, the wizard MUST go on to Choose.

#### Scenario: a proof finished in the provider's flow
- **GIVEN** PlayerOne is signed in, and their other account holds a Google sign-in
- **WHEN** they finish signing in with that Google sign-in from the Prove step
- **THEN** the wizard opens on Choose for the two accounts

#### Scenario: a proof from a day ago
- **GIVEN** PlayerOne proved their other account yesterday and did not merge
- **WHEN** they open the wizard on that account today
- **THEN** the wizard shows Prove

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
| `Verify/Callback` with the provider's answer | sent back to the address the wizard gave, or to `/Account` when it gave none |

#### Scenario: a method PIU Scores does not have
- **GIVEN** PlayerOne is signed in
- **WHEN** they open `GET Login/Twitter/Verify`
- **THEN** the answer is `400`

#### Scenario: coming back from the provider
- **GIVEN** PlayerOne is signed in and started a Discord sign-in from the Prove step
- **WHEN** Discord sends them back to `GET Login/Discord/Verify/Callback`
- **THEN** they are back on the wizard
- **AND** they are still signed in to PlayerOne's account

### Requirement: MERGE-006 A PIUGAME sign-in method is proven on the page
When the other account holds a PIUGAME sign-in method, the Prove step MUST offer a PIUGAME username field, a PIUGAME
password field and a "Log In With PIUGAME" button, under the notice that the username and password go to
PIUGAME and are never stored (what PIU Scores does with a PIUGAME password is stated by the official import spec).
The button MUST be disabled until both fields hold text and while a check runs, and the Password field MUST be
emptied after every check. A failed merge proof MUST show a message and go no further.

#### Scenario: a failed proof
- **GIVEN** PlayerTwo is on the Prove step for an account that holds a PIUGAME sign-in method
- **WHEN** they press Log In With PIUGAME with a password PIUGAME refuses
- **THEN** a message is shown and the wizard stays on Prove
- **AND** the Password field is empty

### Requirement: MERGE-007 Choose shows the two accounts side by side
The Choose step MUST say "All sign-in methods will work on the account you keep, the other account's data is deleted
after 30 days" and show one card for each account - the player's own first - with its avatar, its name (its game tag,
or its username when it has none), the counts in the table and a Keep this account button. The card of the account
with more Phoenix and XX scores together MUST carry a "Most history" chip, and neither card MUST carry it when the
totals are equal; the wizard MUST NOT choose for the player.

| Row | Shows |
|---|---|
| Phoenix Scores | the account's Phoenix records |
| XX Scores | the account's XX charts with a best score; for the other account, 0 while it is private |
| Oldest Score | the date of its earliest Phoenix record, or "-" when it has none |
| Newest Score | the date of its latest Phoenix record, or "-" when it has none |
| Total Rating | its Phoenix Total Rating |

#### Scenario: the account with more history
- **GIVEN** PlayerOne's account holds 1,200 Phoenix records and 40 XX scores, and their other account 300 and 0
- **WHEN** the wizard reaches Choose
- **THEN** PlayerOne's own card carries "Most history"
- **AND** both cards offer Keep this account

### Requirement: MERGE-008 Confirm asks for the name of the account being deleted
After Keep this account, the Confirm step MUST name the account not kept under "This account will be deleted", with
its Phoenix and XX counts, repeat that every sign-in method will work on the account kept, and ask "Type the name of
the account being deleted to confirm" with that account's name beside it. The Merge Accounts button MUST be enabled
only while the text typed, with spaces at either end ignored and in any letter case, equals that name, and MUST be
disabled while the merge runs. Cancel MUST go back to Choose and make no change.

#### Scenario: the name typed in another case
- **GIVEN** PlayerOne chose to keep their own account, and the other account's game tag is "PLAYERONEALT"
- **WHEN** they type " playeronealt " into the field
- **THEN** Merge Accounts is enabled

#### Scenario: a name that does not match
- **GIVEN** PlayerOne chose to keep their own account, and the other account's game tag is "PLAYERONEALT"
- **WHEN** they type "PLAYERONE" into the field
- **THEN** Merge Accounts stays disabled

### Requirement: MERGE-009 A merge is refused while either account is part of an earlier merge still waiting to be deleted
A merge MUST be refused, with a message and no change to either account, while either account is the kept or the
not-kept account of an earlier merge that is neither undone (see MERGE-015) nor past its account's first purge pass
(see PURGE-009).

#### Scenario: a second merge within 30 days
- **GIVEN** PlayerOne kept their account in a merge 5 days ago that has not been undone
- **WHEN** they confirm a merge with a third account
- **THEN** a message is shown and nothing is merged

### Requirement: MERGE-010 What a merge moves to the account kept
A merge MUST move to the account kept exactly what the table lists, at once, and MUST leave everything else the
account not kept holds - its scores, play history, ratings, titles, lists, community memberships and every other
record - with that account until the account purge deletes it (see MERGE-013).

| What the account not kept has | After the merge |
|---|---|
| every sign-in method it holds | held by the account kept, which they now sign in to |
| the community tools it made | moved to the account kept, as the sharing spec states, which also says which stay behind |
| the official board players linked to it | linked to the account kept, as the imported scores spec states |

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
After a merge the wizard MUST show "Accounts merged". After a merge that keeps the current account, the wizard MUST
return the player to the page that opened it, or to the Account page; after one that retires it, the player MUST be
signed out with "You kept the other account, log in again to continue".

#### Scenario: keeping the account signed in
- **GIVEN** PlayerOne opened the wizard from the Sign-In Methods tab and keeps their own account
- **WHEN** they press Merge Accounts
- **THEN** "Accounts merged" is shown and they land on the Account page

#### Scenario: keeping the other account
- **GIVEN** PlayerOne is signed in to the account they choose not to keep
- **WHEN** they press Merge Accounts
- **THEN** "You kept the other account, log in again to continue" is shown and they are signed out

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
For every merge that involves the signed-in player and is neither undone nor past its account's first purge pass,
the top of `/Account` MUST show "Merged account data is deleted on {0}", with the merge's deletion date written short
in the page's language, and MUST offer Undo Merge beside it only when the player's account is the one kept. Undo
Merge MUST be disabled while an undo runs.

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
