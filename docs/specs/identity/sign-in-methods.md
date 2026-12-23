---
prefix: SIGNMETH
claims:
  api: [GET Login/{providerName}/Link, GET Login/{providerName}/Link/Callback]
  events: [ExternalLoginAddedEvent, ExternalLoginRemovedEvent]
---
# Sign-in methods - connecting and disconnecting the ways you sign in

## Purpose

One account can be signed in to with several sign-in methods. The Sign-In Methods tab on `/Account` lists the
methods a signed-in player has connected, connects Discord, Google or PIUGAME, and disconnects any method but the
last one. A method that another account already holds is never moved: connecting it raises the invitation to merge
the two accounts instead (see MERGE-003). A Facebook sign-in an account already holds is listed and can be
disconnected, but Facebook is never offered. A Phoenix 2 official import also connects the game cards it reads. This
spec says what the tab shows, what connecting and disconnecting do, and what PIU Scores publishes when a method is
connected or removed. How Discord, Google, Facebook and the official PIU site run their own sign-in is not described
here. Signing in itself, the merge (which moves every sign-in method of the account not kept to the account kept,
see MERGE-010), the Account page's other tabs and the Discord title roles that follow a Discord connection have their
own specs.

## Requirements

### Requirement: SIGNMETH-001 The tab lists each connected method once
The Sign-In Methods tab (opened as ACCOUNT-002 says) MUST open with the line "You can sign in to your account with
any connected method" and MUST list each sign-in method the player's account holds once, however many parts it has,
in alphabetical order of the method's name, each with its icon and label from the table and a Disconnect button.
The list MUST be read again after every disconnection and every PIUGAME connection the official PIU site accepts.

| Method | Label | Icon |
|---|---|---|
| Discord | `Discord` | the Discord mark |
| Facebook | `Facebook` | the Facebook mark |
| Google | `Google` | the Google mark |
| PIUGAME | `PIUGAME` | a sign-in symbol |

#### Scenario: a PIUGAME sign-in with several parts
- **GIVEN** PlayerOne's account holds a Discord sign-in and a PIUGAME sign-in made of a login id and two game cards
- **WHEN** they open `/Account?tab=signin`
- **THEN** the tab lists two rows, `Discord` then `PIUGAME`, each with a Disconnect button

### Requirement: SIGNMETH-002 A PIUGAME-only account is told to connect a backup
When every sign-in method the account holds is PIUGAME, the tab MUST show, above the list, a warning that PIUGAME
sign-ins depend on the official PIU site being reachable and that a backup sign-in method should be connected. An
account holding any other method MUST NOT see it.

#### Scenario: a player who only signs in with PIUGAME
- **GIVEN** PlayerTwo's account holds only a PIUGAME sign-in
- **WHEN** they open the Sign-In Methods tab
- **THEN** the warning to connect a backup sign-in method shows above the list

### Requirement: SIGNMETH-003 The connect buttons and Merge another account
Below the list the tab MUST show the buttons in the table, in that order, each only when its condition holds, and
MUST NOT offer Facebook; a Facebook connection MUST still be accepted at `GET Login/Facebook/Link` when that address
is opened directly (see SIGNMETH-004).

| Button | Shown when | What it does |
|---|---|---|
| `Connect Discord` | the account holds no Discord sign-in | opens `GET Login/Discord/Link` |
| `Connect Google` | the account holds no Google sign-in | opens `GET Login/Google/Link` |
| `Connect PIUGAME` | the account holds no PIUGAME sign-in | opens the Connect PIUGAME dialog (see SIGNMETH-007) |
| `Merge another account` | always | opens `/Account/Merge` |

#### Scenario: an account with Discord connected
- **GIVEN** PlayerOne's account holds only a Discord sign-in
- **WHEN** they open the Sign-In Methods tab
- **THEN** the buttons read `Connect Google`, `Connect PIUGAME` and `Merge another account`

### Requirement: SIGNMETH-004 Connecting Discord, Google or Facebook keeps the player signed in
`GET Login/{providerName}/Link` MUST hand a signed-in player to that provider and, unless the connection is cancelled
or fails (see SIGNIN-013), bring its answer back to `GET Login/{providerName}/Link/Callback`, and the player MUST
stay signed in to their own account throughout: a connection never signs the browser in to another account. Both
addresses MUST make the checks in the table, in the table's order, before anything is connected, and MUST answer as
it says when one fails.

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
The provider's answer MUST be matched against every account's sign-ins for that provider, and the callback MUST do
what the table says. A return address given to `GET Login/{providerName}/Link` MUST be kept by the rules sign-in uses
(see SIGNIN-008); the pages that give one are a tool's console pages, whose "Link Discord" brings the maker back to
the console page it was pressed on.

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
- **WHEN** they finish connecting Discord from the Sign-In Methods tab of their first account
- **THEN** nothing is connected to the first account
- **AND** they land on `/Account` with the invitation to merge (see SIGNMETH-006)

### Requirement: SIGNMETH-006 What `/Account` says after a connection
`/Account` MUST show the message the table gives for its `linkResult`, the value matched in exactly that letter case,
and for each of the three values MUST open on the Sign-In Methods tab (see ACCOUNT-002). A conflicting connection's
landing, and a PIUGAME connection another account holds (see SIGNMETH-008), MUST raise the invitation to merge with that account above the tabs (see MERGE-003).

| `linkResult` | Message |
|---|---|
| `Linked` | "Sign-in method connected" |
| `AlreadyLinked` | "This sign-in method is already connected to your account" |
| `Conflict` | "This sign-in method is connected to a different account" |
| any other value, or none | no message |

#### Scenario: back from a conflicting connection
- **GIVEN** PlayerOne is signed in, and the Discord account they connect is already another PIU Scores account's sign-in
- **WHEN** Discord sends them back
- **THEN** the page says "This sign-in method is connected to a different account"
- **AND** the invitation to merge shows above the tabs with `Review and merge`

### Requirement: SIGNMETH-007 The Connect PIUGAME dialog
`Connect PIUGAME` MUST open a dialog titled "Connect PIUGAME" with empty username and password fields, a notice that
the username and password are sent directly to the official PIU site and never stored, and `Cancel` and `Connect`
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
- **AND** the invitation to merge shows above the tabs

### Requirement: SIGNMETH-009 A PIUGAME connection that fails shows a message
A PIUGAME connection the official PIU site refuses, or whose connection to the site fails, MUST show a message, keep
the dialog open with the username kept and the password emptied, and connect nothing.

#### Scenario: a mistyped password
- **GIVEN** PlayerOne opened the Connect PIUGAME dialog
- **WHEN** they connect with a password the official PIU site refuses
- **THEN** a message shows and the dialog stays open
- **AND** no PIUGAME sign-in is connected

### Requirement: SIGNMETH-010 The only sign-in method cannot be disconnected
When the account holds one sign-in method, its Disconnect button MUST be unavailable, with the tip "This is your only
sign-in method and cannot be disconnected", and a disconnection of an account's only method MUST be refused and
remove nothing, however many parts the method has.

#### Scenario: PIUGAME alone, in three parts
- **GIVEN** PlayerTwo's account holds only a PIUGAME sign-in made of a login id and two game cards
- **WHEN** they open the Sign-In Methods tab
- **THEN** the PIUGAME row's Disconnect button is unavailable

### Requirement: SIGNMETH-011 Disconnecting a method asks first and removes every part of it
Disconnect MUST open the dialog in the table, and `Confirm` MUST remove every part of that method from the account,
the method's name matched in any letter case, leave the account's other methods as they are, say "Sign-in method
disconnected" and publish `ExternalLoginRemovedEvent` (see SIGNMETH-012). A disconnection of a method the account
does not hold MUST change nothing and publish nothing. Removing a method ends none of the sign-ins already made with
it (see SIGNIN-009).

| In the dialog | It shows |
|---|---|
| Title | "Disconnect Sign-In Method" |
| Text | "You will no longer be able to sign in with this method", then in brackets the method's name as the account holds it: `(PiuGame)` for PIUGAME |
| Buttons | `Cancel` and `Confirm` |

#### Scenario: disconnecting PIUGAME
- **GIVEN** PlayerOne's account holds a Discord sign-in and a PIUGAME sign-in made of a login id and a game card
- **AND** they pressed Disconnect on the PIUGAME row
- **WHEN** they press `Confirm`
- **THEN** both PIUGAME parts are removed and the Discord sign-in stays
- **AND** the page says "Sign-in method disconnected"

### Requirement: SIGNMETH-012 What PIU Scores publishes when a method is connected or removed
PIU Scores MUST publish the events in the table, each naming the account and the method, and MUST NOT publish either
anywhere else: not for a PIUGAME sign-in, not for a PIUGAME connection made on the Sign-In Methods tab, and not when
a merge, its undo or the account purge moves or deletes sign-in methods. A Discord connection or disconnection
settles the account's Discord title roles (see ROLES-014).

| Event | Published when |
|---|---|
| `ExternalLoginAddedEvent` | a Discord, Google or Facebook identity is connected (see SIGNMETH-005); the first Discord, Google or Facebook sign-in creates an account (see SIGNIN-005); a Phoenix 2 official import connects a game card (see SIGNMETH-013), once per card |
| `ExternalLoginRemovedEvent` | a method is disconnected (see SIGNMETH-011) |

#### Scenario: Discord connected from the tab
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
- **THEN** their Sign-In Methods tab lists `PIUGAME` beside `Discord`
