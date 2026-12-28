---
prefix: CMAP
claims:
  routes: [/Communities]
---
# The map of communities - who has been playing, all over the world

## Purpose

`/Communities` is a map on which every player is a light: bright when they played today, lit when they played in the
last 7 days, dim before that. It opens on the big regions and comes closer to their countries and to the states of the
United States of America. Over it stand the stats of the last 7 days, under it World and the communities players made,
and further down all of those as a list. This spec says what the page shows, to whom, and what can be done from it.
What the numbers count is the activity spec's (see ACTIVITY-001), who lives in a place and who is a guest the places
spec's (see PLACE-002), how a community is made, joined and left the communities spec's (see CMTY-005 to CMTY-008),
and the bot's card CMTY-016's.

## Requirements

### Requirement: CMAP-001 The page is open to everyone
`/Communities` MUST open for everyone, a visitor who is not signed in included, headed "Communities", with how many
played today and in the last 7 days and in how many countries under it, then the stats, the map, the days, whoever
played last, and the list of communities. On a mix nobody recorded a session on in the last 28 days it MUST say "No
sessions recorded yet." under the heading instead, with no stats, no days and no latest sessions.

#### Scenario: a visitor
- **GIVEN** a visitor who is not signed in
- **WHEN** they open `/Communities`
- **THEN** the map, the stats and the list are there, and "Every light is a player." with "Sign in"

### Requirement: CMAP-002 The map opens on eight places
The map MUST open on the United States of America, Canada, Latin America, Europe, Middle East and Africa, Asia,
Oceania and the United Nations, each with its name, its number and a light for each player who lives there. A place
nobody lives in MUST NOT be drawn, except that a state without players MUST show as two faint letters.

#### Scenario: a country nobody is from
- **GIVEN** no player lives in Mongolia
- **WHEN** a visitor comes closer to Asia
- **THEN** Mongolia is not on the map

### Requirement: CMAP-003 Coming closer, and back
Pressing a big region MUST show its countries, and pressing the United States of America its states, with "Not set"
for the players without one in a corner. "← World", World at the foot of the map and Escape MUST go back. Inside a
place, the line under the heading, the stats, the days, the ranking link and whoever played last MUST be that place's.
The address MUST hold the place, so that Back from a page returns to it.

#### Scenario: back from a ranking
- **GIVEN** a reader came closer to Europe and opened Spain's ranking
- **WHEN** they press Back
- **THEN** the map shows Europe

### Requirement: CMAP-004 The stats say what time they cover
Over the map MUST stand "Last 7 days", or the day picked, after the name of the place the reader is inside, and across
from it the way to that place's ranking with the reader's own place on it, "World ranking" on the opening level. Under
them MUST stand how many played and the stats of ACTIVITY-003.

#### Scenario: inside Europe
- **GIVEN** a reader is inside Europe
- **WHEN** they look at the stats
- **THEN** the line reads "Europe, last 7 days" and the link opens Europe's ranking

### Requirement: CMAP-005 A stat lights whoever earned it
Picking a stat MUST light only the players who earned it, in gold, and turn every number on the page into that stat's;
picking it again MUST go back to who played. The stat MUST stay on while the reader comes closer, goes back or picks a
day. None of it MUST wait for the server.

#### Scenario: titles, then closer
- **GIVEN** a reader picked titles
- **WHEN** they press the United States of America
- **THEN** each state shows how many titles its players earned

### Requirement: CMAP-006 Any of the last 28 days
Picking a day MUST show the page's numbers and lights of that day, the day before it and the six before that as lit,
and "Back to now" MUST return to the last 7 days.

#### Scenario: a day two weeks ago
- **GIVEN** the reader picked 2026-12-09
- **WHEN** they look at Peru
- **THEN** its number is how many played there on 2026-12-09

### Requirement: CMAP-007 World and the communities stand at the foot of the map
Under the map MUST stand World, then the communities the reader may read (see CMTY-006), the reader's own first, then by
their latest session, or, with a stat on, by how much of it their members gained in the last 7 days, each with its
number. Picking one MUST draw lines to the places its members live in, and World's to every place somebody played in.

#### Scenario: a community across the world
- **GIVEN** Example Crew has members in Peru and in Spain
- **WHEN** the reader picks it on the opening level
- **THEN** lines run to Latin America and to Europe

### Requirement: CMAP-008 A picked place or community has a card
What is picked, and the place the reader is inside, MUST have a card with its name, its members and guests, how many
played, the stats of the last 7 days, the faces of the last to play that the reader may see, and "Ranking" with the
reader's own place on it. A place MUST offer "Join as guest" or "Leave" as PLACE-005 says, a Public community "Join",
and a member who didn't create it "Leave", which asks first. "Not set" MUST have a card without a ranking.

#### Scenario: a guest from the map
- **GIVEN** PlayerOne, signed in, lives in Peru
- **WHEN** they press "Join as guest" on Spain's card
- **THEN** the page says "You're a guest in Spain. Your light stays at home." and Spain is among their own

### Requirement: CMAP-009 World's card
World's card MUST show World's members with "Everyone who has gone public", the reader's PUMBILITY when it is above 0,
and "Ranking", which opens `/Leaderboards/Rankings`. To a signed-in player whose profile is private it MUST offer
"Join by going public".

#### Scenario: a private player is shown the way in
- **GIVEN** PlayerTwo is signed in, and their profile is private
- **WHEN** they pick World
- **THEN** its card offers "Join by going public"

### Requirement: CMAP-010 The reader's own stand first
A signed-in player MUST find the communities they belong to, the country and the state they live in and the places
they are a guest of in a row of their own, each one press from its page, with their place on its ranking, or "Guest",
and how many played.

#### Scenario: a guest's row
- **GIVEN** PlayerThree lives in Washington and is a guest of Oregon
- **WHEN** they open the page
- **THEN** their row holds the United States of America, Washington with their place on it, and Oregon with "Guest"

### Requirement: CMAP-011 Whoever played last
The page MUST show the latest sessions the reader may see (see ACTIVITY-007), of public players while the map shows the
whole world and of the place the reader is inside otherwise, one after the other, each with the player, how long ago,
where they live and the biggest thing it brought. They MUST stop while the pointer or the focus is on them, when the
reader stops them, and for a reader who asked for less motion.

#### Scenario: reading one
- **GIVEN** the latest sessions go by one after the other
- **WHEN** the reader moves the pointer onto one
- **THEN** it stays

### Requirement: CMAP-012 The list of all communities
"All communities" MUST list the communities players made that the reader may read, and no place, each with its members,
privacy, what it gained in the last 7 days, the reader's role and place, and "Join" where the reader may. It MUST be
sorted by the latest session, and MUST offer nine orders: that one, by members, by name, by how many played and by each
of the five stats of the last 7 days (see ACTIVITY-003); a mix without PUMBILITY has two of those stats, and six orders.
A search MUST narrow it by name; a place whose name fits MUST be offered as "On the map", which shows it there.

#### Scenario: searching for a state
- **GIVEN** the list is open
- **WHEN** the reader types "oregon"
- **THEN** "Oregon" is offered under "On the map", and pressing it shows Oregon among the states

### Requirement: CMAP-013 The map without a connection
Coming closer, a stat, a day and picking MUST go on working when the connection is gone. A join, a leave and a creation
MUST say when they failed, "There was an error while joining the community", "There was an error while leaving the
community" or "Something went wrong.", and leave everything as it was.

#### Scenario: a join that fails
- **GIVEN** the server refuses a join
- **WHEN** PlayerFour presses "Join" on Example Crew's card
- **THEN** the page says "There was an error while joining the community" and still offers "Join"

### Requirement: CMAP-014 Folding a phone loses nothing
When the width changes, the place the reader is inside, the stat, the day, what is picked, an open window and what was
typed MUST stay.

#### Scenario: opening a folding phone
- **GIVEN** a reader inside Europe with titles picked, on a phone 390 pixels wide
- **WHEN** they unfold it to 750 pixels
- **THEN** they are still inside Europe with titles picked

### Requirement: CMAP-015 Whoever is nowhere on the map is asked where they play
A signed-in player without a country MUST be asked for it, "You're not on the map yet." with "Set your country", under
the heading of `/Communities`, on the map where a light waits, and over every community's page, from where "Set your
country" leads to the map with the question open. One whose country is the United States of America and who has no state
MUST be asked for the state, "Where in the United States?" with "Set your state", in the same places, but only on the
pages of the United States of America and its states. Nobody else MUST be asked anything.

#### Scenario: no state, on a community's page
- **GIVEN** PlayerFive's country is the United States of America and they have no state
- **WHEN** they open Example Crew's page
- **THEN** they are asked nothing

#### Scenario: a player with a country elsewhere
- **GIVEN** PlayerSix's country is Peru
- **WHEN** they open `/Communities`
- **THEN** they are asked nothing

### Requirement: CMAP-016 "Not now" is kept
"Not now" MUST make the question one small card among the player's own on `/Communities`, and MUST take it off every
community's page, on every device of the account, and the big one MUST NOT come back. On `/Communities` a player with
nothing of their own to put it among, no community, no country and no place they are a guest of, MUST be asked without
"Not now"; on a community's page it MUST always be offered.

#### Scenario: on another device
- **GIVEN** PlayerSeven pressed "Not now" on their phone
- **WHEN** they open `/Communities` on a computer
- **THEN** the question is one small card there too

### Requirement: CMAP-017 A pick saves at once and the light comes on
Picking a country or a state from the question MUST save it as ACCOUNT-005 and ACCOUNT-026 do, MUST turn the player's
own light on in that place at once, and picking the United States of America MUST ask for the state next, which the
player MUST be able to skip: their light is then on under "Not set". A private player MUST be told that only members see
their name.

#### Scenario: from no country to Oregon
- **GIVEN** PlayerEight has no country
- **WHEN** they pick the United States of America and then Oregon
- **THEN** their light is on in Oregon, and they are asked nothing any more

#### Scenario: a private player
- **GIVEN** PlayerNine is private and has no country
- **WHEN** they pick Peru
- **THEN** their own light is on in Peru for them, and Peru's number counts them

### Requirement: CMAP-018 Going public from World's card
"Join by going public" MUST first say what going public changes, in the words of ACCOUNT-008, with "Make Public" and
"Stay private". "Make Public" MUST make the account public and MUST do what going public on `/Account` does (see
ACCOUNT-009). Nothing else on the page MUST offer it but the card of the country the player lives in.

#### Scenario: staying private
- **GIVEN** PlayerTen, private, pressed "Join by going public"
- **WHEN** they press "Stay private"
- **THEN** their account is private and nothing was saved
