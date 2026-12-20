---
prefix: PRESET
claims:
  routes: [/Randomizer/Settings/{Token:guid}]
---
# Saved settings - a player's randomizer presets and their share links

## Purpose

A signed-in player keeps named saved settings for the Chart Randomizer: each one holds the draw settings as they
stood when saved and the mix they draw from, so a warm-up set or a bracket's pool comes back with one pick. Saved
settings are saved, listed, loaded and deleted in the randomizer's settings drawer on `/ChartRandomizer`, and any one
of them can be shared through a settings link. The link opens `/Randomizer/Settings/{Token:guid}`, which anyone
holding it can open without signing in to preview the settings, and a signed-in player can save a copy into their own
saved settings - which is how one tournament organizer hands settings to another without any tournament between them.
What each setting does to a draw is the draw settings spec's (see DRAWSET-001); a tournament's own presets (see
TDRAW-006), the Discord `/piu random` command's preset option (see RANDAPI-011) and the account purge (see PURGE-004)
have specs of their own, and the words the settings drawer writes are the Chart Randomizer's (see RAND-015).

## Requirements

### Requirement: PRESET-001 Saved settings are a signed-in player's own, one per name
Saved settings MUST belong to the signed-in player who saved them, and the randomizer MUST offer a visitor who is not
signed in no saved-settings controls at all. A player MUST hold at most one saved setting per name, the name trimmed
of surrounding spaces and never blank, and the settings drawer MUST treat two names that differ only in letter case
as the same name. A saved setting MUST keep the draw settings as they stood when it was saved, as DRAWSET-003 says
they travel - the version and channel picks as the exact sets picked (see VERSION-008, CHANNEL-014), the co-op
scoring level bounds left empty - and the mix they draw from, whichever mix is in view when it is later loaded.

| What a saved setting keeps | Read back as |
|---|---|
| its name | as saved, trimmed |
| the draw settings | as they stood at the last save, Min CoOp Scoring Level and Max CoOp Scoring Level empty |
| the mix | the mix the panel drew from at the last save; a saved setting from before settings carried a mix reads as Phoenix |

#### Scenario: a mix travels with the settings
- **GIVEN** PlayerOne saved "Bracket Warmup" while the panel drew from Phoenix 2
- **WHEN** they load "Bracket Warmup" with Phoenix as the mix in view
- **THEN** the panel draws from Phoenix 2

#### Scenario: a visitor sees no saved settings
- **GIVEN** a visitor who is not signed in opens `/ChartRandomizer`
- **WHEN** they open the settings drawer
- **THEN** there is no Saved Settings list, no Settings Name field and no Save button

### Requirement: PRESET-002 Saving under a name, new or existing
The settings drawer's footer MUST offer a signed-in player, outside a tournament, a Settings Name field and a button
that reads "Save as new" while the name matches none of their saved settings and "Save" while it matches one, and
that stays off while the name is blank. Pressing it MUST save the panel's settings and mix under that name, replacing
the settings and mix of a saved setting already holding it, and MUST say "{0} Saved!" with the name. A saved setting
MUST NOT be renamed: saving a loaded one under another name MUST add a new saved setting and leave the first as it
was.

#### Scenario: saving over an existing name
- **GIVEN** PlayerTwo holds "Finals" drawing D24 to D26 on Phoenix 2, and has changed the panel to D25 to D27
- **WHEN** they press "Save" with "Finals" in Settings Name
- **THEN** the drawer says "Finals Saved!"
- **AND** "Finals" now draws D25 to D27

### Requirement: PRESET-003 The Saved Settings list
Outside a tournament, the settings drawer MUST show a signed-in player who holds at least one saved setting a "Saved
Settings" list of all of them, on every mix, in name order, each with its name and a summary built as the table says,
its parts joined by " · "; a player with none MUST see no list. Inside a tournament the list MUST hold that
tournament's presets instead (see TDRAW-006).

| Summary part | Shown |
|---|---|
| the mix's name | always |
| `S<lowest>–<highest>` | when any singles level is picked: the lowest and highest picked |
| `D<lowest>–<highest>` | when any doubles level is picked: the lowest and highest picked |
| `Co-Op ×<players>` | when any co-op player count is picked: each count, joined by ",×" |
| "{0} cards" | always, with Cards per draw |
| "Not Passed" or "Passed" | when the draw keeps only charts the player has not passed, or only those they have |
| "Repeats" | when repeat charts are allowed |

#### Scenario: one list across mixes
- **GIVEN** PlayerThree holds "Warmup" on Phoenix and "Stamina" on Phoenix 2
- **WHEN** they open the settings drawer with Phoenix 2 as the mix in view
- **THEN** the Saved Settings list shows "Stamina" then "Warmup", each with its own mix in its summary

### Requirement: PRESET-004 Choosing saved settings loads a copy
Choosing a saved setting from the list MUST load its settings and its mix into the panel and put its name in Settings
Name, and changes made to the panel afterwards MUST NOT change the saved setting until it is saved again (see
PRESET-002). Clearing the list's choice MUST reset the panel to the default settings, its Mix kept (see DRAWSET-004).

#### Scenario: an edit that is not saved
- **GIVEN** PlayerFour loads "Bracket Warmup", which makes 5 cards
- **WHEN** they change the panel to 7 cards and close the drawer without saving
- **THEN** "Bracket Warmup" still makes 5 cards

### Requirement: PRESET-005 Deleting takes a second tap
Outside a tournament, a Delete button MUST show beside Save while Settings Name matches one of the player's saved
settings; its first press MUST change it to "Tap again to delete" and delete nothing, and the second press MUST delete
the saved setting Settings Name then matches, remove it from the list and empty Settings Name. Choosing another saved
setting, or Reset, MUST put the button back to "Delete".

#### Scenario: the first tap
- **GIVEN** PlayerFive has "Old Pool" in Settings Name
- **WHEN** they press "Delete" once
- **THEN** the button reads "Tap again to delete"
- **AND** "Old Pool" is still in the Saved Settings list

### Requirement: PRESET-006 Share these settings copies the settings link
Outside a tournament, while a saved setting is chosen from the list or has just been saved, the drawer MUST offer a
signed-in player a "Share these settings" button; pressing it MUST copy that saved setting's settings link,
`/Randomizer/Settings/<its link id>` on PIU Scores, to the clipboard and say "Settings link copied — anyone can import
a copy". A saved setting MUST be given its link id the first time it is shared, and every later share MUST copy the
same link. Inside a tournament the button MUST NOT be offered.

#### Scenario: sharing twice
- **GIVEN** PlayerSix shared "Finals" yesterday
- **WHEN** they press "Share these settings" on "Finals" today
- **THEN** the link copied is the same one they copied yesterday

### Requirement: PRESET-007 A settings link follows its saved setting until it is deleted
A settings link MUST show its saved setting as last saved, from the next time the link is opened, for as long as the
saved setting exists, and MUST stop finding it once it is deleted, as the table says.

| What the sharer does | The link they shared |
|---|---|
| saves the setting again under its name | keeps working, and shows the settings and mix just saved |
| changes the panel without saving | still shows the settings as last saved |
| deletes the setting | shows the invalid-link page (see PRESET-008) |
| deletes the setting and saves a new one under the same name | still shows the invalid-link page; sharing the new one copies a new link |
| has their account purged | shows the invalid-link page, the setting deleted with the account (see PRESET-011) |

#### Scenario: a re-save reaches everyone holding the link
- **GIVEN** PlayerSeven shared "Finals" drawing 5 cards, and then saved "Finals" again drawing 7 cards
- **WHEN** another organizer opens the link PlayerSeven shared
- **THEN** the preview says "7 cards"

### Requirement: PRESET-008 Anyone holding a settings link can preview it
`/Randomizer/Settings/{Token:guid}` MUST be open to anyone, signed in or not, under the page title "Shared Randomizer
Settings". When its link id names a saved setting, the page MUST show the setting's name and, as chips, its mix and the
level, co-op and card-count parts of PRESET-003's summary, and MUST NOT show who shared it. When its link id names none,
the page MUST say "This settings link is invalid" and "Ask whoever shared it for a fresh link." An address whose link
id is not a GUID is one no page answers (see PAGE-009). Every word the page writes but the Login button MUST read in
English in every locale (see LANG-011).

| Chip | Shown |
|---|---|
| the mix's name | always |
| `S<lowest>–<highest>` | when any singles level is picked |
| `D<lowest>–<highest>` | when any doubles level is picked |
| `Co-Op ×<players>` | when any co-op player count is picked |
| "{0} cards" | always |

#### Scenario: a visitor previews a link
- **GIVEN** PlayerEight shared "Bracket Warmup", drawing singles 20 to 23 on Phoenix 2, 5 cards
- **WHEN** a visitor who is not signed in opens its link
- **THEN** the page shows "Bracket Warmup" with the chips Phoenix 2, S20–23 and 5 cards
- **AND** PlayerEight's name is nowhere on the page

#### Scenario: a link to deleted settings
- **GIVEN** the saved setting a link was made for has been deleted
- **WHEN** a visitor opens the link
- **THEN** the page says "This settings link is invalid"

### Requirement: PRESET-009 A signed-in player saves a copy into their own settings
On a settings link that names a saved setting, a signed-in player MUST be offered "Save to my settings", which MUST
save the settings and mix into the player's own saved settings under the same name, say "{0} Saved!" with the name and
go to `/ChartRandomizer`. A saved setting of the player's own with the same name MUST be replaced without a warning,
keeping its own settings link. The copy MUST be the player's own from then on: later saves by the sharer MUST NOT
change it, and sharing it MUST make a link of its own.

| The player already holds | After "Save to my settings" |
|---|---|
| no saved setting with that name | a new saved setting with the shared name, settings and mix |
| a saved setting with that name, ignoring letter case | that setting now holds the shared settings and mix; a link it was shared through shows them |

#### Scenario: importing a fellow organizer's settings
- **GIVEN** PlayerNine holds no saved setting named "Bracket Warmup" and opens PlayerEight's link to it
- **WHEN** they press "Save to my settings"
- **THEN** the page says "Bracket Warmup Saved!" and goes to `/ChartRandomizer`
- **AND** "Bracket Warmup" is in PlayerNine's Saved Settings list

#### Scenario: importing over a setting of the same name
- **GIVEN** PlayerNine holds "Finals" drawing 3 cards, and opens a link to another player's "Finals" drawing 7 cards
- **WHEN** they press "Save to my settings"
- **THEN** PlayerNine's "Finals" draws 7 cards

### Requirement: PRESET-010 A visitor not signed in is sent to sign in
On a settings link that names a saved setting, a visitor who is not signed in MUST see "Log in to save these settings
to your library." and a Login button to `/Login` carrying no return address, so they land where SIGNIN-008 sends a
sign-in with none rather than back on the link.

#### Scenario: signing in from a settings link
- **GIVEN** a visitor who is not signed in opens a settings link and presses Login
- **WHEN** they sign in with Discord, whose identity PlayerTen's account holds
- **THEN** they land on the home page, not on the settings link

### Requirement: PRESET-011 What a merge, Your Data: Delete and the account purge do to saved settings
A merge MUST NOT move saved settings: those of the account not kept MUST stay with it (see MERGE-010). Your Data:
Delete MUST offer no item for saved settings. The account purge MUST delete every saved setting of the account it
purges, and with them every settings link made for one (see PURGE-004).

#### Scenario: a merge leaves the presets behind
- **GIVEN** PlayerEleven's account not kept holds "Warmup" and the account kept holds no saved settings
- **WHEN** the merge completes
- **THEN** the account kept has no Saved Settings list
