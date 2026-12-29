---
prefix: TOURN
claims:
  routes: [/Tournament/Join/{Token:guid}]
  api: [GET api/tournaments]
---
# Tournaments - listed tournaments, running one, and its staff

## Purpose

A tournament on PIU Scores is either listed - a tournament the maintainer curates, which partner tools read through
`GET api/tournaments` and which can be highlighted under Compete in the menu - or unlisted, the small kind any
signed-in player makes from the Chart Randomizer to run a bracket's draws. Whoever makes one is its Head TO, and
brings helpers in by handing out invite links that make the person who follows one a TO or an Assistant; the Head TO
and the maintainer manage the staff, the invite links and the Discord channel the tournament's draws are pushed to,
from Manage tournament on the tournament's page. This spec states who holds a role on a tournament and what each role
may manage, how a player makes a tournament and finds the ones they run, the invite links and the page they open, the
Discord channel setting, the listing the API serves, which tournaments are highlighted, and what deleting or merging
an account does to a role. A tournament's page and its draws - matches, presets, protect and veto, and Push to
Discord - have a spec of their own (see TDRAW-017), as do the March of Murlocs boards (see MOM-005) and a tournament's
qualifiers (see QUAL-019). Discord's behavior is not described here.

## Requirements

### Requirement: TOURN-001 Three staff roles, one per player per tournament
A tournament's staff MUST be its Head TO, its TOs and its Assistants, shown by those names, and a player MUST hold at
most one role on a tournament, gained and lost only as the first table says. The maintainer MUST be able to do on any
tournament everything its Head TO can without holding a role, and each role MUST manage only what the second table
marks.

| What happens | The player's role on the tournament |
|---|---|
| They make the tournament (see TOURN-002) | Head TO |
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
Create, under New tournament in the Tournaments window (see TOURN-010), MUST make a new unlisted tournament under the
name given, with the spaces around it dropped, make the signed-in player who pressed it its Head TO, and open its page
(see TDRAW-017). A blank name MUST be refused with "Give it a name.", and a visitor who has not signed in MUST NOT be
able to make one. An unlisted tournament MUST NOT be in `GET api/tournaments` and MUST NOT be highlighted; its staff
MUST reach it from Tournaments, and anyone else only by its address.

#### Scenario: a bracket for the weekend
- **GIVEN** PlayerThree holds no tournament role
- **WHEN** PlayerThree makes "  Saturday Bracket  " in Tournaments
- **THEN** PlayerThree is the Head TO of an unlisted tournament named "Saturday Bracket", and its page opens
- **AND** `GET api/tournaments` does not list it

### Requirement: TOURN-003 Listing and highlighting are the maintainer's
Listing, unlisting and highlighting a tournament MUST NOT be offered on any page or by any API: a tournament made on
the site stays unlisted (see TOURN-002), and which tournaments are listed and highlighted is the maintainer's to keep,
outside the site's pages.
Apart from the March of Murlocs boards, which the menu does not list this way (see NAV-006), a tournament MUST be
highlighted only while it is listed and marked highlighted, and each highlighted tournament MUST join Compete in the
menu as NAV-006 says.

#### Scenario: a listed tournament the maintainer highlights
- **GIVEN** the listed tournament "Example Stamina Cup" is not highlighted
- **WHEN** the maintainer marks its record highlighted
- **THEN** it joins Compete in the menu (see NAV-006)

### Requirement: TOURN-004 The Staff section
Manage tournament (see TOURN-012) MUST list every staff member under Staff by their name and role - Head TOs first,
then TOs, then Assistants - with Remove on every row but the viewer's own. Remove MUST ask "Remove {0}?" with the
person's name before it acts, and MUST then take that person's role away at once, so their next staff action is
refused (see TDRAW-016). A Head TO MUST NOT be able to remove themselves.

| Case | What happens |
|---|---|
| The viewer's own row | no Remove |
| Remove, pressed once | it asks "Remove {0}?"; nothing is removed |
| The person pressing Remove is no longer the Head TO | "User is not authorized to remove this tournament's staff.", in English whatever the page's language; nobody is removed |

#### Scenario: removing a helper
- **GIVEN** PlayerFive is an Assistant on Bumble Bee Brawl
- **WHEN** its Head TO presses Remove on PlayerFive's row, and Remove again under "Remove PlayerFive?"
- **THEN** PlayerFive holds no role on Bumble Bee Brawl
- **AND** Bumble Bee Brawl is no longer among PlayerFive's Tournaments

### Requirement: TOURN-005 Invite links bring helpers in
Manage tournament MUST let the Head TO and the maintainer create an invite link, under Invites, for a Role, TO or
Assistant, Assistant picked at first, that Expires after 1 day, after 7 days or never ("No expiry"), 7 days picked at
first, counted from the moment it is created. Create invite MUST copy the new link, `/Tournament/Join/{its token}` on
PIU Scores, and say "Link copied"; pressed twice in a hurry it MUST make one link (see RAND-029). The section MUST
list every invite link the tournament has, an expired one included, each with its role, "No expiry" or "Expires" and
its date, a copy button that copies it again with the same message, and a revoke button that deletes it at once. A
link MUST grant its role to everyone who follows it, as many times as it is followed, until it expires or is revoked
(see TOURN-006).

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
| a signed-in player | one of a tournament's links, not expired | they take its role as TOURN-001 says, the page says "You're in! This tournament is now available on the randomizer." and opens the tournament's page (see TDRAW-017) |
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
A tournament's Head TO, or the maintainer, MUST be the one who sets the Discord channel its matches are pushed to, and
its staff push them there (see TDRAW-014). Manage tournament (see TOURN-012) MUST hold a Channel ID field and Save
under Discord, which MUST set the channel as the table says, and the channel MUST be read only by the tournament's
staff and the maintainer.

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

### Requirement: TOURN-010 Tournaments lists the ones a player runs
Tournaments, in the Chart Randomizer's menu, MUST be offered to a signed-in player, and MUST NOT to a visitor. It MUST
open a window with every tournament the player holds a role on, listed and unlisted, the one they joined last first,
each with its name, their role and the number of its active matches, "4 active", while it has any (see TDRAW-018); a
press MUST open its page (see TDRAW-017). Under them, New tournament MUST take a Tournament Name and Create (see
TOURN-002), and MUST say "Only people with a link see it".

#### Scenario: a helper on the day
- **GIVEN** PlayerTwo is an Assistant on Bumble Bee Brawl, which has four active matches and five that are done
- **WHEN** they open Tournaments
- **THEN** "Bumble Bee Brawl" is there with "Assistant" and "4 active"

### Requirement: TOURN-011 A running tournament is one press away from a player's own randomizer
While a tournament that a signed-in player holds a role on has an active match (see TDRAW-018), a line over their own
Chart Randomizer MUST name it with the number of its active matches, and MUST open its page. With several such
tournaments the line MUST name the one whose matches changed last. It MUST NOT stand there in match mode, nor on a
tournament's own page.

#### Scenario: back at the venue
- **GIVEN** PlayerOne is the Head TO of Bumble Bee Brawl, which has four active matches
- **WHEN** they open `/ChartRandomizer`
- **THEN** a line over their own draw reads "Bumble Bee Brawl" and "4 active"
- **AND** a press on it opens Bumble Bee Brawl's page

### Requirement: TOURN-012 Manage tournament is the Head TO's
Manage tournament MUST be in the menu of a tournament's page for its Head TO and the maintainer, and for nobody else,
while no match is large (see TDRAW-021). It MUST hold, in one window, the tournament's staff (see TOURN-004), its
invite links (see TOURN-005) and its Discord channel (see TOURN-007), and what it is told MUST hold at once.

#### Scenario: a TO looks for the invites
- **GIVEN** PlayerThree is a TO on Bumble Bee Brawl
- **WHEN** they open the menu of its page
- **THEN** it holds no Manage tournament
