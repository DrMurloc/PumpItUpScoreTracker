---
prefix: PLACE
---
# Places - the countries, big regions and states, who lives there and who is a guest

## Purpose

The site keeps a community for every place its players come from: the countries, five big regions that hold most of
them, and the states of the United States of America. It makes them itself, puts each player into the places they live
in, and lets anybody join another as a guest. This spec says which places there are, who lives in one, what a guest
is, and what moving does. World is not a place: it follows the Public setting (see CMTY-012). What a place's players
did lately is the activity spec's, and what its ranking shows the community leaderboard's (see CBOARD-010).

## Requirements

### Requirement: PLACE-001 A country, a big region and a state are places
Each country on the site's list, each of the big regions Latin America, Europe, Middle East and Africa, Asia and
Oceania, and each of the 50 states and the District of Columbia MUST be a place. Every country but the United States
of America, Canada and the United Nations MUST lie in exactly one big region. A community players make MUST NOT be a
place, whatever its name.

#### Scenario: a country in its big region
- **GIVEN** the site offers Peru as a country
- **WHEN** Latin America's countries are listed
- **THEN** Peru is among them, and in no other big region's list

### Requirement: PLACE-002 Where a player lives
A player MUST live in the place of their account's country, in the big region that country lies in, and in the place
of their account's state (see ACCOUNT-026), as long as they are a member of it. A player from the United States of
America with no state MUST count as "Not set", which MUST NOT be a place: it has no page and no ranking, and cannot be
joined.

#### Scenario: a player from Oregon
- **GIVEN** PlayerOne's country is the United States of America and their state is Oregon
- **WHEN** the places they live in are asked for
- **THEN** they are the United States of America and Oregon

### Requirement: PLACE-003 Setting a country or a state puts the player there
When `UserUpdatedEvent` names a country or a state (see ACCOUNT-006), the account MUST be made a member of each place
it now lives in, whether it is public or private.

#### Scenario: a private player sets a country
- **GIVEN** PlayerTwo's account is private and has no country
- **WHEN** they set their country to Peru
- **THEN** PlayerTwo is a member of Peru and of Latin America, and not of World

### Requirement: PLACE-004 Moving takes a player out of where they lived, and of nothing else
When `UserUpdatedEvent` names a country or a state the account had before, the account MUST leave each place it lived
in and doesn't live in any more. It MUST stay a member of every place it joined as a guest and of every community
players made. An event that names none before MUST take the account out of nothing.

#### Scenario: from Peru to Chile
- **GIVEN** PlayerThree lives in Peru and is a guest of Spain
- **WHEN** they change their country to Chile
- **THEN** they are a member of Chile, Latin America and Spain
- **AND** they are no longer a member of Peru

### Requirement: PLACE-005 Anybody can be a guest
A signed-in player MUST be able to join every place they don't live in, with a country set or without, and to leave it
again, except that whoever created a place stays in it (see CMTY-008). Such a member MUST be a guest. A player who comes
to live in a place they were a guest of MUST be a guest no more.

#### Scenario: a neighbor
- **GIVEN** PlayerFour's state is Virginia
- **WHEN** they join Maryland and the District of Columbia
- **THEN** they are a guest of both, and still live in Virginia

### Requirement: PLACE-006 A guest counts at home
A guest MUST NOT count among the players of the place they visit, only among its guests, and a place MUST say how many
guests it has only when it has any.

#### Scenario: a place with guests
- **GIVEN** 224 players live in the United States of America and 11 are its guests
- **WHEN** its page is opened
- **THEN** it says "224 members" and "11 guests"

### Requirement: PLACE-007 Being in the same place opens nobody's page
Being members of the same place, as players who live there or as guests, MUST NOT open the player page of one whose
profile is private to another, and MUST NOT let the site search find them (see VISIBLE-002). A place's own page MUST name
its private players to its members, as CMTY-006 says.

#### Scenario: two players in Spain
- **GIVEN** PlayerFive, private, lives in Spain, and PlayerSix is a guest of Spain
- **WHEN** PlayerSix opens Spain's member list, and then PlayerFive's player page
- **THEN** PlayerFive is on the list
- **AND** PlayerSix is sent to `/`, as PLAYER-002 says

### Requirement: PLACE-008 A place's name is taken
A community MUST NOT be created with the name of a place, or with "United States", which the pages show for the United
States of America, whether or not anybody is in that place yet: the dialog MUST say "A community with this name already
exists.", as for any name that is taken (see CMTY-005). A name MUST count as a place's however it is written: letter
case, an emoji, a letter that isn't seen and full-width letters make no other name of it.

#### Scenario: a community called Ohio
- **GIVEN** nobody has picked Ohio as their state
- **WHEN** PlayerSeven creates a community named "ohio"
- **THEN** it is refused with "A community with this name already exists."

### Requirement: PLACE-009 Where a country is meant, it is the country
A chart's Region ranking (see CHARTLB-001), the peer groups a player can pick (see PEERS-004) and the players of one's
country in a season recap MUST offer and count countries alone, and no big region or state.

#### Scenario: the peer groups of a player from Oregon
- **GIVEN** PlayerEight lives in the United States of America and Oregon
- **WHEN** they open the peer groups on `/Account`
- **THEN** the United States of America is offered and Oregon is not
