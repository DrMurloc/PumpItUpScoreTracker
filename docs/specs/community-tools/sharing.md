---
prefix: SHARE
claims:
  api: [GET api/v2/players, "GET api/v2/players/{playerId}"]
---
# Sharing - which players a tool can read, and how players share with it

## Purpose

A community tool reads players' scores through the v2 API with its tool key, and it reads only the players who share
with it. A player shares with a tool in one of two ways: by connecting to it directly, from the Community Tools
directory or a tool's invite page, or by sharing with all tools, which follows their Public profile setting on
`/Account`, `/Setup` and `/Communities`. This spec states which players a tool may read, what a tool needs before it may
take players, what connecting, disconnecting and blocking do, which tools can read a given player, the two API reads
that list and describe a tool's players, what merging or deleting an account does to the tools it made, and the one-time
notice that told players about Community Tools. The pages where a player connects and reviews their access, the
developer console, a tool's listing and the maker ban, PIUGame session mode, webhooks, and the credentials and
conventions every API call follows have their own specs. The tools themselves, and what they do with what they read, are
not described here.

## Requirements

### Requirement: SHARE-001 Which players a tool may read
A tool MUST read a player through the v2 player reads (see APIAUTH-006, APIAUTH-007) exactly when the table allows it,
from the next request after anything in the table changes; what each read then answers is that read's own spec's. A
tool whose maker is banned from making tools MUST read nobody, its own maker included, for as long as the ban stands,
and lifting the ban MUST give it back every player the table allows, since the ban removes no connection.

| How the player shares with the tool | The tool reads them |
|---|---|
| connected directly (see SHARE-004, SHARE-006, SHARE-011) | always, whatever the player's profile and whatever the tool's mode, kind or listing |
| sharing with all tools (see SHARE-002) | when the tool may take players (see SHARE-003) and accepts the all-tools share (see SHARE-005), listed or not, except a tool in PIUGame session mode, a listing-only tool and a tool the player blocked (see SHARE-008) |
| neither | never |

#### Scenario: a blocked tool among the pooled ones
- **GIVEN** PlayerOne shares with all tools, and "Example Planner" and "Example Digger" both take players and accept the all-tools share
- **AND** PlayerOne blocked "Example Digger"
- **WHEN** "Example Digger" calls `GET api/v2/players/{PlayerOne's id}`
- **THEN** the answer is `404`, as for a player who never shared

#### Scenario: a banned maker's tool
- **GIVEN** PlayerTwo connected to "Example Tracker" directly
- **AND** the maker of "Example Tracker" is banned from making tools
- **WHEN** "Example Tracker" calls `GET api/v2/players`
- **THEN** the page holds no rows

### Requirement: SHARE-002 Sharing with all tools follows the profile; a direct connection does not
A player MUST NOT share with all tools until it is turned on for them, so a new account, which starts private (see
VISIBLE-001), shares with no tool. Sharing with all tools MUST be turned on and off as ACCOUNT-009 and SETUP-007 state:
making the profile public on `/Account`, on `/Setup` or from `/Communities` (see CMAP-018) turns it on, making it
private on `/Account` or `/Setup` turns it off, and the switch a public profile carries on `/Account` and on
`/CommunityTools` (see TOOLDIR-018) sets it either way. A direct connection MUST hold whatever the player's profile, and
a tool that reads a player MUST be told of the profile as the table says.

| The player's profile | What a tool that reads them is told |
|---|---|
| public | `isPublic` `true` on their row (see SHARE-009) |
| private | `isPublic` `false` on their row, and an empty list from the sessions read (see SCOREAPI-009) |

#### Scenario: a private player with one direct connection
- **GIVEN** PlayerThree's profile is private and they connected to "Example Tracker" directly
- **WHEN** "Example Tracker" calls `GET api/v2/players`
- **THEN** the page holds PlayerThree, with `isPublic` `false`

### Requirement: SHARE-003 A tool takes players only while its maker has Discord linked
A tool MUST take players beyond its own maker only while its maker has Discord linked - a Discord sign-in method
connected to their account (see SIGNMETH-005) - except PIU Tracker, which MUST take players whatever its maker's
sign-in methods. A tool that may not take players MUST be left out of sharing with all tools and MUST refuse a
connection from anyone but its maker, sharing nothing, while the players already connected to it directly MUST stay
connected and readable.

#### Scenario: a maker unlinks Discord
- **GIVEN** PlayerFour shares with all tools and PlayerFive connected to "Example Digger" directly
- **WHEN** the maker of "Example Digger" disconnects their Discord sign-in method
- **THEN** "Example Digger" reads PlayerFive and no longer reads PlayerFour

#### Scenario: a connection pressed after the maker unlinked Discord
- **GIVEN** PlayerSix opened the invite page of "Example Sheet", and its maker then disconnected their Discord sign-in method
- **WHEN** PlayerSix presses Connect
- **THEN** nothing is shared and "Example Sheet" does not read PlayerSix

### Requirement: SHARE-004 A maker is connected to each tool they register
Registering a tool MUST connect its maker to it directly at once, so the tool reads its own maker from the start.

#### Scenario: a new tool
- **GIVEN** PlayerSeven registers "Example Tracker" and no other player shares with it, directly or by sharing with all tools
- **WHEN** "Example Tracker" calls `GET api/v2/players`
- **THEN** the page holds one row, PlayerSeven

### Requirement: SHARE-005 A tool accepts the all-tools share until its maker turns it off
A tool MUST accept the all-tools share from the moment it is registered, until its maker turns its "Accept players who
share with all tools" switch off (see CONSOLE-026). Turning it off MUST leave out every player who reaches the tool
only by sharing with all tools and MUST keep its direct connections, and turning it on again MUST bring those players
back.

#### Scenario: the maker turns the share off
- **GIVEN** PlayerEight shares with all tools and PlayerNine connected to "Example Planner" directly
- **WHEN** the maker of "Example Planner" turns "Accept players who share with all tools" off
- **THEN** "Example Planner" reads PlayerNine and not PlayerEight

### Requirement: SHARE-006 What connecting does
Connecting to a tool from the directory or an invite page (see TOOLDIR-010) MUST connect the player to it directly and
MUST lift any block the player set on that tool; a player who disconnected from the tool or blocked it before MUST be
connected again the same way. A connection that is refused (see SHARE-003, PGSESS-005) MUST share nothing.

#### Scenario: connecting again after a disconnect
- **GIVEN** PlayerTen connected to "Example Planner" directly and later disconnected from it, and does not share with all tools
- **WHEN** they connect to "Example Planner" again
- **THEN** "Example Planner" reads PlayerTen

### Requirement: SHARE-007 Which tools can read a player
The tools that can read a player MUST be every tool the player is connected to directly and every tool their sharing
with all tools reaches under SHARE-001's table, each counted once, and as connected directly when it is reached both
ways. This set is what the Community Tools directory lists (see TOOLDIR-003) and what the Account page counts (see
ACCOUNT-009).

#### Scenario: one tool reached both ways
- **GIVEN** PlayerEleven connected to "Example Tracker" directly and shares with all tools, which reaches "Example Tracker" and "Example Planner"
- **WHEN** they open `/CommunityTools`
- **THEN** "Example Planner" is listed through sharing with all tools
- **AND** "Example Tracker" is listed a single time, as connected directly

### Requirement: SHARE-008 What Disconnect and Block this tool do
Disconnect MUST end the player's direct connection to the tool. Block this tool MUST end any direct connection to the
tool and keep that tool out of the player's sharing with all tools, whatever its maker changes, until the player
connects to it again (see SHARE-006) or lifts the block, which MUST leave no direct connection; and it MUST NOT change
the player's sharing with any other tool. Where each is offered, and what the page says after, is stated in
TOOLDIR-011.

#### Scenario: blocking one pooled tool
- **GIVEN** PlayerTwelve shares with all tools, which reaches "Example Planner" and "Example Digger"
- **WHEN** they press Block this tool for "Example Digger"
- **THEN** "Example Planner" still reads PlayerTwelve, and "Example Digger" does not

### Requirement: SHARE-009 `GET api/v2/players` lists a tool's players
`GET api/v2/players` MUST answer a page of rows (see APICONV-006, APICONV-007), one for each player the credential may
read (see APIAUTH-007), in ascending order of `userId`, each row shaped as the table says. A player the credential may
read whose account is gone MUST be left out of the rows, though `total` still counts them.

| Field | What it holds |
|---|---|
| `userId` | the player's PIU Scores account id, the id every other `api/v2/players/{playerId}` read takes |
| `username` | the player's PIU Scores username, whether their profile is public or private |
| `country` | the country on their profile, by the name the site shows, or null when they set none |
| `avatarUrl` | the avatar the site shows for them |
| `isPublic` | `true` when their profile is public, `false` when it is private |
| `gameTag` | the official board tag linked to their account on Phoenix 2 (see IMPMAP-005), else the one linked on Phoenix, else null |

#### Scenario: a private player in the list
- **GIVEN** "Example Tracker" may read PlayerThirteen, whose profile is private and who has a Phoenix 2 board tag EXAMPLE#1234
- **WHEN** the tool calls `GET api/v2/players`
- **THEN** PlayerThirteen's row carries their username, `isPublic` `false` and `gameTag` `EXAMPLE#1234`

### Requirement: SHARE-010 `GET api/v2/players/{playerId}` describes one player
`GET api/v2/players/{playerId}` MUST answer with one row shaped as SHARE-009's for the player the path resolves to
(see APIAUTH-006). A player who resolves but whose account is gone MUST be answered `404` with the problem type
`not-found` and the detail "No player with that id is readable with this credential.".

#### Scenario: a personal token reads itself
- **GIVEN** PlayerFourteen's account has Phoenix and Phoenix 2 board tags linked
- **WHEN** a script calls `GET api/v2/players/me` with PlayerFourteen's personal token
- **THEN** the answer is PlayerFourteen's row, its `gameTag` the Phoenix 2 tag

### Requirement: SHARE-011 A merge moves the tools the account not kept made
When two accounts merge (see MERGE-010), every tool the account not kept made MUST move to the account kept, with
its keys, invite links, connected players, deliveries and history, and the account kept MUST be connected directly to
each tool that moved. When the account not kept is banned from making tools, none of its tools MUST move, and they
MUST be deleted with that account by the account purge (see PURGE-004). Undoing the merge MUST NOT move the tools
back (see MERGE-015).

#### Scenario: a maker merges their second account
- **GIVEN** PlayerFifteen's account not kept made "Example Tracker", which 12 players connected to
- **WHEN** the merge completes
- **THEN** "Example Tracker" belongs to the account kept and still reads its 12 players
- **AND** the account kept is connected to "Example Tracker" directly

### Requirement: SHARE-012 A deleted account's tools work until the purge takes them
The tools an account made MUST keep working, keys, connected players and webhooks alike, while the account is
scheduled for deletion (see DELDATA-013), and MUST be deleted whole by the account purge, with everything they hold,
so that every player who shared with them stops being read (see PURGE-004).

#### Scenario: during the seven days
- **GIVEN** PlayerSixteen made "Example Planner" and scheduled their account for deletion three days ago
- **WHEN** "Example Planner" calls `GET api/v2/players`
- **THEN** the page holds the players who share with it, as before

### Requirement: SHARE-013 The Community Tools notice shows once
A signed-in player who has never dismissed it MUST be shown the notice "Community tools can now use your scores" on
the next page they open that carries the app bar, except `/Setup`, which retires it unseen (see SETUP-010). It MUST
say "Players in the PIU community build things on top of your scores — pumbility planners, pattern analysis, Discord
rank bots. There's now a page where you can see them and choose who gets access.", then the lines and buttons the
table gives. Pressing any of its buttons MUST close it and mark it seen on the player's account (see ACCOUNT-014),
after which it MUST NOT show again on any device; Turn it off MUST then open `/Account`, and Browse tools
`/CommunityTools`.

| The player | The notice then says | Buttons |
|---|---|---|
| public and sharing with all tools | "Your profile is public, so sharing is on.", "Public profiles default to sharing, so tools can read your scores until you turn it off — which you can do any time from your Account page." and "Turning it off doesn't touch your profile. Your scores stay visible on PIU Scores either way." | Turn it off, Browse tools, Got it |
| any other | "Your profile is private, so nothing is shared." and "Nothing changed for you. You can still share with a single tool you trust using an invite link from its maker." | Browse tools, Got it |

#### Scenario: a public player turns it off
- **GIVEN** PlayerSeventeen is public, shares with all tools and has never dismissed the notice
- **WHEN** they press Turn it off
- **THEN** `/Account` opens
- **AND** the notice does not show on any page afterwards
