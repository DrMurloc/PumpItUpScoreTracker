---
prefix: PRESET
claims:
  routes: [/Randomizer/Settings/{Token:guid}]
---
# Presets - draws a player keeps under a name, and the links that share them

## Purpose

A signed-in player keeps presets for the Chart Randomizer: each holds a draw's plan (see DRAWPLAN-001) under a name,
on the mix it was set on, so a warm-up set or a bracket's pool comes back with one press, dealt anew. Presets are
saved from the page's menu on `/ChartRandomizer`, and listed, opened, shared and deleted in its Presets window. A
preset's link opens `/Randomizer/Settings/{Token:guid}`, which anyone holding it can open without signing in to see
what the preset draws, and a signed-in player can save a copy of it - which is how one tournament organizer hands a
pool to another without any tournament between them. The page and its draw (see RAND-020), the Discord `/piu random`
command's preset option (see RANDAPI-011) and the account purge (see PURGE-004) have specs of their own, a
tournament's presets are the tournament draws', and the words the page writes are the Chart Randomizer's (see
RAND-017).

## Requirements

### Requirement: PRESET-001 A preset is a signed-in player's own, one per name and mix
A preset MUST belong to the signed-in player who saved it, and to the mix it was set on. A player MUST hold at most
one for a name on each mix, two names that differ only in letter case being the same, the spaces around a name dropped
and a blank one refused. A visitor who is not signed in MUST find "Save as preset" in the menu with "Needs an account"
beside it, which leads to the sign-in and back to the page with their draw on it (see SIGNIN-008), and no Presets. A
preset MUST keep what the table says.

| What a preset keeps | Read back as |
|---|---|
| its name | as saved, without the spaces around it |
| its plan | as it stood on the page when it was saved, drawn or not; one from before there were plans is read as DRAWPLAN-012 says |
| its mix | the mix in view when it was saved; one from before presets had a mix reads as Phoenix |

#### Scenario: one name on two mixes
- **GIVEN** PlayerOne's preset "Finals" on Phoenix deals from S23 to S25, and they have none on Phoenix 2
- **WHEN** they save a draw from S24 to S26 as "Finals" with Phoenix 2 in view
- **THEN** Phoenix 2 has a preset "Finals" from S24 to S26
- **AND** the one on Phoenix still deals from S23 to S25

#### Scenario: a visitor has no presets
- **GIVEN** a visitor who is not signed in is on `/ChartRandomizer`
- **WHEN** they open the page's menu
- **THEN** "Save as preset" says "Needs an account"
- **AND** there is no Presets item

### Requirement: PRESET-002 Saving under a name, new or existing
"Save as preset" in the page's menu MUST ask for a name, and Save MUST keep the plan that's on the page under it, on
the mix in view. The name MUST be proposed from what the draw asks for when it has one bucket, such as "S20–S22, Not
passed", and be empty when it has several. Saving under the name of a preset the player has on that mix MUST replace
that preset's plan. A preset MUST NOT be renamed. A player MUST have at most 100 presets, those on all mixes counted:
one more MUST be refused, in English whatever the page's language, and every preset they have stays as it is.

| The name | Then the page says |
|---|---|
| blank | "Give it a name.", and nothing is saved |
| new | "Saved as preset: {0}" |
| a preset the player has on the mix in view | "The preset {0} is this draw now", also with 100 presets |
| new, and the player has 100 presets | "A player has 100 presets at most.", and nothing is saved |

#### Scenario: saving over an existing name
- **GIVEN** PlayerTwo's preset "Finals" draws from D24 to D26, and their page asks for D25 to D27 now
- **WHEN** they press Save as preset, enter "finals" and press Save
- **THEN** the page says "The preset finals is this draw now"
- **AND** they still have one preset of that name, and it draws from D25 to D27

### Requirement: PRESET-003 The Presets window lists those of the mix in view, and what each draws
The Presets window MUST list the player's presets on the mix in view, in name order, each with its name and what it
draws as the table says, and MUST mark the one whose plan is on the page. A player with none there MUST read "No
presets yet" and "Save one from the menu, and it waits here." Where the player has some on other mixes, the window
MUST say at its foot how many there are on each, the mix with the most first: "On other mixes: Phoenix (5), Rise (1)".
That line MUST NOT be pressable.

| What a preset's row says | When |
|---|---|
| for each bucket its number and its levels, "5 from" S20 to S22, and in short words what else it asks for: "Arcade only, Not passed" | always; "any level" for a bucket that names none |
| "1 each", or its Odds | where a bucket has them |

#### Scenario: presets on three mixes
- **GIVEN** PlayerThree has the presets "Warmup" and "Stamina" on Phoenix 2, five on Phoenix and one on Rise
- **WHEN** they open Presets with Phoenix 2 in view
- **THEN** the window lists "Stamina" and then "Warmup"
- **AND** its foot says "On other mixes: Phoenix (5), Rise (1)"

#### Scenario: all of them on another mix
- **GIVEN** PlayerThree has five presets, all on Phoenix
- **WHEN** they open Presets with Phoenix 2 in view
- **THEN** the window says "No presets yet", and at its foot "On other mixes: Phoenix (5)"

### Requirement: PRESET-012 Opening a preset draws from it
A press on a preset MUST close the window and deal its plan at once, in place of the draw that lay there. The arrow
MUST bring back the draw from before (see RAND-027). What's changed on the page afterwards MUST NOT change the preset
until it's saved again (see PRESET-002).

#### Scenario: Friday's pool
- **GIVEN** three cards lie on PlayerFour's page, and their preset "Friday Pool" deals 7
- **WHEN** they press "Friday Pool" in the Presets window
- **THEN** the window is closed, and seven new cards lie there in place of the three

#### Scenario: an edit that is not saved
- **GIVEN** PlayerFour has opened "Friday Pool", which deals 7 cards
- **WHEN** they raise the number to 9 and draw
- **THEN** "Friday Pool" still deals 7 cards the next time it's opened

### Requirement: PRESET-005 Deleting asks first
Each preset in the window MUST have a button that deletes it, which MUST first ask "Delete {0}?" with its name and
delete nothing. "Delete" MUST then delete the preset and take it out of the list, and "No, keep it" MUST leave it.

#### Scenario: the first press
- **GIVEN** PlayerFive has a preset "Old Pool"
- **WHEN** they press its delete button once
- **THEN** the row asks "Delete Old Pool?"
- **AND** "Old Pool" is still a preset

### Requirement: PRESET-006 Every preset has a link
Each preset in the window MUST have a button that copies its link, `/Randomizer/Settings/<its link id>` on PIU Scores,
and says "Link copied". A preset MUST be given its link id the first time its link is copied, and every later copy
MUST be the same link. A tournament's presets MUST NOT have one.

#### Scenario: sharing twice
- **GIVEN** PlayerSix copied the link to "Finals" yesterday
- **WHEN** they copy it again today
- **THEN** it's the same link

### Requirement: PRESET-007 A preset's link follows it until it is deleted
A preset's link MUST show the preset as it was last saved, from the next time the link is opened, for as long as the
preset exists, and MUST stop finding it once it is deleted, as the table says.

| What the sharer does | The link they shared |
|---|---|
| saves the preset again under its name, on its mix | keeps working, and shows the plan just saved |
| changes the draw on the page without saving, or saves it under that name on another mix | still shows the preset as last saved |
| deletes the preset | shows the invalid-link page (see PRESET-008) |
| deletes the preset and saves a new one under the same name | still shows the invalid-link page; the new one gets a link of its own |
| has their account purged | shows the invalid-link page, the preset deleted with the account (see PRESET-011) |

#### Scenario: a re-save reaches everyone holding the link
- **GIVEN** PlayerSeven shared "Finals" when it dealt 5 cards, and has saved it with 7 since
- **WHEN** another organizer opens the link PlayerSeven shared
- **THEN** the page says that it deals 7

### Requirement: PRESET-008 Anyone holding a preset's link can see what it draws
`/Randomizer/Settings/{Token:guid}` MUST be open to anyone, signed in or not, under the page title "Shared Randomizer
Settings". When its link id names a preset, the page MUST show the preset's name, its mix, and its plan in words: each
bucket as PRESET-003 writes it, and every rule that isn't as usual (see RAND-026). It MUST NOT show who shared it.
When its link id names none, the page MUST say "This settings link is invalid" and "Ask whoever shared it for a fresh
link." An address whose link id is not a GUID is one no page answers (see PAGE-009). Every word the page writes MUST
read in the page's language (see LANG-002).

#### Scenario: a visitor previews a link
- **GIVEN** PlayerEight shared "Bracket Warmup", which deals 5 cards on Phoenix 2 from `level between S20-S23 and songType = 'Arcade'`
- **WHEN** a visitor who is not signed in opens its link
- **THEN** the page shows "Bracket Warmup", Phoenix 2, and "5 from" S20 to S23 with "Arcade only"
- **AND** PlayerEight's name is nowhere on the page

#### Scenario: a link to a deleted preset
- **GIVEN** the preset a link was made for has been deleted
- **WHEN** a visitor opens the link
- **THEN** the page says "This settings link is invalid"

### Requirement: PRESET-009 A signed-in player saves a copy of their own
On a link that names a preset, a signed-in player MUST be offered "Save to my settings", which MUST save the preset
with its name, plan and mix as one of the player's own, say "{0} Saved!" with the name and go to `/ChartRandomizer`. A
preset of the player's own with the same name on that mix MUST be replaced without a warning, keeping its own link.
The mix in view MUST stay as it is. The copy MUST be the player's own from then on: later saves by the sharer MUST NOT
change it, and sharing it MUST make a link of its own.

| The player already has | After "Save to my settings" |
|---|---|
| no preset with that name on the shared one's mix | a new one with the shared name, plan and mix |
| one with that name there, ignoring letter case | that preset now holds the shared plan; a link it was shared through shows it |
| 100 presets, and none with that name there | refused as PRESET-002 says; the page stays |

#### Scenario: a fellow organizer's pool
- **GIVEN** PlayerNine has no preset named "Bracket Warmup" and opens PlayerEight's link to it
- **WHEN** they press "Save to my settings"
- **THEN** the page says "Bracket Warmup Saved!" and goes to `/ChartRandomizer`
- **AND** "Bracket Warmup" is among PlayerNine's presets

#### Scenario: a copy over a preset of the same name
- **GIVEN** PlayerNine's preset "Finals" on Phoenix 2 deals 3 cards, and they open a link to another player's "Finals" on Phoenix 2, with 7
- **WHEN** they press "Save to my settings"
- **THEN** PlayerNine's "Finals" deals 7 cards

### Requirement: PRESET-010 A visitor not signed in is sent to sign in
On a link that names a preset, a visitor who is not signed in MUST see "Log in to save these settings to your
library." and a Login button to `/Login` carrying no return address, so they land where SIGNIN-008 sends a sign-in
with none rather than back on the link.

#### Scenario: signing in from a preset's link
- **GIVEN** a visitor who is not signed in opens a preset's link and presses Login
- **WHEN** they sign in with Discord, whose identity PlayerTen's account holds
- **THEN** they land on the home page, not on the preset's link

### Requirement: PRESET-011 What a merge, Your Data: Delete and the account purge do to presets
A merge MUST NOT move presets: those of the account not kept MUST stay with it (see MERGE-010). Your Data: Delete MUST
offer no item for presets. The account purge MUST delete every preset of the account it purges, and with them every
link made for one (see PURGE-004).

#### Scenario: a merge leaves the presets behind
- **GIVEN** PlayerEleven's account not kept has the preset "Warmup" and the account kept has none
- **WHEN** the merge completes
- **THEN** the account kept has no presets
