---
prefix: TOURN
claims:
  routes: [/Tournament/Join/{Token:guid}]
  api: [GET api/tournaments]
---
# Tournaments - listed tournaments, running one, and its staff

## Purpose

A tournament on PIU Scores is either listed - a tournament the maintainer curates, which partner tools read through
`GET api/tournaments` and which can be highlighted in the Compete menu - or unlisted, the small kind any signed-in
player makes from the Chart Randomizer to run a bracket's draws. Whoever makes one is its Head TO, and brings helpers
in by handing out invite links that make the person who follows one a TO or an Assistant; the Head TO and the
maintainer manage the staff, the invite links and the Discord channel the tournament's draws are pushed to, from
Manage tournament on the Chart Randomizer. This spec states who holds a role on a tournament and what each role may
manage, the invite links and the page they open, the Discord channel setting, the listing the API serves, which
tournaments are highlighted, and what deleting or merging an account does to a role. Running a tournament's draws -
matches, presets, protect and veto, Full screen and Push to Discord - has its own spec (see TDRAW-002), as do the
Chart Randomizer's own controls (see RAND-013), the March of Murlocs boards (see MOM-005) and a tournament's
qualifiers (see QUAL-019). Discord's behavior is not described here.

## Requirements

### Requirement: TOURN-001 Three staff roles, one per player per tournament
A tournament's staff MUST be its Head TO, its TOs and its Assistants, shown by those names, and a player MUST hold at
most one role on a tournament, gained and lost only as the first table says. The maintainer MUST be able to do on any
tournament everything its Head TO can without holding a role, and each role MUST manage only what the second table
marks.

| What happens | The player's role on the tournament |
|---|---|
| They make the tournament with Run as tournament | Head TO |
| They follow one of its invite links, holding no role on it | the role the link carries (see TOURN-005) |
| They follow one of its invite links, already holding a role on it | the role they already held, neither raised nor lowered |
| The Head TO or the maintainer removes them (see TOURN-004) | none |
| They delete their tournament results, or their account is purged (see TOURN-009) | none |

| Who | The tournament's staff, invite links and Discord channel | Its qualifiers admin (see QUAL-019) | Its matches, presets and Push to Discord |
|---|---|---|---|
| Head TO | yes | yes | as TDRAW-002 gives |
| TO | no | yes | as TDRAW-002 gives |
| Assistant | no | no | as TDRAW-002 gives: every role protects and vetoes (see RAND-012) |
| the maintainer | yes | yes | as TDRAW-002 gives |
| anyone else | no | no | no |

#### Scenario: an organizer follows an Assistant link
- **GIVEN** PlayerOne is the Head TO of Bumble Bee Brawl
- **WHEN** PlayerOne follows one of Bumble Bee Brawl's Assistant invite links
- **THEN** PlayerOne is still its Head TO

### Requirement: TOURN-002 Any signed-in player makes an unlisted tournament
Run as tournament (see RAND-013) MUST make a new unlisted tournament under the name given, with the spaces around it
dropped, and make the signed-in player who made it its Head TO; a visitor who has not signed in MUST NOT be able to make
one. An unlisted tournament MUST NOT be in `GET api/tournaments` and MUST NOT be highlighted; its staff MUST reach it
from Running for on the Chart Randomizer, and anyone else only by its address.

#### Scenario: a bracket for the weekend
- **GIVEN** PlayerThree holds no tournament role
- **WHEN** PlayerThree makes "  Saturday Bracket  " with Run as tournament
- **THEN** PlayerThree is the Head TO of an unlisted tournament named "Saturday Bracket"
- **AND** `GET api/tournaments` does not list it

### Requirement: TOURN-003 Listing and highlighting are the maintainer's
Listing, unlisting and highlighting a tournament MUST NOT be offered on any page or by any API: a tournament made on
the site stays unlisted (see TOURN-002), and which tournaments are listed and highlighted is the maintainer's to keep,
outside the site's pages.
Apart from the March of Murlocs boards, which the Compete menu leaves out (see NAV-006), a tournament MUST be
highlighted only while it is listed and marked highlighted, and each highlighted tournament MUST join the Compete menu
as NAV-006 says.

#### Scenario: a listed tournament the maintainer highlights
- **GIVEN** the listed tournament "Example Stamina Cup" is not highlighted
- **WHEN** the maintainer marks its record highlighted
- **THEN** it joins the Compete menu (see NAV-006)

### Requirement: TOURN-004 The Staff section
Manage tournament (see TDRAW-007) MUST hold a Staff section for the Head TO and the maintainer only, listing every
staff member by their name and role - Head TOs first, then TOs, then Assistants - with Remove on every row but the
viewer's own. Remove MUST ask "Tap again" before it acts, and MUST then take that person's role away at once, so their
next staff action is refused (see TDRAW-016). A Head TO MUST NOT be able to remove themselves. The section's messages MUST read in English in every language.

| Case | What happens |
|---|---|
| The viewer's own row | no Remove |
| Remove, pressed once | it reads "Tap again"; nothing is removed |
| The person pressing Remove is no longer the Head TO | "User is not authorized to remove this tournament's staff.", in English whatever the page's language; nobody is removed |

#### Scenario: removing a helper
- **GIVEN** PlayerFive is an Assistant on Bumble Bee Brawl
- **WHEN** its Head TO presses Remove on PlayerFive's row, then "Tap again"
- **THEN** PlayerFive holds no role on Bumble Bee Brawl
- **AND** Bumble Bee Brawl is no longer in PlayerFive's Running for

### Requirement: TOURN-005 Invite links bring helpers in
The Staff section MUST let the Head TO and the maintainer create an invite link for a Role, TO or Assistant, Assistant
picked at first, that Expires after 1 day, after 7 days or never ("No expiry"), 7 days picked at first, counted from
the moment it is created. Create invite MUST copy the new link, `/Tournament/Join/{its token}` on PIU Scores, and say
"Invite link copied — drop it in your staff channel", in English in every language like the section's other
messages. The section MUST list every invite link the tournament has, an
expired one included, each with its role, "No expiry" or "Expires" and its date, a copy button that copies it again
with the same message, and a revoke button that deletes it at once. A link MUST grant its role to everyone who
follows it, as many times as it is followed, until it expires or is revoked (see TOURN-006).

#### Scenario: a link for the volunteers
- **GIVEN** PlayerOne is the Head TO of Bumble Bee Brawl
- **WHEN** PlayerOne picks Assistant and 1 day and presses Create invite
- **THEN** an Assistant link that expires a day later is copied
- **AND** the section lists it with its role and its expiry date

### Requirement: TOURN-006 Following an invite link
`/Tournament/Join/{Token}` MUST answer as the table says, its page title reading "Join Tournament".

| Who follows it | The link | What happens |
|---|---|---|
| a visitor who has not signed in | any | "Log in to join this tournament" and "Open this invite link again after logging in.", with a Login button to `/Login` carrying no return address (see SIGNIN-008) |
| a signed-in player | one of a tournament's links, not expired | they take its role as TOURN-001 says, the page says "You're in! This tournament is now available on the randomizer." and opens `/ChartRandomizer?tournament=` with the tournament's id |
| a signed-in player | expired, revoked or never made | "This invite link is invalid or has expired" and "Ask the tournament organizer for a fresh link."; no role is granted |

#### Scenario: an expired link
- **GIVEN** a Bumble Bee Brawl TO link that expired yesterday
- **WHEN** PlayerSix, signed in, follows it
- **THEN** the page reads "This invite link is invalid or has expired"
- **AND** PlayerSix holds no role on Bumble Bee Brawl

#### Scenario: a link opened before signing in
- **GIVEN** a visitor who has not signed in
- **WHEN** they follow a Bumble Bee Brawl Assistant link
- **THEN** the page reads "Log in to join this tournament"
- **AND** no role is granted

### Requirement: TOURN-007 The tournament's Discord channel
A tournament's head organizer, or the maintainer, MUST be the one who sets the Discord channel its draws are pushed to,
and its staff push draws there (see TDRAW-014). Manage tournament MUST hold a Discord section for the Head TO and the
maintainer only, whose Channel ID field and Save MUST set the channel as the table says, and the channel MUST be read
only by the tournament's staff and the maintainer. The section's messages MUST read in English in every language.

| What Save is given in Channel ID | What happens |
|---|---|
| nothing, or only spaces | the channel is cleared, Push to Discord is no longer offered, and the page says "Discord channel cleared" |
| a channel ID, digits only, with or without spaces around it | it becomes the tournament's channel, and the page says "Discord channel saved" |
| anything else | refused: "That doesn't look like a channel ID — right-click the channel in Discord and Copy Channel ID"; the channel is unchanged |
| anything, from someone who is no longer the Head TO | "User is not authorized to configure this tournament's Discord channel.", in English whatever the page's language; the channel is unchanged |

#### Scenario: a channel ID pasted with a stray space
- **GIVEN** Bumble Bee Brawl has no Discord channel
- **WHEN** its Head TO saves " 1234567 " in Channel ID
- **THEN** the page says "Discord channel saved"
- **AND** its staff are offered Push to Discord

#### Scenario: a channel name instead of an ID
- **GIVEN** Bumble Bee Brawl has a Discord channel
- **WHEN** its Head TO saves "#draws" in Channel ID
- **THEN** the page warns "That doesn't look like a channel ID — right-click the channel in Discord and Copy Channel ID"
- **AND** the channel is unchanged

### Requirement: TOURN-008 The tournaments API lists the listed tournaments and the boards
`GET api/tournaments` takes a player's personal token (see APIAUTH-001) and no mix (see APICONV-001), and MUST answer
with every listed tournament and every March of Murlocs board of every season, each as its `id`, its `type` -
`Stamina`, `Match` or `CoOp`, and `Stamina` for every board - and its `name`, named as the table says. It MUST NOT list
an unlisted tournament, and a change to what it lists MUST reach it within an hour.

| The entry | Its `name` |
|---|---|
| a listed tournament | its name |
| a board of a season whose name starts "March of Murlocs", letter case ignored | the season's name |
| a board of any other season | "March of Murlocs " and the season's name |
| a board of a quarterly season, or of a season with more than one board | either of the above, then " - Singles" or " - Doubles" for the board's chart type |

#### Scenario: a quarterly season's boards
- **GIVEN** the season "Winter 2025" has a Singles board and a Doubles board
- **WHEN** a tool calls `GET api/tournaments` with a personal token
- **THEN** the answer holds "March of Murlocs Winter 2025 - Singles" and "March of Murlocs Winter 2025 - Doubles", each of `type` `Stamina`

### Requirement: TOURN-009 A tournament outlives the people who ran it
When a player deletes their tournament results (see DELDATA-006) or their account is purged (see PURGE-004), their role
on every tournament MUST be deleted, and MUST stop working within an hour; a merge MUST NOT move a role to the account
kept (see MERGE-010). The tournament MUST keep its other staff, its invite links, its Discord channel and its matches
(see RAND-014), and a tournament left with no Head TO MUST have its staff, invite links and Discord channel managed by
the maintainer alone.

#### Scenario: the Head TO's account is purged
- **GIVEN** PlayerSeven is the Head TO of Bumble Bee Brawl, which has a TO and an unexpired Assistant link
- **WHEN** PlayerSeven's account is purged
- **THEN** Bumble Bee Brawl's TO still runs its draws
- **AND** its Assistant link still grants the Assistant role
