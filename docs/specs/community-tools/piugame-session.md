---
prefix: PGSESS
---
# PIUGame session (Session mode) - handing a player's piugame session to a trusted tool

## Purpose

A community tool usually reads a player's scores through the API, and at most hears that the player imported. A tool
whose delivery mode is **PIUGame session** gets something more: every time a player who connected to it imports from
their PIUGAME account, PIU Scores hands the tool the session it signed in to the official PIU site with, so the tool
can run its own import. That session is the player's PIUGame account, not their PIU Scores account - while it lives,
the tool "can do anything you can do there", including changing the card or deleting the account. This spec says how a
player is told and agrees, one by one; what a maker must have before a tool enters the mode; who receives a session
and what arrives; that nothing about the session is kept; and that a session is never sent twice. Which players a tool
may read, the webhook URL and its verification, the tool's page and its activity lines, and the official import itself
have their own specs. What the official site, or the tool's server, does with a session is not described here.

## Requirements

### Requirement: PGSESS-001 Who receives a player's session
At the step of every official import that hands the session on (see IMPMAP-001) - Import, Import and check or a deep
scan alike - PIU Scores MUST hand the session the import signed in with to each tool for which every row below holds,
and to no other; an import that ends before that step, one whose account page cannot be read included, MUST hand it
to no tool.

| Condition | Holds when |
|---|---|
| The tool reads the player through a direct connection | the player is connected to the tool directly and SHARE-001 lets the tool read them; sharing with all tools never counts (see PGSESS-002). A player connects by accepting the session warning (see PGSESS-004), a maker is connected to their own tool from its registration (see SHARE-004), and Disconnect or Block this tool ends the connection (see PGSESS-012) |
| The tool is in session mode | its delivery mode is PIUGame session |
| The tool's webhook URL is verified | the URL it holds now is the one its maker last verified (see HOOKS-013) |
| The tool takes the import's mix | the import's mix is one of the tool's chosen mixes, or the tool chose none (see HOOKS-014) |

#### Scenario: a connected player imports
- **GIVEN** PlayerOne connected to "Example Tracker", which is in PIUGame session mode with a verified URL and no chosen mixes
- **WHEN** PlayerOne imports Phoenix 2 from their PIUGAME account
- **THEN** "Example Tracker" receives PlayerOne's session once, before the import reads PlayerOne's scores

#### Scenario: a URL that is not verified yet
- **GIVEN** the maker of "Example Tracker" changed its webhook URL to `https://tools.example.com/session` and has not verified it
- **WHEN** PlayerOne imports Phoenix 2
- **THEN** "Example Tracker" receives nothing

#### Scenario: a banned maker's tool
- **GIVEN** PlayerOne is connected to "Example Tracker", in PIUGame session mode with a verified URL, and its maker is banned from making tools
- **WHEN** PlayerOne imports Phoenix 2
- **THEN** "Example Tracker" receives nothing

#### Scenario: a mix the tool did not choose
- **GIVEN** "Example Tracker" chose Phoenix 2 as its only mix
- **WHEN** PlayerOne imports Phoenix
- **THEN** "Example Tracker" receives nothing

### Requirement: PGSESS-002 Sharing with all tools never reaches a session-mode tool
A tool in PIUGame session mode MUST reach a player only through a direct connection: sharing with all tools MUST bring
it neither the player's scores (see SHARE-001) nor their session (see PGSESS-001), whatever the tool's listing or its
acceptance of the all-tools share.

#### Scenario: a player who shares with all tools
- **GIVEN** PlayerTwo shares with all tools and never connected to "Example Tracker", a listed tool in PIUGame session mode
- **WHEN** PlayerTwo imports
- **THEN** "Example Tracker" receives nothing
- **AND** "Example Tracker" cannot read PlayerTwo's scores

### Requirement: PGSESS-003 A session-mode tool says so before anyone connects
A tool in PIUGame session mode MUST say so wherever a player can connect to it, before they press connect: its
directory row MUST carry the "PIUGame session" chip (see TOOLDIR-005), and its invite page MUST show the box saying it
asks for the player's PIUGame session in place of the list of what an ordinary tool reads (see TOOLDIR-016).

#### Scenario: the directory
- **GIVEN** "Example Tracker" is listed and in PIUGame session mode
- **WHEN** PlayerOne opens `/CommunityTools`
- **THEN** "Example Tracker" carries the "PIUGame session" chip

### Requirement: PGSESS-004 Connecting asks the player to accept the session warning
The session warning, which opens in place of the ordinary way to connect (see TOOLDIR-006, TOOLDIR-009), MUST tell the
player what the table says, and MUST connect them only once they tick its acknowledgement and press its connect
button, which MUST stay off until they do. A press beside the warning MUST NOT close it. A player who connects MUST
give the tool what the table's last row says.

| | The session warning |
|---|---|
| Title | "{tool} needs your PIUGame session" |
| What the player is told | "This gives {tool} control of your PIUGame account."; that on every import PIU Scores hands the tool the session key it signs in to the official site with, and "While that key is alive it can do anything you can do there — change your card, change your settings, delete your PIUGame account."; "It is not limited to reading scores, and PIU Scores can't limit it."; that the key stays valid until the official site expires it; and, apart from that, that the tool reads their scores, plates and profile here like any other, that their PIU Scores account stays under their control, and that they should connect only if they trust the person who runs the tool |
| What the player must do | tick the acknowledgement that the tool will be able to act as them on the official site, including deleting their account there, then press "I trust {maker} — connect" |
| What the tool gets | what any tool the player connects to gets - their scores through the API (see SHARE-001) - and their PIUGame session on each of their imports (see PGSESS-001) |

#### Scenario: the session warning
- **GIVEN** "Example Tracker" is a tool in PIUGame session mode made by MakerOne
- **WHEN** PlayerOne presses Connect beside it on `/CommunityTools`
- **THEN** the dialog is titled "Example Tracker needs your PIUGame session"
- **AND** "I trust MakerOne — connect" stays off until PlayerOne ticks the acknowledgement

### Requirement: PGSESS-005 A connection that agreed to something else is refused
A connection MUST be refused, granting nothing, when the tool is in PIUGame session mode but the player connected
without the session warning, the tool having entered the mode after the page was loaded (see TOOLDIR-010). A player
who accepted the session warning for a tool that has since left session mode MUST be connected. When a player connects
and the maker enters the mode at the same moment, one of the two MUST be refused.

#### Scenario: the tool changed mode while the page was open
- **GIVEN** PlayerOne opened the invite page of "Example Tracker", and its maker then switched it to PIUGame session mode
- **WHEN** PlayerOne presses "Connect Example Tracker"
- **THEN** PlayerOne is not connected to "Example Tracker"

### Requirement: PGSESS-006 Entering session mode needs no connected players and a request header
A tool MUST enter PIUGame session mode - from its deliveries (see HOOKS-003) - only while both checks in the table
hold, the page and each refusal saying what the table gives. A direct connection MUST count while the maker is banned
too, though the tool then reads nobody (see REVIEW-012). A tool already in the mode MUST NOT be refused either check
when its maker saves it again, and leaving the mode MUST always be allowed.

| Check on entering | Holds when | Otherwise |
|---|---|---|
| No connected players | no player but its maker is connected to the tool directly or reaches it through sharing with all tools (see SHARE-001) | the `PIUGame session` card is off, saying "Locked: every connected player must agree to it individually, so this can only be turned on while no one is connected."; a save is refused in the same words, when somebody connected meanwhile |
| A request header | the tool has a request header value saved, a value typed in the same save counting (see HOOKS-009) | a save is refused at the header's box with "Header required for PIUGame session, so your server can tell PIU Scores from anyone else."; one that reaches the server all the same, with a message beginning "PIUGame session mode needs an outbound header first. It is the only way your server can tell our call from anyone else's", in English in every locale |

#### Scenario: a tool with connected players
- **GIVEN** "Example Planner" is in Score Push mode and three players besides its maker are connected to it
- **WHEN** its maker opens the tool's deliveries
- **THEN** the `PIUGame session` card is off
- **AND** it says "Locked: every connected player must agree to it individually, so this can only be turned on while no one is connected."
#### Scenario: a banned maker's connected players
- **GIVEN** "Example Planner" is in Score Push mode, three players besides its maker are connected to it, and its maker is banned from making tools
- **WHEN** its maker saves PIUGame session as its mode
- **THEN** the save is refused, and "Example Planner" stays in Score Push mode
#### Scenario: no header saved
- **GIVEN** "Example Tracker" is in Player ping mode with no connected players and no request header value saved
- **WHEN** its maker selects PIUGame session and saves with the header's box empty
- **THEN** the box says "Header required for PIUGame session, so your server can tell PIU Scores from anyone else."
- **AND** nothing is saved

### Requirement: PGSESS-007 What the tool's server receives
A session MUST arrive as one `POST` to the tool's verified webhook URL with a JSON body, carrying an `X-PIU-Delivery-Id`
header whose value is `s-` and 12 lowercase hexadecimal characters, new for every session delivery, and the tool's
request header with the value its maker saved (see HOOKS-007); the body and the address MUST be as the table says.

| Field | Every tool but PIU Tracker | PIU Tracker |
|---|---|---|
| Address | the webhook URL as saved | the webhook URL with its trailing `/` removed, then the game tag's part before its first `#` and its part after its last `#`, each trimmed and escaped, as two path segments (the second empty when the tag has no `#`) |
| `deliveryId` | the same value as the `X-PIU-Delivery-Id` header | (absent) |
| `schemaVersion` | `1` | (absent) |
| `sentAt` | when the session delivery was sent | (absent) |
| `mix` | the import's mix by name, as `Phoenix2` | (absent) |
| `userId` | the player's PIU Scores user id | (absent) |
| `gameTag` | the game tag the import read from the account page | (absent) |
| `sid` | the session | the session, the body's only field |

#### Scenario: a game tag split into the address
- **GIVEN** PIU Tracker's webhook URL is `https://tools.example.com/sync/` and the player's game tag is MURLOC with 77 after its `#`
- **WHEN** the player's import hands PIU Tracker the session
- **THEN** it is posted to `https://tools.example.com/sync/MURLOC/77`
- **AND** its body carries `sid` alone

### Requirement: PGSESS-008 Nothing about the session is kept
A session delivery MUST NOT be written where a tool's other deliveries are kept, so no body, session or delivery id of
it is kept, and its only trace MUST be at most one line in the tool's activity, read as INSIGHT-007 says.

#### Scenario: a session delivery the tool's server refused
- **GIVEN** the server behind "Example Tracker" answers PlayerOne's session delivery with a `500`
- **WHEN** its maker opens the tool's page
- **THEN** "What ran" shows "Delivery rejected" at that time, with no status code
- **AND** nothing on the page holds the body or the session

### Requirement: PGSESS-009 A session is sent once and never again
Each session delivery MUST be made once, waiting at most 10 seconds for the tool's server, and MUST NOT be retried,
replayed, or made again when an interrupted import is recovered, since a recovered import is never run again (see
IMPHIST-011); score deliveries and test deliveries MUST NOT carry a session (see DELIVERY-001, DELIVERY-006).

#### Scenario: the tool's server was down
- **GIVEN** the server behind "Example Tracker" did not answer within 10 seconds when PlayerOne imported at 18:00 UTC
- **WHEN** PIU Scores' delivery retries run afterwards
- **THEN** "Example Tracker" is not sent PlayerOne's session again

#### Scenario: a server that answers with an error
- **GIVEN** the server behind "Example Tracker" answers every request with a `503`
- **WHEN** PlayerOne imports
- **THEN** that server receives one request

### Requirement: PGSESS-010 A tool's failure never touches the player's import
A session delivery that fails, times out or cannot reach the tool's server MUST NOT stop the next tool's session
delivery, and MUST NOT end or change the player's import or be shown to the player (see IMPMAP-017).

#### Scenario: one tool's server is down
- **GIVEN** PlayerOne is connected to two tools in PIUGame session mode, and the first one's server is down
- **WHEN** PlayerOne imports
- **THEN** the second tool receives the session
- **AND** PlayerOne's import saves their scores and reports no error

### Requirement: PGSESS-011 No session goes to a public target where public targets are not allowed
Where public webhook targets are not allowed, a session delivery to a target that is not local MUST NOT be sent (see
DELIVERY-009), and MUST be recorded as "Delivery rejected" (see INSIGHT-007), as one to a private network is where
those are not allowed (see DELIVERY-016).

#### Scenario: a public target
- **GIVEN** public webhook targets are not allowed, and "Example Tracker" in PIUGame session mode posts to `https://tools.example.com/session`
- **WHEN** PlayerOne imports
- **THEN** nothing is sent to `https://tools.example.com/session`
- **AND** the tool's page shows "Delivery rejected"

### Requirement: PGSESS-012 Disconnecting or blocking stops the session delivery
A player who disconnects from a tool or blocks it (see SHARE-008, TOOLDIR-011) MUST end their direct connection to it,
so from their next import the tool MUST NOT receive their session (see PGSESS-001).

#### Scenario: disconnecting
- **GIVEN** PlayerOne disconnected from "Example Tracker"
- **WHEN** PlayerOne imports
- **THEN** "Example Tracker" receives nothing
