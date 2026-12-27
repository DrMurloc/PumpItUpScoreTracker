---
prefix: SIGNMETH
claims:
  api: [GET Login/{providerName}/Link, GET Login/{providerName}/Link/Callback]
  events: [ExternalLoginAddedEvent, ExternalLoginRemovedEvent]
---
# Sign-in methods - connecting and disconnecting the ways you sign in

## Purpose

One account can be signed in to with several sign-in methods. Ways to sign in, on `/Account`, shows what each method
opens for a signed-in player, connects Discord, Google or PIUGAME, and disconnects any method but the last one. A
method that another account already holds is never moved: connecting it raises the invitation to merge the two
accounts instead (see MERGE-003). A Facebook sign-in an account already holds is listed and can be disconnected, but
Facebook is never offered. A Phoenix 2 official import also connects the game cards it reads. This spec says what the
setting shows, what connecting and disconnecting do, and what PIU Scores publishes when a method is connected or
removed. How Discord, Google, Facebook and the official PIU site run their own sign-in is not described here. Signing
in itself, the merge (which moves every sign-in method of the account not kept to the account kept, see MERGE-010),
the Account page's other settings and the Discord title roles that follow a Discord connection have their own specs.

## Requirements

### Requirement: SIGNMETH-001 The window is the sign-in page, with what each button opens
Ways to sign in (opened as ACCOUNT-020 says) MUST say "Every way you connect opens this account. One you haven't
connected opens another account, or makes a new, empty one." and show in its window, "The sign-in page", the buttons
of that page, Discord, Google and PIUGAME in this order, each with what it opens and what can be done, as the table
says, a method counted once however many parts it has. A Facebook sign-in the account holds MUST stand under them as a
connected one, and MUST NOT be shown otherwise. The window MUST be drawn again after every connection and
disconnection.

| The method | What it opens | What can be done |
|---|---|---|
| held by the account | the player's own avatar and username | Disconnect (see SIGNMETH-011), or, when it is the only one, what SIGNMETH-010 says |
| not held by the account | "Another account, or a new, empty one" | Connect (see SIGNMETH-003) |

#### Scenario: a PIUGAME sign-in with several parts
- **GIVEN** PlayerOne's account holds a Discord sign-in and a PIUGAME sign-in made of a login id and two game cards
- **WHEN** they open `/Account?tab=signin`
- **THEN** Discord and PIUGAME each stand once, with PlayerOne's name and Disconnect
- **AND** Google stands between them with Connect

### Requirement: SIGNMETH-002 A player with a single way in is told to connect a second
When the account holds one sign-in method, however many parts it has, the setting MUST show the warning "{method} is
your only way in" with "Connect a second one, so losing it doesn't lock you out.", and before it, for PIUGAME, that it
depends on the official PIU site being reachable; its row in the list warns too (see ACCOUNT-019). An account holding
two methods or more MUST NOT see it.

#### Scenario: a player who only signs in with PIUGAME
- **GIVEN** PlayerTwo's account holds only a PIUGAME sign-in
- **WHEN** they open Ways to sign in
- **THEN** it warns "PIUGAME is your only way in", and that it depends on the official PIU site being reachable

#### Scenario: a player who only signs in with Google
- **GIVEN** PlayerThree's account holds only a Google sign-in
- **WHEN** they open Ways to sign in
- **THEN** it warns "Google is your only way in" and does not name the official PIU site

### Requirement: SIGNMETH-003 Connect, and Merge another account
Connect, beside each method the account does not hold, MUST do what the table says, and under the window the setting
MUST offer "Two accounts already?", "Merge them, and every way in opens the one you keep." and "Merge another account",
which opens the merge (see MERGE-001); while a merge that kept this account can still be undone, "You merged {name} into
this one", "It can be undone until {date}." and "See your merge" MUST stand there instead (see MERGE-014). Facebook MUST
NOT be offered; a Facebook connection MUST still be accepted at `GET Login/Facebook/Link` when that address is opened
directly (see SIGNMETH-004).

| Connect beside | What it does |
|---|---|
| Discord | opens `GET Login/Discord/Link` |
| Google | opens `GET Login/Google/Link` |
| PIUGAME | opens the Connect PIUGAME dialog (see SIGNMETH-007) |

#### Scenario: an account with Discord connected
- **GIVEN** PlayerOne's account holds only a Discord sign-in
- **WHEN** they open Ways to sign in
- **THEN** Google and PIUGAME have a Connect, and "Merge another account" is offered

### Requirement: SIGNMETH-004 Connecting Discord, Google or Facebook keeps the player signed in
`GET Login/{providerName}/Link` MUST hand a signed-in player to that provider and bring its answer back to
`GET Login/{providerName}/Link/Callback`, and the player MUST stay signed in to their own account throughout: a
connection never signs the browser in to another account. Both addresses MUST make the checks in the table, in the
table's order, before anything is connected, and MUST answer as it says when one fails.

| Check | When it fails |
|---|---|
| the method name is Discord, Google or Facebook, in any letter case | `400` |
| the browser is signed in | sent to `/Login`, with no return address |
| the callback carries a provider's answer (the callback only) | `400`, and nothing is connected |

#### Scenario: a visitor who is not signed in
- **GIVEN** a visitor who is not signed in
- **WHEN** they open `GET Login/Discord/Link`
- **THEN** they are sent to `/Login`
- **AND** nothing is connected

#### Scenario: a method PIU Scores does not have
- **GIVEN** a visitor who is not signed in
- **WHEN** they open `GET Login/Twitter/Link`
- **THEN** the answer is `400`

### Requirement: SIGNMETH-005 What a Discord, Google or Facebook connection does
The provider's answer MUST be matched against every account's sign-ins for that provider, and the callback MUST do what
the table says. A return address given to `GET Login/{providerName}/Link` MUST be kept by the rules sign-in uses (see
SIGNIN-008); the pages that give one are Ways to sign in, where the player is brought back to `/Account?open=signin`,
and a tool's console pages, whose "Link Discord" brings the maker back to the console page it was pressed on.

| The provider's identity | What happens | Where the player lands |
|---|---|---|
| held by no account | connected to the player's account (see SIGNMETH-012) | the return address; without one, `/Account` with `linkResult` `Linked` |
| already held by the player's account | nothing changes | the return address; without one, `/Account` with `linkResult` `AlreadyLinked` |
| held by another account | nothing is connected, and the other account keeps it | `/Account` with `linkResult` `Conflict`, inviting a merge with the other account (see MERGE-003), the return address ignored |

#### Scenario: a tool console asks for Discord and gets it back
- **GIVEN** PlayerOne holds no Discord sign-in, and presses "Link Discord" on their tool's console
- **WHEN** they finish signing in with a Discord identity no account holds
- **THEN** that Discord identity is connected to PlayerOne's account
- **AND** they land back on their tool's console

#### Scenario: a Discord identity another account holds
- **GIVEN** PlayerOne's second account holds the Discord identity they sign in with
- **WHEN** they finish connecting Discord from Ways to sign in of their first account
- **THEN** nothing is connected to the first account
- **AND** they land on `/Account` with the invitation to merge (see SIGNMETH-006)

### Requirement: SIGNMETH-006 What `/Account` says after a connection
When the player comes back from a connection, `/Account` MUST show the message the table gives for it, once. A
`linkResult` in the address MUST open Ways to sign in for each of the three values, matched in exactly that letter case
(see ACCOUNT-020), and MUST NOT show a message by itself. A conflicting connection's landing, and a PIUGAME connection
another account holds (see SIGNMETH-008), MUST raise the invitation to merge with that account at the top of the page
(see MERGE-003).

| The connection, and its `linkResult` | Message |
|---|---|
| `Linked` | "Sign-in method connected" |
| `AlreadyLinked` | "This sign-in method is already connected to your account" |
| `Conflict` | "This sign-in method is connected to a different account" |
| none was just made | no message |

#### Scenario: back from a conflicting connection
- **GIVEN** PlayerOne is signed in, and the Discord account they connect is already another PIU Scores account's sign-in
- **WHEN** Discord sends them back
- **THEN** the page says "This sign-in method is connected to a different account"
- **AND** the invitation to merge shows at the top of the page with `Review and merge`

### Requirement: SIGNMETH-007 The Connect PIUGAME dialog
`Connect PIUGAME` MUST open a dialog titled "Connect PIUGAME" with empty username and password fields, a notice that
the username and password go straight to the official PIU site and are never stored, and `Cancel` and `Connect`
buttons. `Connect` MUST be unavailable while either field is blank or only spaces. While a connection runs, both
fields and both buttons MUST be unavailable. The password MUST be emptied after every attempt, whatever its outcome.
PIU Scores treats the PIUGAME password here as it does at an import (see IMPORT-014).

#### Scenario: a password left blank
- **GIVEN** PlayerOne has typed a PIUGAME username in the Connect PIUGAME dialog
- **WHEN** they leave the password field blank
- **THEN** `Connect` is unavailable

### Requirement: SIGNMETH-008 What a PIUGAME connection does
A PIUGAME connection MUST be checked against the official PIU site's Phoenix sign-in, and when the site accepts it,
its parts - the login id, letter case ignored, and each game card's number, as a PIUGAME sign-in reads them (see
SIGNIN-004) - MUST be matched against every account's PIUGAME sign-ins and handled as the table says. The dialog MUST
then close.

| The parts | What happens | Message |
|---|---|---|
| any part held by another account | nothing is connected, and the invitation to merge shows (see SIGNMETH-006) | "This sign-in method is connected to a different account" |
| every part already held by the player's account | nothing changes | "This sign-in method is already connected to your account" |
| otherwise | each part no account holds is connected to the player's account | "Sign-in method connected" |

#### Scenario: one game card already on another account
- **GIVEN** PlayerOne's second account holds one of the game cards on their PIUGAME login
- **WHEN** they connect that PIUGAME login from their first account
- **THEN** none of its parts is connected to the first account
- **AND** the invitation to merge shows at the top of the page

### Requirement: SIGNMETH-009 A PIUGAME connection that fails shows a message
A PIUGAME connection the official PIU site refuses, or whose connection to the site fails, MUST show a message, keep
the dialog open with the username kept and the password emptied, and connect nothing.

#### Scenario: a mistyped password
- **GIVEN** PlayerOne opened the Connect PIUGAME dialog
- **WHEN** they connect with a password the official PIU site refuses
- **THEN** a message shows and the dialog stays open
- **AND** no PIUGAME sign-in is connected

### Requirement: SIGNMETH-010 The only sign-in method cannot be disconnected
When the account holds one sign-in method, "Your only way in, so it can't be disconnected" MUST stand in place of its
Disconnect, and a disconnection of an account's only method MUST be refused and remove nothing, however many parts the
method has.

#### Scenario: PIUGAME alone, in three parts
- **GIVEN** PlayerTwo's account holds only a PIUGAME sign-in made of a login id and two game cards
- **WHEN** they open Ways to sign in
- **THEN** PIUGAME has no Disconnect, and reads "Your only way in, so it can't be disconnected"

### Requirement: SIGNMETH-011 Disconnecting a method asks first and removes every part of it
Disconnect MUST ask on the spot "Disconnect {method}?" with "You still sign in with {the other methods}.", and offer
Keep, which changes nothing, and Disconnect, which MUST remove every part of that method from the account, the
method's name matched in any letter case, leave the account's other methods as they are, say "Sign-in method
disconnected" and publish `ExternalLoginRemovedEvent` (see SIGNMETH-012). A disconnection of a method the account does
not hold MUST change nothing and publish nothing. Removing a method ends none of the sign-ins already made with it
(see SIGNIN-009).

#### Scenario: disconnecting PIUGAME
- **GIVEN** PlayerOne's account holds a Discord sign-in and a PIUGAME sign-in made of a login id and a game card
- **AND** they pressed Disconnect beside PIUGAME, which asks and says "You still sign in with Discord."
- **WHEN** they press Disconnect again
- **THEN** both PIUGAME parts are removed and the Discord sign-in stays
- **AND** the page says "Sign-in method disconnected"

### Requirement: SIGNMETH-012 What PIU Scores publishes when a method is connected or removed
PIU Scores MUST publish the events in the table, each naming the account and the method, and MUST NOT publish either
anywhere else: not for a PIUGAME sign-in, not for a PIUGAME connection made in Ways to sign in, and not when a merge,
its undo or the account purge moves or deletes sign-in methods. A Discord connection or disconnection settles the
account's Discord title roles (see ROLES-014).

| Event | Published when |
|---|---|
| `ExternalLoginAddedEvent` | a Discord, Google or Facebook identity is connected (see SIGNMETH-005); the first Discord, Google or Facebook sign-in creates an account (see SIGNIN-005); a Phoenix 2 official import connects a game card (see SIGNMETH-013), once per card |
| `ExternalLoginRemovedEvent` | a method is disconnected (see SIGNMETH-011) |

#### Scenario: Discord connected from the setting
- **GIVEN** PlayerOne holds no Discord sign-in
- **WHEN** they connect a Discord identity no account holds
- **THEN** `ExternalLoginAddedEvent` is published naming PlayerOne's account and Discord

### Requirement: SIGNMETH-013 A Phoenix 2 official import connects the game cards it reads
Each Phoenix 2 official import that reaches the player's game account MUST connect every game card number the
official PIU site lists for that login to the importing account as part of its PIUGAME sign-in, unless an account
already holds that card, which MUST keep it. An official import on any other mix MUST connect nothing.

#### Scenario: a first Phoenix 2 import
- **GIVEN** PlayerThree signs in with Discord only, and their PIUGAME login lists one game card no account holds
- **WHEN** their Phoenix 2 official import runs
- **THEN** their Ways to sign in shows `PIUGAME` connected beside `Discord`
