---
prefix: CMTY
claims:
  routes: [/Communities, /Communities/Invite/{InviteCode:guid}]
---
# Communities - the directory, joining, leaving, invites, World and regions

## Purpose

A community is a group of PIU Scores players ranked on the site's own scores. Players create their own - Public,
Invite Required or Private - and the site keeps two kinds of its own: World, and one community for each place (see
PLACE-001). The `/Communities` directory lists them for everyone, and there signed-in players create a community, join
a public one and leave one; an invite link opens a community that needs one. World and the places a player lives in
are never joined by hand: they follow each account's Public setting, country and state (see PLACE-003). This spec
states the directory, who may read a community, how a player joins and leaves, invite links and their page, World and
the country communities, and what deleting "Community memberships" removes. A community's rankings (see CBOARD-001),
its members' roles, permissions and bans (see MEMBERS-002), its Discord title roles (see ROLES-010), its Discord feeds
(see FEEDS-001) and the bot's commands (see BOT-004) have their own specs; whether a profile is public, a new one
being private, is VISIBLE-001's, and who may see a private player VISIBLE-002's. Discord is named here only for the
directory's invitation to add the PIU Scores bot; what Discord does with it is not described here.

## Requirements

### Requirement: CMTY-001 The directory is open to everyone, in four blocks
`/Communities` MUST open for everyone, a visitor who is not signed in included, headed "Communities" with "Your
groups, your region, and the world.", and MUST show the blocks in the table, each community in exactly one of them.
A community MUST count as World or a country community when the site made it as one, when it is named "World", or
when its name is a country on the site's list of countries. A community with no member MUST NOT be listed. Below the
regions the page MUST say "World and regions follow your account's country and public setting — no invites, no
roles." On a screen at most 820 pixels wide the blocks MUST stack World, Your Communities, Explore, then the regions;
on a wider one World sits over the regions in a column beside Your Communities and Explore.

| Block | What it lists | Order |
|---|---|---|
| World | the World community (see CMTY-003) | - |
| Your Region | the country community named by the country the player's sign-in carries (see SIGNIN-012), when the directory lists it; otherwise, a visitor who is not signed in included, "Set your country on your account page to join a region." | - |
| Browse regions | every other country community | most members first |
| Your Communities | the communities the signed-in player belongs to, World and the country communities aside, a Private one included; with none, "You haven't joined any communities yet — find one below or create your own.", which a visitor who is not signed in sees too | most members first |
| Explore | every Public and Invite Required community the viewer does not belong to, World and the country communities aside | most members first |

#### Scenario: a club and a country land in their own blocks
- **GIVEN** PlayerOne, signed in with the country Peru, belongs to Example Crew, and the site holds World, Peru, Chile and the Public community Sample Club
- **WHEN** PlayerOne opens `/Communities`
- **THEN** Peru is under Your Region and Chile under Browse regions
- **AND** Example Crew is under Your Communities and Sample Club under Explore

### Requirement: CMTY-002 What a community's card shows
Each community in the directory but World (see CMTY-003) MUST show its name, the count "{0} members" and its
competitive range when it has one, and MUST open `/Community/Leaderboard?CommunityName=<its name>` (see CBOARD-001)
from a "Rankings" button - or, under Browse regions, from its name. A card under Your Communities or Explore MUST also show the first two characters
of the name in capitals as its avatar and the privacy chip "Public", "Invite Required" or "Private"; a card under
Your Communities MUST add "Creator" or "Admin" when that is the player's role there. The count MUST include every
player holding a membership in the community, banned players included. The range MUST read the Singles and the
Doubles competitive levels (see RATING-008) of the community's members, each side over the members whose level on
that side is at least 5, on the mix in view (see CURMIX-005), or on Phoenix when the mix in view has no PUMBILITY, as
"S <lowest> - <highest>" and "D <lowest> - <highest>", each to one decimal; a side no member reaches MUST be left out,
and a community neither side reaches MUST show no range. A range MUST be at most a day old. A country community MUST
show its country's flag beside its name.

#### Scenario: a club's range
- **GIVEN** Example Crew's members have Singles competitive levels 5.2, 14.0 and 22.4, and Doubles competitive levels 9.1 and 18.4, on Phoenix 2, the mix in view
- **WHEN** a visitor opens `/Communities`
- **THEN** Example Crew's card reads "S 5.2 - 22.4" and "D 9.1 - 18.4"

#### Scenario: nobody reaches level 5
- **GIVEN** every member of Sample Club has Singles and Doubles competitive levels below 5 on the mix in view
- **WHEN** a visitor opens `/Communities`
- **THEN** Sample Club's card shows no range

### Requirement: CMTY-003 The World card
The World card MUST be headed "World" with "Everyone who has gone public", and MUST show "Members" with World's count,
counted as CMTY-002 counts, 0 while the directory does not list World, its competitive range when it has one, and,
while World is listed, "Rankings", which opens `/Leaderboards/Rankings`. For a signed-in player whose PUMBILITY is
above 0 on the mix CMTY-002 reads, it MUST also show "Your PUMBILITY" as a whole number, and for a signed-in player
whose sign-in carries a private profile (see SIGNIN-012) it MUST offer "Join by going public", which opens `/Account`.

#### Scenario: a private player is shown the way in
- **GIVEN** PlayerTwo is signed in, and their sign-in carries a private profile
- **WHEN** they open `/Communities`
- **THEN** the World card offers "Join by going public", which opens `/Account`

### Requirement: CMTY-004 What each viewer may do from the directory
The directory MUST offer each viewer exactly the controls in the table. A join or a leave MUST move the card between
Explore and Your Communities as soon as it succeeds; a failure MUST say "There was an error while joining the
community" or "There was an error while leaving the community" and leave the card where it was. While a join or a
leave is in progress the Join and Leave buttons MUST be off.

| Control | Offered to | Where |
|---|---|---|
| "Rankings" | everyone | every card; under Browse regions, the community's name instead |
| "Create Community" | a signed-in player | beside the page's heading (see CMTY-005) |
| "Join" | a signed-in player | a Public community's card under Explore |
| "Leave" | a signed-in player | each card under Your Communities but those they created |
| "Join by going public" | a signed-in player whose sign-in carries a private profile | the World card (see CMTY-003) |

#### Scenario: an Invite Required community offers no Join
- **GIVEN** PlayerThree is signed in and does not belong to the Invite Required community Example Crew
- **WHEN** they open `/Communities`
- **THEN** Example Crew's card under Explore offers "Rankings" and no "Join"

#### Scenario: the creator cannot leave from the directory
- **GIVEN** PlayerFour created Sample Club and belongs to Example Crew
- **WHEN** they open `/Communities`
- **THEN** Example Crew's card offers "Leave" and Sample Club's card does not

### Requirement: CMTY-005 Creating a community
"Create Community" MUST open a dialog with a "Community name" field taking up to 50 characters and the privacy choice
"Public", "Invite Required" or "Private", "Invite Required" already picked, with "Close" and "Create". While a name is
typed the dialog MUST check it, and when a community or a place (see PLACE-008) already has that name MUST say "A
community with this name already exists." and keep "Create" off. "Create" with no name MUST say "Must give the
community a name." and create nothing. A created community MUST take the name as typed, without its leading and
trailing spaces, and the privacy picked, MUST make the player its creator and its first member, and MUST appear at
once under Your Communities marked "Creator"; a name another community took in the meantime MUST be refused with "A
community with this name already exists." "Create" with a name of only spaces MUST be treated as no name. An account
scheduled for deletion is refused as DELDATA-014 says. The creator alone may later change the privacy (see
MEMBERS-012).

#### Scenario: creating a community
- **GIVEN** no community is named Example Crew
- **WHEN** PlayerFive creates "Example Crew" with "Private" picked
- **THEN** Example Crew is a Private community whose creator is PlayerFive
- **AND** it shows under PlayerFive's Your Communities with "1 members" and "Creator"

### Requirement: CMTY-006 Who may read a community and its member list
A community MUST be listed and read as its privacy allows in the table, World and the country communities being
Public. Every viewer who may read a community MUST see its public members on its rankings and its member list, and its
members MUST see its private members there too, those of a country, a big region or a state as well. A viewer who may
not read a Private community MUST be answered as for a name no community has: its Members page and its Discord page
say "Community was not found." (see ROLES-004), its rankings page fails as a failure inside the live connection does
(see PAGE-008), and the API's community filter answers as APIAUTH-007 says for an unknown name.

| Privacy | Listed in the directory | Who may read its rankings and member list |
|---|---|---|
| Public | for everyone | everyone, a visitor who is not signed in included |
| Invite Required | for everyone | everyone, a visitor who is not signed in included |
| Private | in its members' Your Communities only | its members only |

#### Scenario: a Private community to an outsider
- **GIVEN** Example Crew is Private and PlayerSix is not a member of it
- **WHEN** PlayerSix opens `/Community/Members?CommunityName=Example%20Crew`
- **THEN** the page says "Community was not found."

#### Scenario: an Invite Required community to a visitor
- **GIVEN** Sample Club is Invite Required and PlayerSeven, a public player with ratings on the mix in view, is a member
- **WHEN** a visitor who is not signed in opens Sample Club's rankings
- **THEN** PlayerSeven's row is on the board

### Requirement: CMTY-007 Who may join a community, and how
A signed-in player MUST become a member of a community as the table says, the first line that fits deciding, and a
join MUST add only that player, leaving every other membership as it was however many players join at once.

| The player and the community | Joining |
|---|---|
| the player is banned from it | refused |
| the player is already a member | nothing changes |
| a Public community | joins, from its Join button or an invite link |
| an Invite Required or Private community, with an invite link of that community that has not expired (see CMTY-010) | joins |
| an Invite Required or Private community, any other way | refused |

#### Scenario: a banned player comes back
- **GIVEN** PlayerEight is banned from the Public community Example Crew
- **WHEN** they try to join Example Crew
- **THEN** they are refused and are not a member

### Requirement: CMTY-008 Leaving a community
A member who leaves a community MUST stop being its member, and the community's creator MUST stay its creator and
member whatever leave is asked for. A leave by a player who is not a member MUST change nothing. Nobody leaves World
or a place they live in by hand (see CMTY-014, PLACE-005).

#### Scenario: a member leaves
- **GIVEN** PlayerNine is a member of Example Crew, which PlayerTen created
- **WHEN** PlayerNine presses "Leave" on Example Crew's card
- **THEN** PlayerNine is not a member of Example Crew

### Requirement: CMTY-009 A join or a leave settles the member's Discord title roles
Each join of a new member, and each leave by a member, MUST ask for that player's Discord title roles in that
community to be settled, and MUST NOT wait for Discord to do it: the join or the leave is complete whatever Discord
does. How roles are settled is the Discord title roles spec's (see ROLES-014).

#### Scenario: a join does not wait on Discord
- **GIVEN** Example Crew has a Discord server set up for title roles, and Discord is not answering
- **WHEN** PlayerEleven joins Example Crew
- **THEN** PlayerEleven is a member of Example Crew
- **AND** settling their title roles in Example Crew has been asked for

### Requirement: CMTY-010 An invite link works through its expiry date
An invite link MUST be the address `/Communities/Invite/<code>`, made on a community's Members page by the members
MEMBERS-014 allows, with or without an expiry date. It MUST work through its expiry date, and one created without a
date MUST never expire. A link MUST stop working when it is revoked (see MEMBERS-018) and when its community is deleted.

#### Scenario: the day after the expiry date
- **GIVEN** an invite link to the Invite Required community Example Crew has the expiry date 2026-11-20
- **WHEN** PlayerTwelve opens it on 2026-11-21
- **THEN** the page says "This invite code has expired. Ask a member for a new link."

### Requirement: CMTY-011 The invite page
`/Communities/Invite/{InviteCode:guid}` MUST open for everyone and MUST show the first line of the table that fits,
"Browse Communities" opening `/Communities`; past the first line it MUST also show the community's name, its privacy
chip and "{0} members" counting its members, banned players left out. An all-zero code MUST send the visitor to
`/Communities`. "Accept invite & join" MUST join the player as CMTY-007 says,
asking a player whose profile is private first (see VISIBLE-004), and MUST then open the community's rankings at
`/Community/Leaderboard?CommunityName=<its name>`; a join that fails MUST say "There was an error while joining the
community" and leave the player where they were.

| The viewer | The page says | It offers |
|---|---|---|
| holding a code no community holds | "This invite link isn't valid." then "The code may have been revoked, or the community no longer exists." | "Browse Communities" |
| banned from the community | "You've been banned from this community and can't rejoin." | "Browse Communities" |
| already a member | "You're already a member of this community." | "Open Community", to the community's rankings |
| holding a code past its expiry date (see CMTY-010) | "This invite code has expired. Ask a member for a new link." | "Browse Communities" |
| not signed in | "Sign in to accept this invite." | "Sign in", to `/Login` (see SIGNIN-008) |
| anyone else | "You've been invited to join this community." | "Accept invite & join", and "No thanks" to `/Communities` |

#### Scenario: accepting an invite
- **GIVEN** PlayerThirteen, public and signed in, opens a valid invite link to the Private community Example Crew
- **WHEN** they press "Accept invite & join"
- **THEN** PlayerThirteen is a member of Example Crew
- **AND** they land on `/Community/Leaderboard?CommunityName=Example%20Crew`

#### Scenario: a visitor follows a link
- **GIVEN** a visitor who is not signed in holds a valid invite link to Sample Club
- **WHEN** they open it
- **THEN** the page shows Sample Club's name and says "Sign in to accept this invite."

### Requirement: CMTY-012 World follows the Public setting
When `UserUpdatedEvent` is published (see ACCOUNT-006, MERGE-011), the account MUST be put in or taken out of World
as the table says. An account scheduled for deletion leaves World only as DELDATA-014 says.

| `UserUpdatedEvent` field | In World |
|---|---|
| `UserId` | the account |
| `IsPublic` true | the account is made a member of World |
| `IsPublic` false | the account leaves World |
| `Country`, `State`, `CountryBefore`, `StateBefore` | see CMTY-013, PLACE-003 and PLACE-004 |

#### Scenario: going public joins World
- **GIVEN** PlayerFourteen's account is private and not a member of World
- **WHEN** they make it public on `/Account`
- **THEN** PlayerFourteen is a member of World

#### Scenario: going private leaves World
- **GIVEN** PlayerFifteen's account is public and a member of World
- **WHEN** they make it private on `/Account`
- **THEN** PlayerFifteen is no longer a member of World

### Requirement: CMTY-013 A player with a country is in that country's community
When `UserUpdatedEvent` names an account whose `Country` is set, the account MUST be made a member of the community
named that country, whether it is public or private. The big region and the state follow the same way (see PLACE-003),
and what a move does is PLACE-004's.

#### Scenario: setting a country
- **GIVEN** PlayerSixteen's account is private and has no country
- **WHEN** they set their country to Peru on `/Account`
- **THEN** PlayerSixteen is a member of the Peru community

### Requirement: CMTY-014 World and the places make themselves and cannot be deleted
World and each country's and state's community MUST be created the first time an account is put in it (see CMTY-012,
CMTY-013), and each big region's MUST exist from the start, all of them Public communities with no creator. They MUST
NOT be deleted by anyone. World MUST NOT be joined or left by hand; a place is joined and left as PLACE-005 says.

#### Scenario: the first player from a country
- **GIVEN** no account has ever been in the Iceland community, so none exists
- **WHEN** PlayerSeventeen, public, sets their country to Iceland
- **THEN** the Iceland community exists, Public and with no creator
- **AND** PlayerSeventeen is its member

### Requirement: CMTY-015 Deleting "Community memberships"
Deleting "Community memberships" on Your Data: Delete (see DELDATA-006) MUST end the player's membership of every
community they belong to, World and every place included, and MUST take every big win of theirs out of every community
feed (see BIGWIN-013). World and the places the player lives in MUST take the player back only from the next
`UserUpdatedEvent` that puts them in (see CMTY-012, PLACE-003).

#### Scenario: memberships deleted
- **GIVEN** PlayerEighteen, public with the country Peru, belongs to Example Crew, World and Peru
- **WHEN** they delete "Community memberships" on Your Data: Delete
- **THEN** PlayerEighteen is a member of none of Example Crew, World and Peru

### Requirement: CMTY-016 The directory invites a server to add the bot
Where the PIU Scores bot's client id is set (`Discord:ClientId`), `/Communities` MUST open with the card "Add the PIU
Scores bot to your Discord server", saying "Invite the bot, then run /piu register in any channel to start its feeds
and commands.", with "Add the bot" and "What can it do?". "Add the bot" MUST open, in a new tab, Discord's invitation
to add the bot with its commands, asking to view channels, send messages, embed links, read message history, use
external emojis and manage roles. "What can it do?" MUST open a dialog headed "The PIU Scores bot" and "Everything it
can do in your server", listing the feeds `/piu register community`, `/piu register weekly`, `/piu register daily`
and `/piu register official` and the commands `/piu calc`, `/piu chart`, `/piu random`, `/piu suggest` and `/piu
feeds`, each with its line, closing with "Speaks your language." and offering "Close" and "Add the bot". What each
feed and command does is the feeds' and the bot's specs (see FEEDS-001, BOT-004).

#### Scenario: a visitor sees the invitation
- **GIVEN** the PIU Scores bot's client id is set (`Discord:ClientId`)
- **WHEN** a visitor who is not signed in opens `/Communities`
- **THEN** the page opens with "Add the PIU Scores bot to your Discord server" and "Add the bot"

### Requirement: CMTY-017 Without a bot client id the directory offers no bot
Where the PIU Scores bot's client id is not set (`Discord:ClientId`), `/Communities` MUST show neither the bot card
nor its dialog, and the rest of the page MUST be as CMTY-001 says.

#### Scenario: no client id
- **GIVEN** the PIU Scores bot's client id is not set (`Discord:ClientId`)
- **WHEN** a visitor opens `/Communities`
- **THEN** the page shows no "Add the bot" card
