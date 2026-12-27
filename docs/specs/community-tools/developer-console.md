---
prefix: CONSOLE
claims:
  routes: [/Developers, "/Developers/{ToolId:guid}", "/Developers/{ToolId:guid}/api", "/Developers/{ToolId:guid}/players", "/Developers/{ToolId:guid}/code"]
---
# Developers - registering a tool and running its console

## Purpose

`/Developers` is where a maker registers a community tool and runs it; a signed-in player reaches it from the
Community Tools directory's "Your tools" or "Create a tool" button (see TOOLDIR-002). A first tool is registered
through a setup wizard that starts with the rules every maker accepts; after that, each tool has a page of its own. It
is one picture: the tool's players, PIU Scores and the tool, with a line for each way in and out, and pressing a line
opens its job: what players read about the tool and its listing, its invite links, its keys, its deliveries, code
filled in with the tool's own values, and what ran. The maintainer can open any maker's tool from Tool Review. What
each line shows of the last days, the webhook settings, which players a tool may read, the invite page a link opens,
listing review and the maker ban, what a key reaches on the API, and what deleting or merging an account does to a
tool each have their own spec. The maker's Discord account name is asked of Discord; Discord's behavior is not
described here.

## Requirements

### Requirement: CONSOLE-001 The console is a signed-in maker's own
`/Developers` and every console page under `/Developers/{toolId}` MUST send a visitor who is not signed in to sign in
and back to the page they opened (see SIGNIN-008), before reading any tool. A signed-in player MUST reach only the
tools they registered, and a tool id that is not theirs MUST show none of that tool, the same as an id no tool holds;
every change made from the console MUST be refused for such a tool with "That tool doesn't exist, or isn't yours.",
in English in every locale.

#### Scenario: a console link opened while signed out
- **GIVEN** a visitor who is not signed in
- **WHEN** they open `/Developers/{toolId}/players` for a tool
- **THEN** they are sent to sign in, with that console page as the address to come back to

#### Scenario: another maker's tool
- **GIVEN** PlayerTwo registered "Example Tracker", and PlayerOne is signed in and is not the maintainer
- **WHEN** PlayerOne opens `/Developers/{Example Tracker's id}`
- **THEN** nothing of "Example Tracker" is shown

### Requirement: CONSOLE-002 The maintainer may manage any tool
The maintainer MUST be able to open any tool's page and manage the tool, including minting its keys, with the one
exception of sending a test delivery (see HOOKS-001). On a tool that is not their own, the page MUST carry the banner
REVIEW-010 states, MUST NOT offer "Link Discord", and its More menu MUST offer neither the maintainer's own tools nor
"Make another tool".

#### Scenario: the maintainer opens a maker's tool
- **GIVEN** PlayerTwo registered "Example Tracker" and has no Discord linked
- **WHEN** the maintainer opens `/Developers/{Example Tracker's id}`
- **THEN** they can change what players read about "Example Tracker", and delete it
- **AND** no "Link Discord" button is shown

### Requirement: CONSOLE-003 /Developers opens on the wizard, the one tool, or the list
`/Developers` MUST show what the table gives for the number of tools the signed-in player has registered.
`/Developers?new` MUST show the wizard whatever that number is, and "Make another tool" in a tool's More menu MUST
lead there.

| Tools registered | `/Developers` shows |
|---|---|
| none | the setup wizard (see CONSOLE-006) |
| one | that tool's page, `/Developers/{toolId}`, at once |
| two or more | "Your tools", "How each one stands, and the way into it.", a "New tool" button that opens `/Developers?new`, and one row per tool (see CONSOLE-004) |

#### Scenario: a maker with one tool
- **GIVEN** PlayerOne has registered only "Example Tracker"
- **WHEN** they open `/Developers`
- **THEN** they land on `/Developers/{Example Tracker's id}`
#### Scenario: a second tool
- **GIVEN** PlayerOne has registered only "Example Tracker"
- **WHEN** they choose "Make another tool" on its page
- **THEN** the wizard opens

### Requirement: CONSOLE-004 The list says how each tool stands
Each row of the list of tools MUST show the tool's name, its chip (see CONSOLE-016), and its picture in small: "{n}
players" (or "Players" for a listing-only tool), PIU Scores and the tool, with a line between each two that is drawn
like the one that needs the maker most of all those it stands for (see INSIGHT-011). Under it MUST stand in words each
key and delivery line that is red or yellow, as "nightly-sync: expires in 10 days", and while a key expires within 14
days, "No email goes out, so this is the reminder." PIU Scores MUST NOT send an email or other message about an
expiring key.

#### Scenario: a key ten days from expiry
- **GIVEN** PlayerOne has two tools, and the key "nightly-sync" on "Example Tracker" expires in ten and a half days
- **WHEN** they open `/Developers`
- **THEN** the row of "Example Tracker" reads "nightly-sync: expires in 10 days"

### Requirement: CONSOLE-005 Who may register a tool, and what a new tool starts as
A signed-in player MUST be able to register a tool unless the table refuses them, the rows checked in the table's
order. A registered tool MUST belong to its maker and start with delivery mode Nothing, no mixes chosen and no key,
of the kind the maker chose, which nothing on the console changes afterwards, and the time its maker accepted the
rules MUST be recorded; it also starts Private (see REVIEW-002), accepting players who share with all tools (see
SHARE-005), with its maker connected to it (see SHARE-004).

| The player | Registering |
|---|---|
| has an account scheduled for deletion | refused (see DELDATA-014) |
| is banned from making tools | refused (see REVIEW-012) |
| anyone else | registers the tool |

#### Scenario: banned, and scheduled for deletion
- **GIVEN** PlayerThree is banned from making tools and their account is scheduled for deletion
- **WHEN** they press Create on the wizard's name screen
- **THEN** they are told "Your account is scheduled for deletion, so you can't register a tool right now. Cancel the deletion first if you've changed your mind."
- **AND** no tool is registered

#### Scenario: a tool registered and left
- **GIVEN** PlayerOne pressed Create for "Example Tracker" and closed the page before creating a key
- **WHEN** they open the tool's Webhooks section
- **THEN** Nothing is the selected delivery mode

### Requirement: CONSOLE-006 The setup wizard's screens
The setup wizard MUST run the screens below in order, under named crumbs with no step count: "Register", "API Key",
"Invite Players" and "Advanced" for a tool that reads scores, the last two marked "optional"; "Register" and "Listing"
for a listing-only tool. A crumb MUST be pressable only once it is behind the maker, and pressing the "API Key" crumb
MUST return to the key's creation screen, never its reveal. Each screen MUST save its own work when the maker moves
on, so a maker who closes the page keeps what they finished.

| Screen | Crumb | Moving on |
|---|---|---|
| The rules (see CONSOLE-007) | Register | "Continue", once the rules are accepted |
| Create your tool (see CONSOLE-008) | Register | "Create", once a name is typed |
| Create an API key | API Key | "Create key", once a key name is typed; not shown for a listing-only tool |
| Your key | API Key | "Continue"; not shown for a listing-only tool |
| Invite someone | Invite Players | "Continue", or "Skip" while no invite link was made; not shown for a listing-only tool |
| Get told when someone plays | Advanced | "Continue", or "Skip" while Nothing is chosen; not shown for a listing-only tool |
| Ask to be listed | Advanced (Listing for a listing-only tool) | "Continue" once the tool was submitted, "Skip" until then |
| You're set up | - | "Go to the console" |

#### Scenario: a listing-only tool's crumbs
- **GIVEN** a maker on the wizard's name screen chooses "Listing only"
- **WHEN** they look at the crumbs
- **THEN** they read "Register" and "Listing" alone

### Requirement: CONSOLE-007 The wizard opens on the rules
The wizard's first screen MUST hold the rules for integrated toolmakers and nothing else, and MUST NOT move on until
the maker ticks "I have read these, and my tool follows them."; until then it MUST say "Accept the rules above to
continue." The rules MUST be the four below, each with its text, under a sentence asking toolmakers to connect the
Pump It Up community.

| Rule | What it says |
|---|---|
| No money in it. | free to use and free of ads; a tip jar or community fund covering hosting is fine, a supporter tier that unlocks features is not; anything built to turn a profit gets removed |
| Built for the community. | tools that help players understand the game; a tool built for one person's edge gets removed, and its maker does not get to make more |
| Stay reachable. | toolmakers stay in the PIU Scores Discord, so the maintainer can message them |
| Stay in good standing. | the server's conduct rule covers toolmakers; the maintainer can remove a tool for any reason, including anything discriminatory or aimed at excluding or antagonising any Pump It Up community members |

#### Scenario: the rules not yet accepted
- **GIVEN** a maker on the wizard's first screen has not ticked the agreement
- **WHEN** they look at the Continue button
- **THEN** it is disabled, beside "Accept the rules above to continue."

### Requirement: CONSOLE-008 Naming the tool registers it
The wizard's "Create your tool" screen MUST ask for a Name (required, up to 64 characters), a Public source repository
(optional, up to 500 characters), and what the tool is - "It reads player scores" (the default) or "Listing only" -
and MUST show whether the maker's Discord is "Linked" or "Not linked", saying for an unlinked maker that they will need
to link it before anyone else can connect, from the console once the tool is created. Pressing "Create" MUST register
the tool at once, with that name, source link and kind (see CONSOLE-005); coming back to this screen and pressing it
again MUST NOT register a second tool.

#### Scenario: a tool registered before its key
- **GIVEN** a maker has typed the name "Example Tracker" and the source link `https://git.example.com/playerone/example-tracker`
- **WHEN** they press Create
- **THEN** "Example Tracker" is registered with that source link
- **AND** the wizard moves to "Create an API key"

### Requirement: CONSOLE-009 The wizard's key is shown once, and is the way out
For a tool that reads scores, the wizard's "Create an API key" screen MUST offer the Key Name and expiry choices of the
API section (see CONSOLE-020), without its warning for "Never", and MUST create a key each time "Create key" is
pressed, a key made by returning there counting against the two of CONSOLE-019. The key MUST be shown once, on "Your
key", with "Send it like this" giving `Authorization: Bearer` and the key; once the maker moves on from that screen the
key MUST be gone, and no later screen, Back included, MUST show it again. "Finish later" MUST appear only once the key
exists (for a listing-only tool, from the Ask to be listed screen on); before that the wizard MUST say "You can leave
once your key exists." Leaving the wizard, by "Finish later" or "Go to the console", MUST open the new tool's console.

#### Scenario: no way out before the key
- **GIVEN** a maker has registered "Example Tracker" and is on "Create an API key"
- **WHEN** they look for a way to leave
- **THEN** there is no "Finish later" button, and the wizard says "You can leave once your key exists."

### Requirement: CONSOLE-010 The wizard's optional screens
The wizard's optional screens MUST do what the table says. Skipping "Invite someone" or "Get told when someone plays"
MUST save nothing; on "Ask to be listed", moving on by "Skip" or "Continue" MUST save a typed description, and only
"Submit for approval" MUST ask to be listed.

| Screen | What it offers | What moving on saves |
|---|---|---|
| Invite someone | "New invite link" makes one invite link, shown in full with a copy control, and a "Note (optional)" of up to 200 characters | the note, when one is typed |
| Get told when someone plays | the delivery modes Nothing, Score Push, Player ping and PIUGame session, all four open, and for any but Nothing a URL and a header value | the header value, then the mode and URL with no mixes chosen, refused as the Webhooks section refuses them (see HOOKS-003, HOOKS-005); a URL that is not an `http` or `https` address is refused with "\"{0}\" isn't a valid link. Include https://" |
| Ask to be listed | a Description of up to 500 characters, and "Submit for approval", disabled until a description is typed | the description, with the name and source link typed at registration; "Submit for approval" saves it and then asks to be listed (see CONSOLE-016), after which the screen says "Marked for review" |

#### Scenario: a description is not a listing request
- **GIVEN** a maker has typed a description on "Ask to be listed" and has not pressed Submit for approval
- **WHEN** they press Skip
- **THEN** the description is saved
- **AND** the tool is not submitted for review

### Requirement: CONSOLE-011 A tool's page is one picture, and every line opens its job
A tool's page MUST show the tool's name, its chip (see CONSOLE-016), a More menu, and a picture of three stops - its
players, PIU Scores and the tool - with the lines the table gives between them (see WIRE-001), each saying where it
stands and what ran on it (see INSIGHT-006, INSIGHT-011). Pressing a line or a stop MUST open its job at its own
address, with the picture still there: right after the pressed line on a phone, beside the picture on an unfolded one,
under it on a desktop. Back, a reload and a sent link MUST open the same line. More MUST offer the same job on each
other tool of the maker's, "Change its name or description", "Make another tool" and "Delete {tool}". The page's
earlier `Console` and `Debug` addresses lead on (see INSIGHT-010, HOOKS-017).

| Line or stop | Address | Its job |
|---|---|---|
| none pressed | `/Developers/{toolId}` | what needs the maker (see CONSOLE-025) and what ran |
| the players, "Ways in" | `/Developers/{toolId}/players` | how players come in |
| "Directory" | `/Developers/{toolId}#directory` | what players read, the maker's Discord, the listing |
| "Sharing with all tools" | `/Developers/{toolId}/players#all` | how players come in |
| "Invite links" | `/Developers/{toolId}/players` | how players come in |
| PIU Scores, "What ran" | `/Developers/{toolId}/insights` | what needs the maker and what ran |
| one for each unrevoked key, or "Key" while there is none | `/Developers/{toolId}/api` | the keys |
| "Deliveries", or the name of the tool's delivery mode | `/Developers/{toolId}/webhooks` | what PIU Scores sends |
| the tool, "Code for it" | `/Developers/{toolId}/code` | samples filled in for the tool |

For a listing-only tool the lines MUST be "Directory" and "Visit" alone, its last stop MUST be the maker's site, and
every other address MUST say "This tool is only a site. It has no key, and nothing is sent to it."

#### Scenario: a listing-only tool's lines
- **GIVEN** "Example Directory" is a listing-only tool
- **WHEN** its maker opens its page
- **THEN** its lines are "Directory" and "Visit"
#### Scenario: back to the line before
- **GIVEN** PlayerOne pressed the "Directory" line of "Example Tracker" and then its "Invite links" line
- **WHEN** they press Back
- **THEN** the "Directory" line is open again

### Requirement: CONSOLE-012 The Directory line saves what players read
The Directory line MUST let the maker edit the fields in the table, drawn as steps (see WIRE-004), with a copy of the
tool's row in the directory beside them that shows what is typed as players would read it. Nothing MUST be saved while
typing: a bar MUST count what changed, and its "Save", which reads "Save, and back to review" for a Public tool (see
REVIEW-007), MUST save them all, each trimmed and a blank optional field cleared. Leaving the line with changes not
saved MUST ask first. Save MUST refuse, before saving anything and at the field itself, a link that is not an absolute
`http` or `https` address, with "\"{0}\" isn't a valid link. Include https://", and a blank name, with "Name was
empty." The source link stays optional until the tool asks to be listed (see REVIEW-003).

| Field | Up to |
|---|---|
| Name (required) | 64 characters |
| Description | 500 characters |
| "Its site", or "Link" for a listing-only tool | 500 characters |
| Public source repository | 500 characters |

#### Scenario: a bare host
- **GIVEN** the maker of "Example Tracker" types `tracker.example.com` as its site
- **WHEN** they press Save
- **THEN** the field says "\"tracker.example.com\" isn't a valid link. Include https://"
- **AND** nothing is saved
#### Scenario: a blank name
- **GIVEN** the maker of "Example Tracker" has cleared its Name
- **WHEN** they press Save
- **THEN** the field says "Name was empty."
- **AND** the tool is still named "Example Tracker"

### Requirement: CONSOLE-013 The Directory line shows how the maker is reached
The Directory line's Discord step MUST show the maker's Discord as the table says. "Link Discord" MUST be offered only
to the tool's own maker, here and wherever the page says that the tool may not take players (see CONSOLE-025), and
connecting Discord from it MUST bring them back to the address it was pressed on (see SIGNMETH-005).

| The maker's Discord | The step shows |
|---|---|
| not linked | "Link your Discord to let other players share their scores with this tool." with the reason that the maintainer can then reach them, the "Link Discord" button and "Discord asks you to confirm, then brings you back here."; to the maintainer, "Not linked" |
| linked | the account as CONSOLE-014 shows it, and to the maker that the maintainer can reach them there and "To use a different account, change it on your Account page.", linking to `/Account?tab=signin` |

#### Scenario: a maker without Discord
- **GIVEN** PlayerOne has no Discord linked and opened their tool's Directory line
- **WHEN** they press "Link Discord" and confirm on Discord
- **THEN** they are back on the Directory line of that tool

### Requirement: CONSOLE-014 The maker's Discord name is asked of Discord
The maker's linked Discord account MUST be read from the account's Discord sign-in, and its name asked of Discord, as
the table says. A name Discord gave MUST be kept for 6 hours; an answer with no name, or a failed one, MUST NOT be kept,
so the next page asks again. The same name MUST be shown on the console, the wizard and Tool Review.

| Discord's answer for the account | Shown |
|---|---|
| a user, with its `Username` | `@` and the username; on the console and the wizard, its first letter beside it |
| no user, or Discord could not be asked | "View on Discord", linking to the account's Discord profile |
| (the stored account is not a Discord user id) | nothing is asked; "View on Discord" |

#### Scenario: Discord cannot be reached
- **GIVEN** PlayerOne's Discord is linked and Discord does not answer
- **WHEN** they open their tool's console
- **THEN** Contact & source shows "Linked" and "View on Discord"

### Requirement: CONSOLE-016 Asking to be listed, and the chip beside a tool's name
The chip beside a tool's name, on its page and the list of tools, MUST say where its listing stands as the first table
gives, and the Directory line's last step MUST show what the second gives. For the maker, "Message DrMurloc on
Discord" MUST be a link to the PIU Scores Discord, in a new tab, and for a tool that is Private or Rejected the same
press MUST ask for it to be listed (see REVIEW-003). It MUST be off while the tool lacks something REVIEW-003 checks,
saying "Still open: {what}", and while a change is not saved, saying "Save first." On another maker's tool the
maintainer MUST be offered "Put it in your queue" instead, which asks the same and opens nothing. A request that is
refused MUST be shown as its message. What takes a listed tool out of the directory again is stated in REVIEW-008.

| Listing state (see REVIEW-002) | Chip |
|---|---|
| Public | "Listed" |
| Awaiting review | "Awaiting review" |
| Rejected | "Turned down" |
| Private | "Not listed" |

| The tool is | The last step shows |
|---|---|
| Public | "Listed since {date}." and how often players pressed its links (see INSIGHT-006) |
| Awaiting review | "Waiting on a human — give them a nudge", that the maintainer hears about it from the maker, on Discord, and "Message DrMurloc on Discord", which then only opens Discord; to the maintainer, "It's in your queue" |
| Private | that every tool is looked at before it's listed, and "Message DrMurloc on Discord" |
| Rejected | the same, and above the steps "The listing was turned down" with the reason |

#### Scenario: a description typed but not saved
- **GIVEN** "Example Tracker" was saved with no description, has a source link and a maker with Discord linked
- **WHEN** its maker types a description and doesn't save it
- **THEN** "Message DrMurloc on Discord" is off, beside "Save first."
#### Scenario: ready to be listed
- **GIVEN** "Example Tracker" is saved with a description and a source link, and its maker has Discord linked
- **WHEN** its maker presses "Message DrMurloc on Discord"
- **THEN** the PIU Scores Discord opens in a new tab
- **AND** the chip reads "Awaiting review"

### Requirement: CONSOLE-017 Deleting a tool
"Delete {tool}" in the More menu MUST ask first, under "Delete {tool}?", saying what stops: "Its keys stop working,
its webhooks stop firing, and the {n} players connected to it lose access.", without the players when there are none,
"It leaves the directory." for a Public listing-only tool, and that none of it can be brought back. Only "Delete tool"
in that dialog MUST delete, and "Keep it" MUST change nothing. Deleting MUST remove the tool with its keys, invite
links, connections, blocks, mixes, deliveries and activity, and MUST return the maker to `/Developers`, and the
maintainer who deleted another maker's tool to Tool Review.

#### Scenario: confirming the delete
- **GIVEN** "Example Tracker" has a live key
- **WHEN** its maker confirms "Delete tool"
- **THEN** the tool is gone from their tools
- **AND** a request with its key is answered `401`

### Requirement: CONSOLE-018 A tool's keys
The keys' panel MUST list the tool's unrevoked keys, newest first, each with its name, `…` and its last four
characters, the tag the table gives, when it last authenticated a request or "Never used", "Expires {date}" or "Never
expires", and, when the rate limit refused it in the last 24 hours, how often. A revoked key MUST NOT be listed.

| The key | Tag |
|---|---|
| past its expiry | "Expired" |
| expiring within 14 days | "Expires in {n} days", whole days rounded down |
| otherwise | none |

#### Scenario: an expired key
- **GIVEN** the key "old-laptop" expired yesterday and was never revoked
- **WHEN** the maker opens the tool's keys
- **THEN** "old-laptop" is listed with "Expired"

### Requirement: CONSOLE-019 A tool holds at most two live keys
A tool MUST hold at most two live keys - unrevoked and not expired - so one can be replaced with no downtime. While it
holds two, the form that creates one MUST be gone, with words in its place saying that both places are taken and one
has to be revoked first; creating a third all the same MUST be refused with "A tool can have 2 keys live at once —
enough to roll one without downtime. Revoke the one you are replacing first.", in English in every locale. A revoked
or expired key MUST NOT count.

#### Scenario: an expired key does not count
- **GIVEN** "Example Tracker" has one live key and one expired key
- **WHEN** its maker creates a key
- **THEN** the key is created

### Requirement: CONSOLE-020 Creating a key, shown once
Under the keys, "Create an API key", or "Create another key", MUST ask for a Key name (required, up to 64 characters)
and when it expires, from the table, counted from the moment the key is created, and choosing "Never" MUST warn that
the key stays valid until it is revoked by hand. A new key MUST be `piu_scores_live_` and 64 lowercase hexadecimal
characters, shown in the form's place under "Copy your key now", with a copy control, "Send it like this" giving
`Authorization: Bearer` and the key, how to paste it into Swagger, and its expiry. It MUST stay there until "I've
saved it", also when the maker looks at another line of the tool in between, and leaving the tool before that MUST ask
first. PIU Scores MUST keep only a hash of it, so after that, or after a reload, the key MUST NOT be readable anywhere
again.

| Expiry | The key expires |
|---|---|
| "30 days" | 30 days after it is created |
| "90 days" | 90 days after |
| "6 months" (the default) | 182 days after |
| "1 year" | 365 days after |
| "Never" | never (see APIAUTH-004) |

#### Scenario: the key once it is saved
- **GIVEN** the maker created the key "nightly-sync" and pressed "I've saved it"
- **WHEN** they open the tool's keys again
- **THEN** "nightly-sync" shows only its last four characters
#### Scenario: a look at another line
- **GIVEN** the maker created the key "nightly-sync" and hasn't pressed "I've saved it"
- **WHEN** they press the tool's "Invite links" line and then the key's line
- **THEN** the whole key is still there to copy

### Requirement: CONSOLE-021 Revoking a key
"Revoke" MUST ask on the spot, "Revoke {key}?", saying anything still using the key starts getting `401` at once and
that a revoked key cannot be brought back; "Keep it" MUST change nothing, and "Revoke key" MUST revoke the key at once
(see APIAUTH-004) and drop it from the list and the picture.

#### Scenario: revoked
- **GIVEN** "Example Tracker" holds the key "nightly-sync"
- **WHEN** its maker presses Revoke and then "Revoke key"
- **THEN** "nightly-sync" is no longer listed
- **AND** a request with it is answered `401`

### Requirement: CONSOLE-022 Invite links
"Invite links" MUST list the tool's unrevoked invite links, oldest first, each showing its whole address
(`/CommunityTools/Invite/{code}` on the site), the day it was made, "Copy link", "Where you shared it" and "Revoke".
"New invite link" MUST add one. "Where you shared it" MUST be saved when the maker leaves the box, trimmed and up to
200 characters, a blank one clearing it, and MUST NOT be shown to the player who follows the link. "Revoke" MUST ask
on the spot, naming the link by its note or its day, and saying that whoever still has it sees that it doesn't work
and that players who came in by it stay connected; only "Revoke link" MUST revoke it and drop it from the list, after
which the link's page says it doesn't work (see TOOLDIR-014). While the tool cannot take players beyond its maker (see
SHARE-003) and has a link, the list MUST say "Nobody can connect through these links yet." and "Link your Discord
first. Links you've already shared start working as soon as you do.", with "Link Discord" for the tool's own maker.

#### Scenario: a note on a link
- **GIVEN** "Example Tracker" has one invite link with no note
- **WHEN** its maker types "posted in the club chat" under "Where you shared it" and leaves the box
- **THEN** the note is kept when the page is opened again
#### Scenario: revoking a link
- **GIVEN** PlayerSix connected to "Example Tracker" by an invite link
- **WHEN** its maker presses "Revoke" beside that link and then "Revoke link"
- **THEN** the link's page says "This invite link doesn't work"
- **AND** "Example Tracker" still reads PlayerSix

### Requirement: CONSOLE-023 The connected count leaves out the maker
The first stop of a tool's picture ("{n} players share with it, besides you"), "Connected" beside its invite links
("{n} players, and you"), the list of tools and the delete warning MUST count the players the tool may read other than
its maker, and "Connected" MUST say "You are connected to your own tool, so you always have one real player to build
against."

#### Scenario: a brand-new tool
- **GIVEN** PlayerOne has just registered "Example Tracker", and nobody shares with all tools
- **WHEN** they open its page
- **THEN** its first stop reads "0 players" and "only you"

### Requirement: CONSOLE-024 Code filled in for the tool
"Code for it" MUST offer two samples, "The tool asks" and "PIU Scores calls", each in C#, Java, Python and TypeScript,
with a copy control, and the first MUST stand beside the keys too, the second beside the deliveries. They MUST be
filled in from the tool as the table says. The first MUST list the players the tool may read and then read each one's
best scores by id, follow `next` as the full address it is, wait out a `429` for its `Retry-After` and one second
more, and stop on any other failure. The second MUST turn away a call without the request header, answer a
verification call, which carries no delivery id, with the verification secret, skip a delivery id it has handled and a
test delivery (see DELIVERY-006), save the scores under `changes` (see DELIVERY-003), ask for the rest where `next`
says (see DELIVERY-004), and count a delivery as handled only once its scores are saved. The page MUST link to
Swagger.

| Value | Filled in with | When the tool has none |
|---|---|---|
| the site's address | the address the page is served from | - |
| the key | `piu_scores_live_`, `…` and the last four characters of the tool's newest unrevoked key, never the whole key | `piu_scores_live_…` |
| the mix | one of the mixes the tool's webhook takes | `Phoenix2` |
| the webhook's path | the path of the tool's webhook URL | `/hooks/piu`, and the page says "Give PIU Scores your server's address, and its path fills in here." |
| the request header | `X-PIU-Scores-Token` (see HOOKS-007) | - |

#### Scenario: the Python API sample
- **GIVEN** "Example Tracker"'s newest key ends `ab12` and its webhook takes Phoenix 2 alone
- **WHEN** its maker picks Python under "Code for it"
- **THEN** the sample sends `Bearer` with a key ending `…ab12`
- **AND** reads each player's scores with `mix=Phoenix2`
#### Scenario: a server built from the sample
- **GIVEN** a server runs the webhook sample as it is printed, in any of the four languages, and saving one delivery's scores fails halfway
- **WHEN** the same delivery is sent again
- **THEN** the server saves its scores

### Requirement: CONSOLE-025 What needs the maker comes first
Above what ran, a tool's page MUST list what the table gives, each in words with the button that leads to it, and MUST
show nothing there when nothing holds.

| While | It says | The button |
|---|---|---|
| the tool may not take players (see SHARE-003), on the maker's own page | "Only you can use this tool right now.", why Discord is needed, and that everybody who shares with all tools comes in at once when the tool accepts them | "Link Discord" |
| the newest delivery that was answered failed | how many of the last ten failed, since which day and how, as "9 of the last 10 deliveries failed" with "4 timed out, 5 got a 500" | "See them" |
| the newest one got through, and others failed in the last 2 days | "{n} deliveries failed in the last 2 days" | "See them" |
| the tool has a delivery mode, and its webhook URL is not verified | "Your server isn't verified" and that nothing is sent until it is | "Verify it" |
| the listing was turned down | "The listing was turned down" and the reason (see REVIEW-006) | "Change it" |
| a key is past its expiry, or expires within 14 days | "{key} has expired", or "{key} expires in {n} days" and that no email goes out | "See it", or "Create one" while there is no other live key |
| a key was refused by the rate limit in the last 24 hours | "Turned away {n} times in 24 hours for asking too fast" | "The key" |

With each failed delivery the page MUST say what becomes of it: after five tries it isn't sent again, but its scores
are still in the API, and a PIUGame session is handed over once, never again.

#### Scenario: all is well
- **GIVEN** "Example Tracker" is listed, its key is good for a year and its deliveries get through
- **WHEN** its maker opens its page
- **THEN** what ran is the first thing under the picture
#### Scenario: a server that answers again
- **GIVEN** three deliveries of "Example Tracker" failed yesterday, and every one since got through
- **WHEN** its maker opens its page
- **THEN** it says "3 deliveries failed in the last 2 days"

### Requirement: CONSOLE-026 The all-tools switch saves at once
Beside the invite links of a tool that reads scores MUST stand the "Accept players who share with all tools" switch
SHARE-005 describes, with "Off means only people who connect to you directly.", saved as soon as it is pressed. When
turning it off ends the tool's access to players, the page MUST say to how many, with Undo (see LIB-011). For a tool
in PIUGame session mode the switch's place MUST say that sharing with all tools never reaches it, because every player
has to agree to that one by one.

#### Scenario: turned off by mistake
- **GIVEN** "Example Tracker" reads 1,113 players who share with all tools, and 3 who connected directly
- **WHEN** its maker turns the switch off
- **THEN** the page says that it can't read 1,113 players any more
- **AND** offers Undo

### Requirement: CONSOLE-027 The guide for an AI agent, and the schema
"Code for it" MUST offer "Download the guide" and "Download the schema". The guide MUST be one Markdown file named
after the tool, `{tool}-piu-scores.md`, that holds what the table says, in English in every locale. It MUST be
answered only to whoever may open the tool's page (see CONSOLE-001, CONSOLE-002), and to anyone else as an address no
page answers. It MUST NOT hold a key, the request header's value or the verification secret, and the tool's webhook
URL MUST be cut before its `?`. The schema MUST be the site's OpenAPI document (see APICONV-012), saved as
`piu-scores-openapi.json`.

| The guide holds | Taken from |
|---|---|
| how many players the tool reads and how they came, its keys by name and last four characters, its delivery mode, its mixes, and what is set and verified | the tool as it is saved |
| the rules a tool keeps to, signing in, paging, limits and refusals, a delivery's body, verification and retries | the API's and the deliveries' own rules |
| every endpoint a tool key can call, with its parameters | the site's OpenAPI document, when the guide is asked for |
| both samples of CONSOLE-024 | in the language picked on the page |

#### Scenario: someone else asks
- **GIVEN** PlayerOne made "Example Tracker", and PlayerTwo is signed in and is not the maintainer
- **WHEN** PlayerTwo opens the address of its guide
- **THEN** the answer is `404`
#### Scenario: an address with a key in it
- **GIVEN** the webhook URL of "Example Tracker" is `https://tracker.example.com/hook?token=abc`
- **WHEN** its maker downloads the guide
- **THEN** the guide says `https://tracker.example.com/hook`
- **AND** `abc` is nowhere in it
