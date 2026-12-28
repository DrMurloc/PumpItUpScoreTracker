---
prefix: SETUP
claims:
  routes: [/Setup]
---
# Set up your account - between first sign-in and your home page

## Purpose

PIU Scores has no sign-up form and no site password: an account is made by its first sign-in with Discord, Google
or PIUGAME (see SIGNIN-001, SIGNIN-005), and that first sign-in lands the new player on `/Setup`. The page asks five
things - username, Language, country, mix and whether the profile is public - each saved the moment it is changed,
and asks a player whose game tag another account carries whether that account is theirs. Continue then takes the
player to their home page, or back to the page they signed up from. This spec says what the page shows, what each
field saves and where Continue goes; how the language and the mix in view are decided, how the page is themed, what
the sign-in carries, who may see a public player (see VISIBLE-002), which tools may read a player (see SHARE-001)
and what a profile save does to the player's memberships of World and of places (see CMTY-012, PLACE-003) are
stated by their own specs.

## Requirements

### Requirement: SETUP-001 `/Setup` is for signed-in players, and only a new account is sent there
A visitor who is not signed in and opens `/Setup` MUST be sent to `/Login`, with no return address, and a signed-in
player MUST be able to open `/Setup` at any time. The sign-in that creates an account MUST land on `/Setup` (see
SIGNIN-005), and a later sign-in MUST NOT land there, whether or not the player pressed Continue. Once a player is on
`/Setup`, its Language field (see LANG-007) and a merge opened from its invitation that keeps their account (see
SETUP-008) MUST bring them back to it; other pages MUST NOT send a player to `/Setup`.

#### Scenario: a visitor who is not signed in
- **GIVEN** a visitor who is not signed in
- **WHEN** they open `/Setup`
- **THEN** they are sent to `/Login`

#### Scenario: leaving setup unfinished
- **GIVEN** PlayerOne's new account landed on `/Setup`, and they opened `/Charts` without pressing Continue and signed out
- **WHEN** they sign in again the next day
- **THEN** they land on the home page, not on `/Setup`

### Requirement: SETUP-002 Five fields, each saved when it is changed
The page MUST be titled "Set up your account" and MUST show the steps "Sign in" (done), "Set up your account" (the
step now) and "Build your home page", the heading "Welcome to PIU Scores" under "One minute, then you're in", the line
"A few things worth getting right up front — everything after this is tuned to them. All of it is changeable later in
your account.", then the fields in the table and Continue. There MUST be no other field but the state (see SETUP-011),
no skip link and no save button: each field MUST be saved as soon as it is changed, so a player who leaves the page
keeps every field they changed. Each save of the username, the country, the state or Public MUST write the username and
Public as the page holds them, and the country and the state only when one of them is what was picked: a save of the
username or Public MUST leave both as the account has them. Such a save MUST refresh this browser's sign-in (see
SIGNIN-012) and announce the saved account (see ACCOUNT-006), and while it is under way every field and Continue MUST be
unavailable.

| Field | Starts on | Rules |
|---|---|---|
| Username | the username this browser's sign-in carries (see SIGNIN-012) | SETUP-003, SETUP-004 |
| Language | the saved Language, or `Automatic` | LANG-007; no message of its own, the page coming back in the language is the answer |
| Country — optional | the country this browser's sign-in carries, or "Not set" | SETUP-005 |
| Current mix | the mix saved on the account when it is one of SETUP-006's five, or Phoenix 2 | SETUP-006 |
| Public profile | the Public setting this browser's sign-in carries: off for a new account (see SIGNIN-005) | SETUP-007 |

#### Scenario: a country set in another browser
- **GIVEN** PlayerTwo has `/Setup` open with no country, and set their country to Peru in another browser after that
- **WHEN** they change the username on `/Setup`
- **THEN** their account has the new username, and its country is still Peru

#### Scenario: a player who changes only the country
- **GIVEN** PlayerTwo is on `/Setup` with no country
- **WHEN** they pick Peru in the Country field and close the browser without pressing Continue
- **THEN** their account's country is Peru

### Requirement: SETUP-003 The username says where it was filled in from
The Username field MUST hold its starting username under the help line "This is the name other players see — on
leaderboards, in communities, and on tier lists. Most people use their game tag." When the `from` the page was opened
with names a sign-in method in the table, letter case ignored, the label MUST carry the chip "filled in from {0}"
with the name the table gives; any other `from`, or none, MUST show no chip and MUST NOT print the value it was given.

| `from` | The chip names |
|---|---|
| `Discord` | Discord |
| `Google` | Google |
| `Facebook` | Facebook |
| `PiuGame` | PIUGAME |

#### Scenario: a first Google sign-in
- **GIVEN** a new account named "Sam Example" made by a Google sign-in
- **WHEN** it lands on `/Setup?from=Google`
- **THEN** the Username field holds "Sam Example" with the chip "filled in from Google"

#### Scenario: an unknown method
- **GIVEN** PlayerThree is signed in
- **WHEN** they open `/Setup?from=Myspace`
- **THEN** the Username field shows no chip
- **AND** the page does not show "Myspace"

### Requirement: SETUP-004 A username is saved when the field is left
A change to the Username field MUST be saved when the field is left, with the spaces at either end removed, and the
page MUST say "Username saved". The field MUST take up to 100 characters. A username left blank or made only of
spaces MUST NOT be saved: the page MUST say "Enter a username" and put back the username the field started on when
the page was opened. A value identical to the username the field already held MUST save nothing and say nothing; one
that differs only in letter case is a change. For a content-locked account (see ACCOUNT-016) the field MUST stay
available on `/Setup`, but a change of username other than of its letter case MUST NOT be saved (see ACCOUNT-004),
and the refused save MUST fail the page as a failure inside its live connection does (see PAGE-008).

#### Scenario: a new username
- **GIVEN** PlayerFour's account is named "Sam Example"
- **WHEN** they type "  StepQueen  " in the Username field on `/Setup` and leave it
- **THEN** their username is "StepQueen"
- **AND** the page says "Username saved"

#### Scenario: a blank username
- **GIVEN** PlayerFour opened `/Setup` with the username "Sam Example"
- **WHEN** they clear the Username field and leave it
- **THEN** the page says "Enter a username"
- **AND** the field holds "Sam Example" and their username is unchanged

### Requirement: SETUP-005 The country is optional and picked from the site's list
The Country field MUST be labelled "Country — optional" and MUST list "Not set" first, then the site's countries by
name, in name order with letter case ignored, and no flags. Picking a country MUST save it and say "Country saved";
picking "Not set" MUST leave the account with no country and say "Country cleared".

#### Scenario: clearing the country
- **GIVEN** PlayerFive's country is Chile
- **WHEN** they pick "Not set" in the Country field on `/Setup`
- **THEN** their account has no country
- **AND** the page says "Country cleared"

### Requirement: SETUP-011 The state is asked under the United States
While the country is the United States of America, the page MUST show a sixth field, "State — optional", right under
Country, listing "Not set" first, then the 50 states and the District of Columbia by name, saved with the country, the
username and Public. Picking a state MUST save it and say "State saved"; picking "Not set" MUST leave the account with
no state and say "State cleared". With any other country, or none, the field MUST NOT be shown.

#### Scenario: a new player from Oregon
- **GIVEN** PlayerEleven is on `/Setup` with no country
- **WHEN** they pick the United States of America, then Oregon in the State field that appears
- **THEN** their account's country is the United States of America and its state is Oregon

### Requirement: SETUP-006 The mix is one of the five themed mixes, Phoenix 2 unless the account chose
The Current mix field MUST offer one button for each of XX, Phoenix, Phoenix 2, Rise and Rise Arcade, in that order,
under the help line "Sets what the whole site shows you. Switch it any time from the mix pill in the top bar.", with
the chosen one pressed. It MUST start on the mix saved on the account when that is one of the five, and on Phoenix 2
otherwise, whatever this browser last picked. Pressing another mix MUST save it on the account at once, MUST say "Mix
set to {0}" with the mix's name and MUST NOT reload the page; how the page's colors follow it is stated by THEME-004.

#### Scenario: an account that has never chosen a mix
- **GIVEN** PlayerSix's account has no saved mix, and this browser last picked XX before they signed up
- **WHEN** their new account lands on `/Setup`
- **THEN** Phoenix 2 is the pressed mix

#### Scenario: picking a mix
- **GIVEN** PlayerSix is on `/Setup` with Phoenix 2 pressed
- **WHEN** they press XX
- **THEN** XX is saved on their account
- **AND** the page says "Mix set to XX" without reloading

### Requirement: SETUP-007 Public profile saves on one press, and sharing with all tools follows it
The Public profile switch MUST show whether the profile is public, starting as SETUP-002 says, with the line "On —
your scores show on leaderboards and in communities" or "Off — only you can see your scores". A press MUST save the other setting at once, with no
dialog, and MUST say "Your profile is public" or "Your profile is private". Making the profile public on `/Setup`
MUST turn sharing with all tools on, and making it private there MUST turn it off, which decides which tools may read
the player (see SHARE-001); the profile decides who may see the player (see VISIBLE-002).

#### Scenario: going public during setup
- **GIVEN** PlayerSeven's new account is private and not shared with all tools
- **WHEN** they press the Public profile switch on `/Setup`
- **THEN** their account is public and shared with all tools
- **AND** the page says "Your profile is public"

### Requirement: SETUP-008 A game tag another account carries brings an invitation to merge
When the account has a game tag, as this browser's sign-in carries it (see SIGNIN-012), and another account carries
the same game tag, the page MUST show, above the fields, "An account with game tag {0} already exists, is that you?"
with the game tag, and a "Review and merge" link that opens the merge on that other account (see MERGE-002), carrying
this `/Setup` address back, with its `from` when that names a method of SETUP-003 and its return address when
SIGNIN-008 keeps it. The invitation MUST NOT name or show the other account, and MUST NOT send the player anywhere on
its own. When several other accounts carry the tag, the link MUST lead to the same one of them every time the page is
opened. An account with no game tag MUST NOT be asked, and when the lookup fails the page MUST show no invitation and
work as before. Where a merge leaves the player is stated by MERGE-012.

#### Scenario: a PIUGAME tag another account carries
- **GIVEN** a new PIUGAME account with game tag "STEPFOX", and PlayerEight's older account also carries "STEPFOX"
- **WHEN** the new account lands on `/Setup?from=PiuGame`
- **THEN** the page says "An account with game tag STEPFOX already exists, is that you?"
- **AND** "Review and merge" leads to `/Account/Merge` for PlayerEight's account, returning to `/Setup?from=PiuGame`
- **AND** the page does not show PlayerEight's username

#### Scenario: a tag nobody else carries
- **GIVEN** a new PIUGAME account with game tag "LONEWOLF", which no other account carries
- **WHEN** it lands on `/Setup?from=PiuGame`
- **THEN** the page shows no invitation

### Requirement: SETUP-009 Continue takes the player on with the chosen mix in view
Pressing Continue MUST make every field and Continue unavailable and MUST go through `GET Mix/Set` with the chosen
mix, so that mix is saved on the account and remembered in this browser (see CURMIX-003), and on to the return
address `/Setup` carries when SIGNIN-008 keeps it, or to the home page when there is none. The table gives what the
page says in each case.

| `/Setup` carries a kept return address | Under Continue | Continue reads, once pressed |
|---|---|---|
| no | "Next: your home page — a board of widgets you pick. We'll start you with a good default and you can rearrange it from there." | "Opening your home page…" |
| yes | nothing | "Loading..." |

#### Scenario: signing up from a page
- **GIVEN** a new account landed on `/Setup?from=Discord&returnUrl=%2FCommunityTools`
- **WHEN** they press Continue
- **THEN** they land on `/CommunityTools`

#### Scenario: setup left on Phoenix 2
- **GIVEN** a new account on `/Setup` with no return address, Phoenix 2 pressed, and a browser that last picked XX
- **WHEN** they press Continue
- **THEN** they land on the home page with Phoenix 2 as the mix in view

### Requirement: SETUP-010 Opening `/Setup` retires the community tools notice
Opening `/Setup` signed in MUST mark the notice "Community tools can now use your scores" (see SHARE-013) as seen
for that player, so the notice MUST NOT be shown on `/Setup` nor on any page after it.

#### Scenario: a new account never sees the notice
- **GIVEN** a new account that has never seen the notice "Community tools can now use your scores" landed on `/Setup`
- **WHEN** it opens the home page
- **THEN** no "Community tools can now use your scores" notice shows
