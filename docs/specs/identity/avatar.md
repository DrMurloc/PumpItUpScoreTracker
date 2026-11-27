---
prefix: AVATAR
---
# Avatar - wearing your PIUGAME avatar or one you choose

## Purpose

Every account wears one avatar, and it is the picture PIU Scores shows for that player everywhere: the app bar, the
player page, leaderboards, search and the Discord cards. While the avatar is on Auto it follows the player's PIUGAME
profile, and each official import picks up whatever picture the profile wears; a player can instead pin an avatar of
their own choice from the catalog of avatars the official site publishes, and Back to Auto returns them to the picture
their last import found. The avatar is managed on the Account page's Profile tab. How an import reads the avatar off
the official PIU site is the official import's own rule, and the official site's behavior is not described here.

## Requirements

### Requirement: AVATAR-001 An avatar is Auto or Pinned, and starts on Auto
Every account MUST be in exactly one of the two avatar states below, and a new account (see SIGNIN-005) MUST start
on Auto. A new account MUST wear the default avatar - Azura's Phoenix picture - except one created by signing in with
PIUGAME, which MUST wear the avatar its PIUGAME account wears when that avatar is found, and the default avatar when
it is not.

| State | What the player wears | What an official import does to it |
|---|---|---|
| Auto | the avatar their last official import found, or the one they started with before any import found one | replaces it with the avatar the import finds (see AVATAR-003) |
| Pinned | the avatar they chose from the catalog | leaves it alone (see AVATAR-003) |

#### Scenario: a new account
- **GIVEN** a visitor signs in with Discord for the first time
- **WHEN** their account is created
- **THEN** it is on Auto
- **AND** it wears Azura's Phoenix picture

### Requirement: AVATAR-002 The avatar worn is the one every surface shows
Every surface that shows a player's avatar MUST show the avatar their account wears, except that the signed-in
player's own avatar beside the chart comment box, in You vs and on their own card in the merge wizard MUST follow
their sign-in (see SIGNIN-012), which a pin or Back to Auto refreshes from the next page load and an official import
does not. The app bar's avatar menu (see NAV-009) MUST show the signed-in player's avatar from the next page load
after an official import, a pin or Back to Auto changes it, and MUST show the default avatar until one of those
first sets it, and whenever the picture fails to load.

#### Scenario: a picture that no longer loads
- **GIVEN** a signed-in player's avatar points at a picture that fails to load
- **WHEN** they open any page with the app bar
- **THEN** the app bar shows the default avatar

### Requirement: AVATAR-003 An official import updates an Auto avatar and only records what it saw for a Pinned one
An official import MUST record the avatar it finds on the PIUGAME account as the account's imported avatar, and MUST
change the avatar worn only while the account is on Auto. An import that finds no avatar MUST leave both the avatar
worn and the recorded imported avatar as they were. The game tag an import reads MUST be saved in every case below.

| State | The import found an avatar | Avatar worn after the import | Imported avatar recorded |
|---|---|---|---|
| Auto | yes | the one found | the one found |
| Auto | no | unchanged | unchanged |
| Pinned | yes | unchanged (the pinned one) | the one found |
| Pinned | no | unchanged (the pinned one) | unchanged |

#### Scenario: an import while Auto
- **GIVEN** a player on Auto wears the Ailee avatar
- **AND** their PIUGAME profile now wears the Alice avatar
- **WHEN** their official import runs
- **THEN** they wear Alice on every surface, the app bar included

#### Scenario: an import while Pinned
- **GIVEN** a player pinned the Jeanne avatar
- **AND** their PIUGAME profile wears the Alice avatar
- **WHEN** their official import runs
- **THEN** they still wear Jeanne on every surface, the app bar included
- **AND** Alice is recorded as their imported avatar

#### Scenario: an import that finds no avatar
- **GIVEN** a player on Auto wears the Ailee avatar and has Ailee recorded as their imported avatar
- **WHEN** an official import runs that finds no avatar on the PIUGAME account
- **THEN** they still wear Ailee
- **AND** Ailee is still their recorded imported avatar

### Requirement: AVATAR-004 The Profile tab shows the avatar and its state
The Account page's Profile tab MUST open with the signed-in player's avatar: the picture large, the same picture at the
size the app bar shows it (titled "How it looks in the top bar"), the caption "Avatar", a chip naming the state, a line
saying what imports do in that state, a "Change avatar" button, and a "Back to Auto" button only while Pinned.

| State | Chip | Line |
|---|---|---|
| Auto | `Auto` | "Follows your PIUGAME profile — every import picks up whatever it wears." |
| Pinned | `Pinned` | "Imports refresh your scores and game tag but leave this avatar alone." |

#### Scenario: a pinned player opens the Profile tab
- **GIVEN** a signed-in player pinned the Jeanne avatar
- **WHEN** they open the Account page's Profile tab
- **THEN** it shows the Jeanne picture with the `Pinned` chip and "Imports refresh your scores and game tag but leave this avatar alone."
- **AND** it offers "Change avatar" and "Back to Auto"

### Requirement: AVATAR-005 The catalog holds every avatar the official avatar pages list
The avatar catalog MUST hold the avatars listed on the official avatar pages of XX, Phoenix and Phoenix 2 as one list
of 170 avatars, each shown once whichever mixes list it, in alphabetical order by name. An avatar MUST keep the official
site's own spelling and casing of its name, and two avatars that share a name MUST be listed as two avatars. An avatar
MUST carry one picture, or two for the twelve avatars the official pages draw as two different pictures: Jeanne, Azura, Lightning,
Luana, Phantom Thief M & Detective P, Melt, AM Corporation Research Team, Paper Farmer, Downi, CIDER, Kumomo and Devit's
Hope. The catalog MUST NOT change while PIU Scores runs: no job refreshes it.

#### Scenario: two avatars named Electra
- **GIVEN** Phoenix 2's avatar page lists two different pictures named Electra
- **WHEN** a player opens the avatar picker
- **THEN** two Electra tiles appear side by side

### Requirement: AVATAR-006 Change avatar opens the picker on the avatar worn
"Change avatar" MUST open the "Choose an avatar" dialog, reading the catalog the first time it is opened on the page
and holding the button off while it reads. The dialog MUST list every avatar in the catalog as a tile with its
picture and name, badge the tile of the avatar worn "Now", and badge "2" on each avatar with two pictures. It MUST
open with the avatar worn selected and its worn picture shown, recognizing the avatar from any address any mix serves
that picture at, an address with an encoded or doubled slash included. When the avatar worn is not in the catalog, no
tile MUST be badged "Now" and the dialog MUST open on the first avatar in the list.

#### Scenario: a Phoenix picture worn
- **GIVEN** a player wears the Phoenix picture of Jeanne, imported from Phoenix
- **WHEN** they press "Change avatar"
- **THEN** the dialog opens with Jeanne selected and her Phoenix picture shown
- **AND** the Jeanne tile, badged "Now", shows that same picture

#### Scenario: an avatar not in the catalog
- **GIVEN** a player wears a picture that is not in the catalog
- **WHEN** they press "Change avatar"
- **THEN** no tile is badged "Now"
- **AND** the first avatar in the list is selected

### Requirement: AVATAR-007 The selected avatar shows where it is available and its versions
The dialog's top panel MUST show the selected avatar's picture large, its name, and under "Available in" a chip each for
XX, Phoenix and Phoenix 2, each chip dimmed where that mix's avatar page does not list the avatar; the chips MUST NOT
be controls. For an avatar with two pictures the panel MUST offer "Two versions", one thumbnail per picture, and
choosing a thumbnail MUST show that picture. Selecting another tile MUST select that avatar with its first picture.

#### Scenario: an avatar XX never listed
- **GIVEN** the Alic!ta avatar is listed on the Phoenix and Phoenix 2 avatar pages only
- **WHEN** a player selects Alic!ta
- **THEN** the panel shows Phoenix and Phoenix 2 in their colors and XX dimmed
- **AND** it offers no "Two versions" choice

### Requirement: AVATAR-008 Search filters the avatars by name
The dialog's "Search by name" field MUST narrow the list, as each character is typed, to the avatars whose name contains
the text in any letter case; while the field is empty the count MUST read "{0} avatars" with the catalog's size, and
while it holds text "{0} of {1}" with the matches and the catalog's size. A search that matches nothing MUST say
"No avatar by that name." in place of the tiles.

#### Scenario: a lowercase search
- **WHEN** a player types "jean" into "Search by name"
- **THEN** the Jeanne tile is listed
- **AND** the count reads "1 of 170"

### Requirement: AVATAR-009 Use this avatar pins the chosen picture
"Use this avatar" MUST pin the picture shown in the dialog's top panel: the account moves to Pinned, wears that picture
on every surface, and the dialog closes with "Avatar updated". The picture pinned MUST be the one the panel shows - the
second version when it is chosen - served from Phoenix 2's copy when Phoenix 2 lists it, else Phoenix's, else XX's.
"Cancel" MUST close the dialog without changing the avatar. The dialog MUST stay usable for another pick after one is
made.

#### Scenario: pinning a second version
- **GIVEN** a player on Auto opens the picker and selects Jeanne
- **AND** they choose her second picture under "Two versions"
- **WHEN** they press "Use this avatar"
- **THEN** they are Pinned and wear Jeanne's second picture
- **AND** the page says "Avatar updated"

### Requirement: AVATAR-010 A pin accepts only a picture from PIU Scores' own avatar store
A pin MUST be refused, changing nothing, unless the picture's address is an absolute `https` address inside PIU
Scores' own avatar image folder, so a player's avatar can never point at an image elsewhere.

#### Scenario: a picture from another site
- **GIVEN** a player on Auto
- **WHEN** a pin names a picture at an address on example.com
- **THEN** the pin is refused
- **AND** the player stays on Auto with the avatar they wore

### Requirement: AVATAR-011 Back to Auto restores the last imported avatar at once
"Back to Auto" MUST move the account to Auto and put on the avatar its last official import recorded, without waiting
for another import, and say "Back to the avatar from your last import". An account with no imported avatar recorded
MUST keep the picture it wears.

#### Scenario: back to the imported picture
- **GIVEN** a player pinned Jeanne and their last import recorded Alice
- **WHEN** they press "Back to Auto"
- **THEN** they are on Auto and wear Alice on every surface
- **AND** the page says "Back to the avatar from your last import"

#### Scenario: no import recorded
- **GIVEN** a player pinned Jeanne and no import has recorded an avatar for them
- **WHEN** they press "Back to Auto"
- **THEN** they are on Auto and still wear Jeanne

### Requirement: AVATAR-012 Other profile changes keep the avatar
Saving the username, country or Public setting on the Profile tab or on `/Setup`, and the maintainer locking or
unlocking an account (see ACCOUNT-016), MUST keep the account's avatar, its Auto or Pinned state and its recorded
imported avatar as they were.

#### Scenario: changing country while Pinned
- **GIVEN** a player pinned Jeanne and their last import recorded Alice
- **WHEN** they change their country on the Profile tab
- **THEN** they are still Pinned and wear Jeanne
- **AND** Alice is still their recorded imported avatar
