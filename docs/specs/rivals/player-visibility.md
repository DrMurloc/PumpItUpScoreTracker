---
prefix: VISIBLE
---
# Public and private profiles - who can see a player

## Purpose

Every PIU Scores account is public or private, and a new account starts private. A public player can be seen by
anyone, a visitor who is not signed in included. A private player can be seen by themselves, by the members of the
user-created communities they belong to, and by the players who hold them as a rival. This spec states that rule, the
pages and reads that apply it, what a private player is told before a community makes them visible, and how a row on
a leaderboard, a feed, a roster or the site search marks you, your rivals and the members of your communities. Some
surfaces show a player on terms of their own: a public chart comment shows its author whatever their profile (see
COMMENT-012), a tool reads the players its sharing rules allow (see SHARE-001), and a Discord post renders as the
bot's rules say (see BOT-017). Adding, removing and blocking rivals, and what becomes of a rival when its target goes
private, are the rivals spec's (see RIVAL-007, RIVAL-012); communities, their members and World have their own spec.

## Requirements

### Requirement: VISIBLE-001 A profile is public or private, and a new one is private
Every account MUST be either public or private. A new account MUST start private (see SIGNIN-005), and its player MUST
be able to change it with Who can see you on `/Account` (see ACCOUNT-008) or the Public profile switch on `/Setup`
(see SETUP-007). Switching MUST change what the table says, each as its own rule states.

| What follows the switch | Becoming public | Becoming private | Its rule |
|---|---|---|---|
| who may see the player | everyone | the viewers VISIBLE-002 names | VISIBLE-002 |
| sharing with all tools | turned on | turned off | ACCOUNT-009, SETUP-007 |
| the World community | the player joins it | the player leaves it | CMTY-012 |
| the players who hold the player as a rival | they keep the rival | they keep the rival | RIVAL-012 |

| Other ways an account becomes private | Its rule |
|---|---|
| its player schedules it for deletion | DELDATA-013 |
| it is the account not kept in a merge | MERGE-011 |

#### Scenario: a new account
- **GIVEN** a visitor has never signed in to PIU Scores
- **WHEN** they sign in for the first time
- **THEN** their new account is private

### Requirement: VISIBLE-002 Who may see a player
A public player MUST be visible to everyone, a visitor who is not signed in included. A private player MUST be visible
to themselves, to members of the user-created communities they belong to, and to players holding a rival edge onto
them. A community grants this to a viewer who is a member of it alongside the player, and a rival edge grants it to
the player who holds the edge, the one whose rivals list names the private player.

| Basis | Who it lets see the player | A public player | A private player |
|---|---|---|---|
| a public profile | everyone, a visitor who is not signed in included | yes | - |
| being the player | the player themselves | yes | yes |
| a shared user-created community | a member of a user-created community the player belongs to | yes | yes |
| a rival edge | a player who holds the player as a rival | yes | yes |

#### Scenario: a private player seen through a community
- **GIVEN** PlayerTwo's profile is private, and PlayerThree and PlayerTwo are both members of the user-created community Example Crew
- **WHEN** PlayerThree opens PlayerTwo's player page
- **THEN** the page shows PlayerTwo

#### Scenario: a private player seen through a rival edge
- **GIVEN** PlayerFour's profile is private, shares no community with PlayerFive, and PlayerFive holds PlayerFour as a rival
- **WHEN** PlayerFive opens PlayerFour's player page
- **THEN** the page shows PlayerFour

#### Scenario: a public player seen by a visitor
- **GIVEN** PlayerSix's profile is public
- **WHEN** a visitor who is not signed in opens PlayerSix's player page
- **THEN** the page shows PlayerSix

### Requirement: VISIBLE-003 The surfaces that show a player follow the rule or narrow it
Each surface in the table MUST show a player to the viewers the table names, as its own rule states. The player
page, the site search, the player search on `/Rivals` and the You vs comparison MUST apply VISIBLE-002 as it stands
each time they are opened or searched, so a viewer who has just joined a community or added a rival sees that
community's members or that rival there from the next time.

| Surface | A public player, to | A private player, to | Its rule |
|---|---|---|---|
| the player page `/Player/{id}` | everyone | the viewers VISIBLE-002 names | PLAYER-002 |
| the PIU Scores Leaderboards' boards | everyone | the viewers VISIBLE-002 names | BOARDS-002 |
| the boards of By the Numbers | everyone | the player themselves | NUMBERS-011 |
| `In Numbers` on the player page | everyone | the player themselves | PLAYER-016 |
| the leaderboard in the windows of `/Account` | the player whose page it is | that player, when they may see them by VISIBLE-002 and so may the viewer the board is drawn for | ACCOUNT-024 |
| a community's rankings and its member list, a country's, a big region's or a state's among them | everyone who may read them | the player themselves and the community's members | CMTY-006 |
| the faces and the latest sessions on `/Communities` and on a community's page, a country's, a big region's or a state's among them | everyone who may read them | the player themselves and the community's members, their big wins alone; on the map of the whole world nobody | ACTIVITY-007 |
| the site search's `Players` section | everyone | the viewers VISIBLE-002 names | SEARCH-007 |
| the You vs comparison on a player page | every signed-in player but themselves | the signed-in viewers VISIBLE-002 names, but themselves | H2H-001 |
| the player search under the add form on `/Rivals` | every signed-in player but themselves | the signed-in viewers VISIBLE-002 names, but themselves | RIVAL-006 |
| the peer list of the `Account Stats` home widget | the signed-in player whose peer they are | the signed-in player whose peer they are, when VISIBLE-002 names them | PROGWID-006 |
| the player's `Sessions` page | everyone | the player themselves | SESSION-001 |
| the player's `Phoenix Recap` | everyone | the player themselves, signed in | RECAP-004 |
| the player's recap | everyone | the player themselves, signed in | DECK-013 |
| their name and picture in somebody else's recap | whoever may open that recap | those of them VISIBLE-002 names | DECK-014 |
| `GET api/v2/players/{playerId}/sessions` | every credential that may address the player | the player's own personal token | SCOREAPI-009 |

#### Scenario: a private community member's sessions
- **GIVEN** PlayerTwo's profile is private, and PlayerThree shares the user-created community Example Crew with them
- **WHEN** PlayerThree opens PlayerTwo's `Sessions` page
- **THEN** PlayerThree is sent to `/`

#### Scenario: a newly shared community
- **GIVEN** PlayerSeven's profile is private, and PlayerEight has just joined Example Crew, of which PlayerSeven is a member
- **WHEN** PlayerEight types "PlayerSeven" in the site search
- **THEN** PlayerSeven is listed

### Requirement: VISIBLE-004 A private player accepting a community invite is told first
A signed-in player whose profile is private, as their sign-in carries it (see SIGNIN-012), who presses "Accept invite &
join" on `/Communities/Invite/{InviteCode:guid}` MUST first be shown a dialog headed "Your scores will be visible" and
saying "Your profile is private. Joining this community makes your scores visible to everyone in it — on its
leaderboards, player pages, and comparisons. You'll stay hidden everywhere else.", and MUST join only on "I understand
— join"; "Cancel" MUST close the dialog without joining. A player whose profile is public MUST join on the first press,
with no dialog.

#### Scenario: a private player cancels
- **GIVEN** PlayerEleven's profile is private, and they pressed "Accept invite & join" on an invite link to Example Crew
- **WHEN** they press "Cancel" in the dialog
- **THEN** PlayerEleven is not a member of Example Crew

#### Scenario: a public player joins at once
- **GIVEN** PlayerTwelve's profile is public and they hold an invite link to Example Crew
- **WHEN** they press "Accept invite & join"
- **THEN** PlayerTwelve is a member of Example Crew and no dialog is shown

### Requirement: VISIBLE-005 A row is marked as you, your rival or your community's member
Where a leaderboard, a feed, a roster or the site search marks the rows of site players, a row MUST carry at most one
mark, the first line of the table that fits, and a list that marks the members of the viewer's communities MUST mark
the viewer's rivals too. Four lists mark less, as their own rules say: the `/Rivals` page's feed and its `Rivals of
you` list mark only the members of the viewer's communities, green (see RIVAL-008, RIVAL-018); the home page's
highlights feed follows the table only while it shows both communities and rivals, and then marks green every winner
its community half brought, World members included (see COMPWID-016); and the `Account Stats` home widget's peer list
follows it only for the sources of peers the viewer picked (see PEERS-003, PROGWID-007). A community MUST mark its
members only when it is one the viewer belongs to, World and the places aside. A countryman MUST NOT get
a mark; on `/WeeklyCharts` alone the viewer's flag stands after their name (see WEEKPAGE-013). The marks MUST be the
same colors in every theme, the rival, community and split marks each a tint across the row with a bar down each edge.
The site search MUST say the mark in words, or as an icon, instead (see SEARCH-022).

| Order | The row's player | The mark |
|---|---|---|
| 1 | the viewer, where the list marks the viewer | blue |
| 2 | a rival of the viewer and a member of one of their communities | split: red at the left edge and its half of the row, green at the right |
| 3 | a rival of the viewer | red |
| 4 | a member of one of the viewer's communities | green |
| 5 | anyone else | no mark |

#### Scenario: a rival who shares a community
- **GIVEN** PlayerThirteen holds PlayerFourteen as a rival, and both are members of Example Crew
- **WHEN** PlayerThirteen opens a chart's leaderboard on which PlayerFourteen has a score
- **THEN** PlayerFourteen's row is split, red at the left and green at the right

#### Scenario: a countryman is not marked
- **GIVEN** PlayerFifteen and PlayerSixteen share only the country community of Peru, and neither holds the other as a rival
- **WHEN** PlayerFifteen opens a leaderboard on which PlayerSixteen has a row
- **THEN** PlayerSixteen's row carries no mark
