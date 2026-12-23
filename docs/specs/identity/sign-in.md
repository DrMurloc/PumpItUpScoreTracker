---
prefix: SIGNIN
claims:
  routes: [/PiuGameLogin]
  api: [GET Login/{providerName}, GET Login/{providerName}/Callback, GET Login/PiuGame, POST Login/PiuGame, GET Logout, GET Logout/Refresh]
  events: [UserCreatedEvent]
---
# Sign-in - signing in with Discord, Google or PIUGAME, and signing out

## Purpose

A visitor signs in to PIU Scores with Discord, with Google, or with their PIUGAME username and password, which PIU
Scores checks against the official PIU site. There is no sign-up form and no site password: the first sign-in with a
method no account holds creates a private account and takes the new player to `/Setup`. A sign-in lasts 30 days in
that browser and is renewed by later visits; signing out ends it. A page that needs a signed-in player can send a
visitor to sign in and bring them back to it afterwards. Facebook sign-in still works at its address, but no page
offers it. This spec says what PIU Scores sends to and keeps from each sign-in, what happens when one is cancelled or
fails, how long a sign-in lasts and what ends it. How Discord, Google, Facebook and the official PIU site run their
own sign-in is not described here; the Welcome page that shows the sign-in buttons (see WELCOME-004), the setup step
(see SETUP-001), the sign-in methods on `/Account`, merging accounts and deleting an account have their own specs.

## Requirements

### Requirement: SIGNIN-001 Three ways to sign in, and no sign-up form
PIU Scores MUST offer the sign-in methods in the table and no other, and MUST NOT have a sign-up form or a site
password: an account is made by its first sign-in (see SIGNIN-005). A method name in a sign-in address other than
those in the table MUST be answered `400` and sign no one in, and a name from the table in another letter case MUST
sign no one in either.

| Method | Where it starts | Offered on a page |
|---|---|---|
| Discord | `GET Login/Discord` | yes |
| Google | `GET Login/Google` | yes |
| PIUGAME | the form at `/PiuGameLogin`, posting to `POST Login/PiuGame`; `GET Login/PiuGame` sends the visitor to the form | yes |
| Facebook | `GET Login/Facebook` | no: accepted at its address, and kept on the accounts that hold it |

#### Scenario: a method PIU Scores does not have
- **GIVEN** a visitor who is not signed in
- **WHEN** they open `GET Login/Twitter`
- **THEN** the answer is `400`
- **AND** no one is signed in

### Requirement: SIGNIN-002 A Discord, Google or Facebook sign-in, and what PIU Scores keeps from it
Starting a Discord, Google or Facebook sign-in MUST hand the visitor to that provider, and the provider's answer,
unless the sign-in was cancelled or failed (see SIGNIN-013), MUST come back to `GET Login/{providerName}/Callback`,
which MUST read it as the table says. An answer that carries a provider identity an account holds MUST sign the
visitor in to that account and send them to their return address (see SIGNIN-008), or to the home page when there is
none; one no account holds MUST create an account (see SIGNIN-005). A callback reached with no answer from the
provider - opened directly, say - MUST be answered `400` and sign no one in.

| The provider's answer | What PIU Scores does with it |
|---|---|
| the provider's identifier for the person | matched against the accounts' sign-ins for that provider; a new account keeps it as its sign-in |
| the provider's name for the person | a new account's username; `Unknown Name` when the answer carries none; an existing account's username is left as it is |
| everything else the provider sends (an email address among it) | dropped, never stored |

#### Scenario: a returning Discord player
- **GIVEN** PlayerOne's account holds a Discord sign-in, and their username is "PlayerOne"
- **WHEN** they finish signing in with Discord under the Discord name "P1-Renamed"
- **THEN** they are signed in to PlayerOne's account and land on the home page
- **AND** their username is still "PlayerOne"

### Requirement: SIGNIN-003 The PIUGAME sign-in form
`/PiuGameLogin`, titled "PIUGAME Login", MUST show a username field, a password field and a Log In button, with a
notice that the username and password are sent directly to the official PIU site and never stored, and MUST post what
is typed to `POST Login/PiuGame` with the visitor's return address (see SIGNIN-008). Pressing Log In MUST disable the
fields and the button and show a working indicator while the sign-in runs. PIU Scores treats the PIUGAME password
here as it does at an import (see IMPORT-014).

#### Scenario: the form while it signs in
- **GIVEN** a visitor on `/PiuGameLogin` has typed a PIUGAME username and password
- **WHEN** they press Log In
- **THEN** the fields and the button are disabled and a working indicator shows until the answer arrives

### Requirement: SIGNIN-004 A PIUGAME sign-in, and what PIU Scores keeps from it
A PIUGAME sign-in MUST be checked against the official PIU site's Phoenix sign-in, and when the site accepts it, MUST
sign the visitor in to the account that holds that PIUGAME sign-in, replacing whatever account the browser was signed
in to, and MUST create a private account on first use (see SIGNIN-005). PIU Scores MUST read the official site's
account as the table says. An existing account goes to its return address (see SIGNIN-008), or to the home page when
there is none.

| The official site's account | What PIU Scores does with it |
|---|---|
| the login id the visitor typed, letter case and surrounding spaces ignored | part of the account's PIUGAME sign-in |
| each game card's number | part of the account's PIUGAME sign-in, connected unless another account already holds it |
| the profile name | a new account's username and its game tag; an existing account's are left as they are |
| the avatar | copied into PIU Scores' own images and worn by a new account; the default avatar when it cannot be read; an existing account's avatar is left as it is |
| the password | sent to the official site for this sign-in alone, and never stored |

#### Scenario: a first PIUGAME sign-in
- **GIVEN** no account holds the PIUGAME login of a visitor whose profile name on the official site is "STEPPER"
- **WHEN** they sign in with PIUGAME
- **THEN** a private account is created whose username and game tag are both "STEPPER"
- **AND** they land on `/Setup`

### Requirement: SIGNIN-005 A sign-in no account holds creates a private account
A sign-in whose identity no account holds MUST create a new account, MUST publish `UserCreatedEvent` naming it, and
MUST send the new player to `/Setup` with `from` naming the method they signed in with and carrying their return
address (see SIGNIN-008). The new account MUST start as the table says; everything else about it is asked on
`/Setup` (see SETUP-002). Being private limits who may see the new player (see VISIBLE-002).

| | A new Discord, Google or Facebook account | A new PIUGAME account |
|---|---|---|
| Username | the provider's name (see SIGNIN-002) | the profile name (see SIGNIN-004) |
| Public | off | off |
| Game tag | none | the profile name |
| Avatar | the default avatar | the PIUGAME avatar, or the default one |
| Country | none | none |

| `UserCreatedEvent` field | Carries |
|---|---|
| `UserId` | the new account |

#### Scenario: a first Google sign-in
- **GIVEN** no account holds the Google identity of a visitor whose Google name is "Sam Example"
- **WHEN** they finish signing in with Google
- **THEN** a private account named "Sam Example" with no game tag is created
- **AND** they land on `/Setup?from=Google`

### Requirement: SIGNIN-006 A failed PIUGAME sign-in goes back to the form
A failed PIUGAME sign-in MUST send the visitor back to `/PiuGameLogin` with a message, keeping their return address,
and MUST sign no one in and create no account. A blank username or password MUST fail this way without the official
site being asked.

#### Scenario: a mistyped password
- **GIVEN** a visitor reached `/PiuGameLogin` from a page that asked them to sign in and come back to `/CommunityTools`
- **WHEN** they sign in with a password the official site refuses
- **THEN** they are back on `/PiuGameLogin` with a message, still carrying `/CommunityTools` as their return address
- **AND** no one is signed in

### Requirement: SIGNIN-007 Signing in replaces the browser's sign-in
Every successful sign-in MUST sign the browser in to the account it resolves to, replacing whatever account the
browser was signed in to before. Signing in also forgets the language the browser remembered, as LANG-005 states.

#### Scenario: signing in as someone else
- **GIVEN** a browser is signed in to PlayerOne's account
- **WHEN** PlayerTwo signs in with Google in that browser
- **THEN** the browser is signed in to PlayerTwo's account, and no longer to PlayerOne's

### Requirement: SIGNIN-008 Sending a visitor to sign in and back
The pages in the first table MUST send a visitor who is not signed in to `/Login` with their return address
(`returnUrl`); every other page's sign-in link MUST go to `/Login` with none, and a visitor who follows it lands on
the home page once signed in, or on `/Setup` when the sign-in made their account (see SIGNIN-005). A return address
MUST be kept only when the second table keeps it, and a kept one MUST travel through every sign-in method, a
cancelled or failed attempt and `/Setup` (see SIGNIN-005, SIGNIN-006, SIGNIN-013), and the visitor MUST land on it
once signed in; `GET Login/PiuGame` MUST carry none to the form. A visitor who opens `/Login` or `/Welcome` while
already signed in MUST be sent straight to its return address, or to the home page when there is none.

| Page | Return address it sends |
|---|---|
| `/CommunityTools` | `/CommunityTools` |
| `/CommunityTools/Invite/{code}`, from its "Sign in to continue" button only: the page itself opens for anyone (see TOOLDIR-014) | that invite's address |
| `/Developers` | `/Developers` |
| a tool's console (`/Developers/{toolId}` and the pages under it) | the console page the visitor opened |

| Return address | Kept |
|---|---|
| a path on PIU Scores, starting with a single `/` | yes, with its query string |
| a full address, a path starting `//` or `/\`, or anything not starting with `/` | no |
| anything carrying a control character | no |
| `/Login`, `/Welcome`, `/PiuGameLogin`, `/Setup` or a path under one of them, letter case ignored | no |

#### Scenario: an invite link survives the sign-in
- **GIVEN** a visitor who is not signed in opens `/CommunityTools/Invite/{code}` for a tool and presses "Sign in to continue"
- **WHEN** they sign in with Discord, whose identity PlayerThree's account holds
- **THEN** they land back on that invite's address

#### Scenario: an address on another site is dropped
- **GIVEN** a visitor opens `/Login?returnUrl=https://elsewhere.example.com/`
- **WHEN** they sign in with Google, whose identity PlayerOne's account holds
- **THEN** they land on the home page

### Requirement: SIGNIN-009 A sign-in lasts 30 days and is renewed by later visits
A sign-in MUST last 30 days in the browser it was made in, closing the browser included, and MUST be renewed by later
visits. Signing out MUST end that browser's sign-in only (see SIGNIN-011), and removing a sign-in method (see
SIGNMETH-011) MUST NOT end sign-ins already made with it.

#### Scenario: a player who comes back every week
- **GIVEN** PlayerOne signed in on 2026-11-01 and visits PIU Scores every week
- **WHEN** they open PIU Scores on 2026-12-20
- **THEN** they are still signed in

### Requirement: SIGNIN-010 What ends every sign-in an account has
The events in the table MUST end every sign-in their account holds, on every browser, and a browser whose sign-in has
ended MUST be treated as not signed in until it signs in again.

| Event | Account whose sign-ins end |
|---|---|
| the player schedules their account for deletion (see DELDATA-013) | that account |
| a merge keeps another account (see MERGE-011) | the account not kept |
| the maintainer locks or unlocks the account (see ACCOUNT-016) | that account |

#### Scenario: deletion signs out the other devices
- **GIVEN** PlayerOne is signed in on a phone and a laptop
- **WHEN** they schedule their account for deletion on the laptop
- **THEN** the phone's sign-in has ended too
- **AND** the phone must sign in again to reach PlayerOne's account

### Requirement: SIGNIN-011 Signing out
Signing out MUST be a link to `/Logout`, which MUST sign the visitor out and return them to `/Login`. Signing out
also forgets the language the browser remembered, as LANG-005 states. The avatar menu (see NAV-009) and the Account
page's Logout button MUST link to it.

#### Scenario: Logout from the avatar menu
- **GIVEN** PlayerOne is signed in
- **WHEN** they choose Logout from the avatar menu
- **THEN** they are signed out and land on `/Login`

### Requirement: SIGNIN-012 A sign-in carries the profile as it was when it was made
A sign-in MUST carry the account's username, Public setting, game tag, avatar and country as they stood when it was
made, and a page that shows the signed-in player's own username or Public setting from their sign-in - the chart
comment box's posting line and the Account page's profile among them - MUST show that copy. `GET Logout/Refresh` MUST
re-make the browser's sign-in from the account as it stands, and MUST answer `400` when the browser is not signed in.
Saving the username, country or Public setting on `/Account` or `/Setup`, and pinning an avatar or going Back to Auto,
MUST refresh the sign-in of the browser they are made in, from the next page it loads; any other browser MUST keep
its older copy until it signs in again or makes one of those saves itself.

#### Scenario: a rename made on another device
- **GIVEN** PlayerOne is signed in on a phone and a laptop as "PlayerOne"
- **WHEN** they change their username to "StepQueen" on `/Account` on the laptop
- **THEN** on the next page the laptop loads, the chart comment box says it posts as "StepQueen"
- **AND** on the phone the chart comment box still says it posts as "PlayerOne"

### Requirement: SIGNIN-013 A cancelled or failed Discord, Google or Facebook sign-in goes back to `/Login`
A Discord, Google or Facebook sign-in that the visitor cancels, that the provider refuses, or that fails in any other
way MUST send the visitor back to `/Login` with the table's message on the sign-in card (see WELCOME-004), keeping
their return address (see SIGNIN-008) unless the provider's answer has lost it, and MUST sign no one in and create no
account. A signed-in player who was connecting a method (see SIGNMETH-004) or proving an account (see MERGE-005) MUST
stay signed in as they were, with nothing connected or proven, and MUST be sent on from `/Login`, with no message, to
their return address, or to the Sign-In Methods tab when a connection carried none.

| What happened | The message |
|---|---|
| the visitor cancelled, or the provider refused them | "You're not signed in." |
| anything else went wrong: the provider could not be reached, say | "That sign-in didn't work. Try again." |

#### Scenario: cancelling at Discord
- **GIVEN** a visitor on `/Login?returnUrl=/CommunityTools` pressed Log In With Discord
- **WHEN** they cancel on Discord's page
- **THEN** they are back on `/Login`, still carrying `/CommunityTools` as their return address
- **AND** the sign-in card says "You're not signed in."
- **AND** no one is signed in and no account is created

#### Scenario: Google cannot be reached
- **GIVEN** a visitor on `/Login?returnUrl=/Developers` pressed Log In With Google and agreed on Google's page
- **WHEN** PIU Scores cannot reach Google to finish the sign-in
- **THEN** they are back on `/Login`, still carrying `/Developers` as their return address
- **AND** the sign-in card says "That sign-in didn't work. Try again."
- **AND** no one is signed in and no account is created

#### Scenario: cancelling a connection
- **GIVEN** PlayerOne pressed Connect Discord on the Sign-In Methods tab
- **WHEN** they cancel on Discord's page
- **THEN** they are back on the Sign-In Methods tab, still signed in to PlayerOne's account
- **AND** no Discord sign-in is connected
