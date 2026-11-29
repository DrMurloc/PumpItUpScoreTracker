---
prefix: TDRAW
claims:
  discord: [tournament draw card]
---
# Tournament draws - matches, presets, Full screen and Push to Discord

## Purpose

A tournament runs its chart draws on the Chart Randomizer. Its staff - the Head TO, the TOs and the Assistants - and
the maintainer create matches, each a named draw filled from one of the tournament's presets, then protect, veto,
redraw, rename and delete them, from as many devices as they like at once. On a phone or tablet the staff hand players
Full screen, a view that takes the whole screen and does nothing but protect and veto. When the tournament has a
Discord channel, staff push a match's card there. Creating a tournament (see RAND-013, TOURN-002), its staff and their
invite links (see TOURN-001, TOURN-005) and its Discord channel (see TOURN-007) belong to the tournaments spec; how a
draw picks charts (see DRAWSET-001), what protecting and vetoing do to a card (see RAND-006), the saved settings a
player keeps for themselves (see PRESET-001), a match's spectate link (see SPECTATE-001) and which of the page's words
are translated (see RAND-015) have specs of their own. Discord's behavior is not described here.

## Requirements

### Requirement: TDRAW-001 A tournament takes over the Chart Randomizer
`/ChartRandomizer?tournament=<the tournament's id>` MUST open the Chart Randomizer for that tournament, its header and
page title naming the tournament to a signed-in viewer, and reading "Tournament" to a visitor who has not signed in or
when the tournament cannot be found, and MUST NOT offer the personal draw's Randomize, Edit settings or Run as
tournament controls. A signed-in player who holds a role on any tournament MUST be offered a "Running for" list on the
personal Chart Randomizer, reading "Personal" and then each such tournament as its name with the role in brackets -
"Head TO", "TO" or "Assistant" - and picking one MUST open that tournament's page. Inside a tournament there MUST be
no way back to the personal draw but opening `/ChartRandomizer` again.

#### Scenario: an Assistant picks the tournament
- **GIVEN** PlayerTwo is an Assistant on Bumble Bee Brawl
- **WHEN** they pick "Bumble Bee Brawl (Assistant)" from Running for
- **THEN** the page's header reads "Bumble Bee Brawl"
- **AND** no Randomize button is offered

### Requirement: TDRAW-002 What each role may do
A tournament's matches and presets MUST be offered on the Chart Randomizer to its staff and the maintainer, and each
action in the table MUST be offered to them as the table marks and accepted from only the people it marks; the
maintainer MUST be able to do everything a Head TO can. Staff, invite links and the tournament's Discord channel are
the tournaments spec's (see TOURN-001).

| Action | Head TO | TO | Assistant |
|---|---|---|---|
| New match | yes | yes | yes |
| Protect, veto, undo, Clear vetoed and Add Chart on a match | yes | yes | yes |
| Redraw a match | yes | yes | yes |
| Full screen | yes | yes | yes |
| Push to Discord | yes | yes | yes |
| Rename a match, Delete match | yes | yes | no |
| Save or delete a preset, and Edit settings from Manage tournament | yes | yes | no |

#### Scenario: an Assistant's Manage tournament
- **GIVEN** PlayerTwo is an Assistant on Bumble Bee Brawl
- **WHEN** they open Manage tournament
- **THEN** the Match section offers Redraw
- **AND** it offers no Rename and no Delete match

### Requirement: TDRAW-003 A viewer who is not staff gets no staff tools
A viewer who holds no role on the tournament and is not the maintainer MUST NOT be offered Manage tournament, New
match, Full screen, Push to Discord or the Add Chart tile, and a visitor who has not signed in MUST see "No matches
yet" and "Hang tight — the organizers haven't drawn anything yet." in place of any match.

#### Scenario: a visitor with the link
- **GIVEN** a visitor who has not signed in
- **WHEN** they open Bumble Bee Brawl's Chart Randomizer address
- **THEN** the page reads "No matches yet" and "Hang tight — the organizers haven't drawn anything yet."
- **AND** no New match button is offered

### Requirement: TDRAW-004 A match is a named draw from a tournament preset
New match MUST be offered to the staff and the maintainer in the header at 960 pixels wide and up once the tournament
has a match, on the empty page, and in the page's bar below 960 pixels wide. It MUST ask for a Match name and a
Settings preset - the tournament's presets in name order, each with its summary (see PRESET-003) - and "Create &
draw" MUST stay off until both are given. Creating MUST make the preset the settings the page works with, mix
included, draw the match from it (see DRAWSET-001), give the match its own spectate link (see SPECTATE-001), put it at
the top of the match list and show it. A tournament with no presets MUST offer New match only as "Matches draw from a
tournament preset — save one first." with an Open Settings button that opens the settings drawer.

| Case | What happens |
|---|---|
| The name has spaces around it | they are dropped |
| No chart fits the preset | "No charts match this preset — widen it in Settings"; no match is created |
| The match is made | it draws on the preset's mix, and the name field empties |

#### Scenario: the first match of the night
- **GIVEN** Bumble Bee Brawl has a Phoenix 2 preset named "Pool A"
- **WHEN** PlayerOne, its Head TO, creates "R1 - PlayerThree vs PlayerFour" from "Pool A"
- **THEN** the match is shown with charts drawn from "Pool A" on Phoenix 2
- **AND** it heads the match list

#### Scenario: a preset nothing fits
- **GIVEN** Bumble Bee Brawl's preset "Empty" fits no chart
- **WHEN** a TO creates "R2" from "Empty"
- **THEN** the page says "No charts match this preset — widen it in Settings"
- **AND** no match named "R2" exists

### Requirement: TDRAW-005 The match list, newest change first
A tournament's matches MUST be listed most recently changed first - creating, redrawing, protecting, vetoing,
undoing, Clear vetoed and Add Chart each count as a change, and renaming MUST NOT - and the tournament's page MUST open
on the first of them for its staff and the maintainer. The header's Match picker MUST offer the matches whose names
contain the typed text, ignoring letter case, at most 50 at a time, and picking one MUST show it; Manage tournament's
Match list MUST offer every match.

#### Scenario: a veto moves a match up
- **GIVEN** Bumble Bee Brawl's matches were created "R1", then "R2"
- **WHEN** a staff member vetoes a card on "R1"
- **THEN** "R1" heads the match list

### Requirement: TDRAW-006 The tournament's presets
In a tournament, the settings drawer MUST offer the tournament's presets as "Tournament Settings" and not the
player's own saved settings; picking one MUST load a copy of it to work with, leaving the preset as saved. A Head TO,
TO or the maintainer MUST be able to save the drawer's settings under a Settings Name - its button reading "Save"
when a preset of that name exists, ignoring letter case, and "Save as new" otherwise, a save under a preset's name
replacing it - and to delete the named preset with Delete, which asks "Tap again to delete" first; a preset keeps its
settings as DRAWSET-003 says they travel. A tournament's presets MUST NOT offer a share link. A tournament with none
MUST show "No tournament presets yet — tune below and Save, so your staff and matches can use them." in their place.

#### Scenario: a TO replaces a preset
- **GIVEN** Bumble Bee Brawl has a preset "Pool A" drawing S18 to S20
- **WHEN** a TO loads it, widens it to S18 to S22 and presses Save
- **THEN** the tournament has one preset named "Pool A", drawing S18 to S22

### Requirement: TDRAW-007 Manage tournament
Staff and the maintainer MUST reach Manage tournament from the gear in the header at 960 pixels wide and up, and from
the gear in the page's bar below that, and it MUST open on the match the page shows, with a Match list to manage any
other while the page keeps showing its own. It MUST hold a Match section, a Settings section for Head TOs, TOs and the
maintainer whose Edit settings opens the settings drawer, and, for the Head TO and the maintainer, the Staff and
Discord sections the tournaments spec describes (see TOURN-004, TOURN-005, TOURN-007). With no matches the Match
section MUST read "No matches yet — create one from the field."

#### Scenario: managing another match
- **GIVEN** the page shows "R2"
- **WHEN** a TO picks "R1" in Manage tournament's Match list and presses Redraw twice
- **THEN** "R1" is redrawn
- **AND** the page still shows "R2"

### Requirement: TDRAW-008 Renaming a match
Rename MUST stay off until the Match name, without the spaces around it, is not blank and differs from the match's
name, and MUST save the name with the spaces around it dropped, say "Match renamed", and keep the match's spectate
link and its place in the match list. Only a tournament's match MUST be renamable.

#### Scenario: naming the final
- **GIVEN** a match named "R4"
- **WHEN** its Head TO renames it "  Grand Final  "
- **THEN** the match is named "Grand Final"
- **AND** its spectate link is unchanged

### Requirement: TDRAW-009 Redrawing a match
Redraw MUST ask "Tap again" before it acts, and MUST then replace every card of the match with a fresh draw from the
settings the page is working with - the preset it last created a match from or loaded in the settings drawer, as
changed since, and otherwise the player's remembered settings (see RAND-005) - on that settings' mix, every card
starting neither protected nor vetoed, and MUST remember those settings as RAND-005 says. The match MUST keep its name
and its spectate link.

| Case | What happens |
|---|---|
| No chart fits the settings | "No charts match your filters — open Settings and widen the range"; the match keeps its cards |
| Fewer charts fit than the settings ask for | "Only {0} charts match your filters", and those charts are drawn |
| No match is shown (Full screen only) | "Create a match first"; nothing is drawn |

#### Scenario: a redraw after protects
- **GIVEN** "R1" holds five cards, two of them protected
- **WHEN** an Assistant presses Redraw, then "Tap again"
- **THEN** "R1" holds a fresh draw with no card protected
- **AND** its spectate link is unchanged

### Requirement: TDRAW-010 Deleting a match
Delete match MUST ask "Tap again" before it acts, and MUST then delete the match with its cards. When the page was
showing it, the page MUST show the match now heading the list, or the empty page when none is left.

#### Scenario: the last match goes
- **GIVEN** Bumble Bee Brawl has one match, "R1", on the page
- **WHEN** its TO presses Delete match, then "Tap again"
- **THEN** the page reads "No matches yet"

### Requirement: TDRAW-011 A match's cards are the tournament's, not a device's
Every protect, veto, undo, Clear vetoed and Add Chart a staff member makes on a match MUST be saved to that match as
the Chart Randomizer saves a signed-in player's own draw (see RAND-004), so the match reads the same on every staff
device that opens it and under its spectate link; Clear vetoed outside Full screen MUST act at once.

#### Scenario: a second device opens the match
- **GIVEN** a TO vetoed card 3 of "R1" on their phone, and "R1" heads the match list
- **WHEN** another TO opens the tournament's Chart Randomizer on a laptop
- **THEN** card 3 of "R1" reads Vetoed

### Requirement: TDRAW-012 Every staff device follows the matches
Every change to any of a tournament's matches MUST reach every staff device with that tournament's Chart Randomizer
open: each MUST refresh its match list and the match it shows, a device whose match was deleted MUST show the match now
heading the list, or the empty page when none is left, and a Manage tournament whose match was deleted MUST move to
the match heading the list. What a spectate link shows as the match changes is SPECTATE-006's.

#### Scenario: a match deleted elsewhere
- **GIVEN** an Assistant's tablet shows "R2", and "R3" heads the match list
- **WHEN** the Head TO deletes "R2" from a laptop
- **THEN** the tablet shows "R3"

### Requirement: TDRAW-013 Full screen
Below 960 pixels wide, staff and the maintainer MUST be offered Full screen, off until a match is shown, and it MUST take
the whole screen (see NAV-016) with the match's cards in the Compact density. Its top MUST hold "Exit full screen",
the tournament's name and the match's name, a LIVE mark, the copy spectate link button and a "Tap a card to" choice
of Protect or Veto, Protect when the page opens; tapping a card MUST apply the chosen action, and tapping it again MUST
undo it. Its bar MUST hold "Clear vetoed (n)", off while no card is vetoed, and Redraw (see TDRAW-009), each asking "Tap
again" before it acts, a press of one cancelling the other's question. The Add Chart tile MUST stay, Full screen MUST
NOT offer the copy menu, Push to Discord or Manage tournament, and "Exit full screen" MUST return to the page as it was.

#### Scenario: a player vetoes on the tablet
- **GIVEN** an Assistant's tablet is in Full screen on "R1", with Veto chosen
- **WHEN** a player taps card 4
- **THEN** card 4 reads Vetoed

#### Scenario: a stray tap on Redraw
- **GIVEN** a tablet in Full screen on a match with a vetoed card, whose Redraw reads "Tap again"
- **WHEN** a player taps Clear vetoed
- **THEN** Redraw reads "Redraw" again
- **AND** Clear vetoed reads "Tap again"

### Requirement: TDRAW-014 Push to Discord
A tournament's head organizer, or the maintainer, sets the Discord channel its draws are pushed to (see TOURN-007);
its staff push draws there. Where a tournament has a channel, its staff and the maintainer MUST be offered Push to
Discord in the copy menu, off while no match is shown, and pressing it MUST post the shown match's card (see
TDRAW-015) to that channel as a new post each time and then say "Draw pushed to Discord", whether or not Discord took
the post (see BOT-022). A personal draw MUST NOT push to Discord.

| Case | What happens |
|---|---|
| The channel was cleared since the page opened | "No Discord channel is configured for this tournament."; nothing is posted |
| The match was deleted since the page showed it | "This draw no longer exists."; nothing is posted |

#### Scenario: pushing the draft
- **GIVEN** Bumble Bee Brawl has a Discord channel, and "R1" is shown
- **WHEN** an Assistant picks Push to Discord
- **THEN** the channel receives "R1"'s card
- **AND** the page says "Draw pushed to Discord"

### Requirement: TDRAW-015 The tournament draw card
The card MUST name the tournament and the match and wear the match's mix's accent color, as the table says, written in
English whatever the language and rendered as every card is (see BOT-017, BOT-018, BOT-019 and BOT-020). A card whose
chart is not in the match's mix's catalog MUST be left out.

| Part | What it holds |
|---|---|
| Header | a trophy and the tournament's name, small, above the match's name |
| One part per card not vetoed, in the match's order | the card's number, its difficulty and its song's name in bold, "· 🛡️ HELD" when it is protected, and the song's jacket |
| When any card is vetoed | a divider, then "VETOED", small, above each vetoed card's difficulty and its song's name struck through, with no jacket |
| Last | a divider, then "{to play} to play · {vetoed} vetoed · {held} held" |
| Footer | the mix's logo, its name and "· Chart Randomizer" |
| Button | "Spectate live", opening the match's spectate link |

#### Scenario: a draft with a veto and a protect
- **GIVEN** "R1" holds card 1 District 1 S17, card 2 Achluoias D24 vetoed and card 3 Gargoyle S19 protected
- **WHEN** it is pushed to Discord
- **THEN** the card lists card 1 and card 3, card 3 marked HELD, with Achluoias struck through under VETOED
- **AND** its last line reads "2 to play · 1 vetoed · 1 held"

### Requirement: TDRAW-016 What a refused change says
When New match, Rename, Redraw, Delete match, Push to Discord or a preset's Save is refused because the person may
not make it - or, for Rename, Redraw and Push to Discord, because the match is gone - the match MUST be left as it was
and the page MUST show the reason as a warning, in English in every locale, as the table says.

| Refused because | The warning |
|---|---|
| The person holds no role on the tournament, for New match, Redraw, Push to Discord or Delete match | "User is not authorized to operate this tournament's draws." |
| The person is not a Head TO, a TO or the maintainer, for Rename or Delete match | "User is not authorized to rename this tournament's matches." or "User is not authorized to delete this tournament's matches." |
| The person is not a Head TO, a TO or the maintainer, for a preset's Save | "User is not authorized to manage this tournament's randomizer settings." |
| The match no longer exists | "This draw no longer exists." |

#### Scenario: a role removed mid-event
- **GIVEN** PlayerFive's Assistant role on Bumble Bee Brawl was removed while their phone had "R1" open
- **WHEN** they create a match from New match
- **THEN** the page warns "User is not authorized to operate this tournament's draws."
- **AND** no match is created
