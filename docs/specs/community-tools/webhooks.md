---
prefix: HOOKS
claims:
  routes: [/Developers/{ToolId:guid}/webhooks]
  api: [GET Developers/{toolId:guid}/Debug]
---
# Webhooks - setting up how a tool hears about new scores

## Purpose

A tool's maker can have PIU Scores call their own server when a player the tool reads has new scores, instead of
asking the API for them. The deliveries line of a tool's page (see CONSOLE-011) is where they set that up: what
arrives (the delivery mode), from which mixes, the request header their server checks, where it goes (the tool's
webhook URL), and the response secret that proves the server is theirs. Nothing is sent until the webhook URL passes
verification, and a maker can then send a test and read what every delivery was answered with. What a delivery
carries, how retries work and how many times one can arrive are the webhook deliveries spec's; handing a PIUGame
session to a tool is the PIUGame session spec's; the page around this line is the Developers spec's. The maker's
server is another system, and its behavior is not described here.

## Requirements

### Requirement: HOOKS-001 A tool's deliveries belong to its maker and the maintainer
`/Developers/{ToolId}/webhooks` MUST let a tool's maker and the maintainer change its delivery settings and verify its
webhook URL, and MUST refuse those changes from anyone else with "That tool doesn't exist, or isn't yours.", as it
does for a tool that does not exist; only the maker MUST be offered "Send a test" and be able to send one (see
HOOKS-015). Who may open the page at all is CONSOLE-001's rule.

| Action | The maker | The maintainer | Anyone else |
|---|---|---|---|
| Save the delivery mode, the address, the header, the secret and the mixes | yes | yes | refused |
| Verify | yes | yes | refused |
| Send a test | yes | not offered, and refused | refused |

#### Scenario: the maintainer opens another maker's tool
- **GIVEN** the tool Planner belongs to PlayerOne, its webhook URL is verified and its mode is Score Push
- **WHEN** the maintainer opens Planner's deliveries
- **THEN** they can change and save its delivery settings
- **AND** no "Send a test" button is shown

### Requirement: HOOKS-002 Four delivery modes, and Nothing hides the rest
The deliveries' panel MUST offer four delivery modes as cards, the selected one marked, each with the words the table
gives; what each mode sends is stated in DELIVERY-004 and PGSESS-007. With Nothing selected it MUST show no other
step; with any other mode the steps for the mixes, the request header, the server's address, the secret and Verify, in
this order (see WIRE-004). A mode other than Nothing MUST NOT be saved without a webhook URL: the page refuses it at
the address with "Pick where to deliver, or choose Nothing.", and saving Nothing MUST clear the saved webhook URL and
its verification.

| Card | Its words |
|---|---|
| `Nothing` | "You call the API when you want it." |
| `Score Push` | "The first 100 scores of an import arrive. When there are more, a link says where to ask for the rest with your key." |
| `Player ping` | "Just "this player imported". You come and fetch what you need." |
| `PIUGame session` | that the player's official-site session key is forwarded so the tool runs its own import, and the locked line while the card is locked (see HOOKS-003) |

#### Scenario: turning deliveries off
- **GIVEN** Planner is in Score Push mode with a verified webhook URL
- **WHEN** PlayerOne selects Nothing and presses Save
- **THEN** Planner's mode is Nothing and it has no saved webhook URL
- **AND** only the four cards are left

### Requirement: HOOKS-003 PIUGame session mode is entered only with no connected players and a header
Entering PIUGame session mode MUST need no connected players and a request header, and a session MUST be delivered
only to a verified webhook URL; the `PIUGame session` button's lock and both refusals are as PGSESS-006 states, and a
header value typed in the same Save counts (see HOOKS-009).

#### Scenario: no header saved
- **GIVEN** Planner is in Score Push mode with a verified webhook URL, no connected players and no header value saved
- **WHEN** PlayerOne selects `PIUGame session` and presses Save with the header box empty
- **THEN** Planner stays in Score Push mode

### Requirement: HOOKS-004 The server's address takes an http or https URL
"Your server's address" MUST take up to 500 characters, and Save MUST refuse, before anything is saved and at the box
itself, a URL that is not an absolute address whose scheme is `https` or `http`, with "“{0}” isn't a valid link.
Include https://", the URL in place of {0}.

#### Scenario: an ftp address
- **GIVEN** Planner is in Score Push mode, and PlayerOne has entered `ftp://hooks.example.com/score` as its server's address
- **WHEN** PlayerOne presses Save
- **THEN** the box says "“ftp://hooks.example.com/score” isn't a valid link. Include https://"
- **AND** Planner's saved webhook URL is unchanged

### Requirement: HOOKS-005 A private-network address is refused
Where private webhook targets are not allowed (`CommunityTools:AllowPrivateWebhookTargets`), a webhook URL whose host
is a private-network name or resolves to a private address MUST be refused, at the address, with "That address is on a
private network, so PIU Scores won't deliver to it. Use a public hostname, or run PIU Scores locally to develop
against localhost."

#### Scenario: a localhost address
- **GIVEN** private webhook targets are not allowed
- **WHEN** PlayerOne saves `http://localhost:5000/hook` as Planner's webhook URL
- **THEN** the page shows the private-network refusal

### Requirement: HOOKS-006 A local run verifies only local targets
Where public webhook targets are not allowed (`CommunityTools:AllowPublicWebhookTargets`), a verification of a target
that is not local MUST be refused, as `RefusedTarget`, with nothing sent; deliveries and session hand-offs are refused
the same way (see DELIVERY-009, PGSESS-011).

#### Scenario: verifying a public address from a local run
- **GIVEN** public webhook targets are not allowed, and Planner's saved webhook URL is `https://hooks.example.com/score`
- **WHEN** PlayerOne presses Verify
- **THEN** nothing is sent
- **AND** the page says that it didn't pass

### Requirement: HOOKS-007 One request header, its value the maker's
Every Save MUST store the header value - the one typed, or else the one already saved - under the name
`X-PIU-Scores-Token`, which "The header your server checks" shows and the maker cannot change, and the verification
request MUST carry the stored header with its value unchanged, and no such header while no value is saved; deliveries
carry it as DELIVERY-002 states. The value MUST be kept so that it can be sent and MUST NOT be shown back: a saved one
shows as "Set", beside an empty box (up to 128 characters) that takes a new one. A Save with the box empty MUST keep
the saved value, so a saved value can be replaced but never removed. A Save with Nothing selected MUST keep it too,
whatever was typed before.

#### Scenario: saving the mixes leaves the header alone
- **GIVEN** Planner has a header value saved, and PlayerOne has changed its mixes and typed nothing in the header's box
- **WHEN** PlayerOne presses Save
- **THEN** Planner's next verification request carries the same header value as before

### Requirement: HOOKS-008 The response secret proves the server is the maker's
The secret MUST NOT be sent with any request PIU Scores makes and MUST be kept only as a hash, so it can never be
shown back: a saved one shows as "Set", beside an empty box that takes a new one, up to 128 characters. Any text is
accepted as the secret, and spaces around it are not part of it; "Generate one" MUST fill the box with a new secret -
`vfy_` followed by 48 lowercase hexadecimal characters - shown with a copy control and "Copy it into your handler and
press Save. Only a hash is kept, so this is the last time you'll see it here." until it is saved or the maker leaves
the line. A Save with a secret typed MUST replace the saved one and withdraw the webhook URL's verification, and
before it, while the server is verified, the page MUST say that nothing is sent from then until the server has
answered with it; a Save with the box empty MUST keep the saved secret.

#### Scenario: a new secret means verifying again
- **GIVEN** Planner's webhook URL was verified against its saved secret, and PlayerOne has generated a new secret
- **WHEN** PlayerOne presses Save
- **THEN** Planner's server shows "Not verified — nothing is being sent"

### Requirement: HOOKS-009 Save stores the header, then the secret, then the delivery
Nothing MUST be saved while typing: a bar MUST count what changed, and leaving the line with changes not saved MUST
ask first. Its Save MUST first run the page's own checks (see HOOKS-002, HOOKS-004), then store the header value, then
the secret when one is typed, then the mode, webhook URL and mixes together. A step that is refused MUST show its
refusal, MUST leave the steps before it saved and the steps after it not, and the panel MUST then show what was saved
as saved and keep the rest as it was typed. A saved webhook URL that differs from the one before MUST withdraw the
verification, and before that Save the page MUST say that nothing is sent until the new address is verified and that
what players import in between isn't sent later; changing only the mode with the same URL MUST keep it, and a URL that
differs from the saved one only in how it is written - the slash a bare host is saved with, or the letter case of its
host - MUST count as the same URL. After a Save that leaves the server to be verified, the page MUST stand at Verify.

#### Scenario: a refused URL keeps the new header
- **GIVEN** private webhook targets are not allowed, Planner is in Player ping mode with a header value saved, and PlayerOne has typed a new header value and an address whose host resolves to a private one
- **WHEN** PlayerOne presses Save
- **THEN** the page shows the private-network refusal and Planner's webhook URL is unchanged
- **AND** Planner's saved header value is the new one
#### Scenario: a header saved in the same press
- **GIVEN** Planner has a webhook URL saved, no connected players and no header value saved, and PlayerOne has selected `PIUGame session` and typed a header value
- **WHEN** PlayerOne presses Save
- **THEN** Planner is in PIUGame session mode
#### Scenario: a mode change keeps verification
- **GIVEN** Planner is in Player ping mode with a verified webhook URL
- **WHEN** PlayerOne selects Score Push, keeps the URL and presses Save
- **THEN** Planner's webhook URL is still verified

### Requirement: HOOKS-010 Verify checks the saved webhook URL
Verify MUST be the last step of every mode but Nothing, and MUST be on only while a secret and a webhook URL are
saved, neither has a change waiting for Save, and no verification is running. The step MUST say why it is off and how
the server stands, as the first table says, and why a verification failed (see HOOKS-012) in the words of the second.

| State | The step shows |
|---|---|
| No secret saved | "Save a verification secret first." |
| The address or a new secret not saved yet | "Save first.", and for a verified server "What you changed has to be verified again." |
| The saved URL not verified | "Not verified — nothing is being sent" |
| The saved URL verified | "Verified {date}", the day it was verified, and the button reads "Verify again" |
| A verification passed | "Verified — deliveries are on." |
| A verification failed | "That didn't pass", why, and "What was verified before stays as it was." |
| Verify refused with a message | that message; for a private-network address, HOOKS-005's words |

| The reason | Its words |
|---|---|
| `Timeout` | "No answer in 10 seconds" |
| `DnsFailure` | "Its address wasn't found" |
| `TlsFailure` | "The secure connection failed" |
| `RefusedTarget` | "That address is on a private network" |
| `InvalidResponse`, with a status code | "It answered {code}, but without the secret" |
| `InvalidResponse`, with none | "It couldn't be reached" |
| `ClientError`, `ServerError` | "It answered {code}" |

#### Scenario: an edited URL waits for Save
- **GIVEN** Planner has a secret and the webhook URL `https://hooks.example.com/score` saved
- **WHEN** PlayerOne changes the address to `https://hooks.example.com/v2/score`
- **THEN** Verify is off
- **AND** the step says "Save first."

### Requirement: HOOKS-011 The verification request carries nothing to echo
Verify MUST POST the JSON body `{"type":"url_verification"}` to the saved webhook URL with the request header (see
HOOKS-007), no delivery id and nothing the answer could be copied from, and MUST give up after 10 seconds.

#### Scenario: the request a maker's server receives
- **GIVEN** Planner has a header value, a secret and its webhook URL saved
- **WHEN** PlayerOne presses Verify
- **THEN** Planner's server receives a POST whose body is `{"type":"url_verification"}`
- **AND** the request carries `X-PIU-Scores-Token` with Planner's header value
- **AND** neither the body nor any header holds the secret

### Requirement: HOOKS-012 What the maker's server answers decides the verification
A verification MUST pass only when the server answers with a 2xx status and the first 500 characters of the response
body carry the saved secret, read as the table's first rows say; every other answer MUST fail with the reason the table
names, and a failed verification MUST leave the webhook URL's earlier state as it was, verified or not. A pass MUST mark
the webhook URL verified at that moment and change nothing else about the tool. When the address or the secret was
changed while the server was answering, or the tool was deleted, the verification MUST change nothing and MUST be
refused, the first with "The address or the secret changed while your server was answering. Verify again.", in English in
every locale.

| The server's answer | Outcome |
|---|---|
| 2xx, the body, its surrounding spaces and line breaks trimmed, is the secret | verified |
| 2xx, the trimmed body is the secret in double quotes | verified |
| 2xx, the secret is one of the body's double-quoted strings, as in `{"secret":"vfy_..."}` | verified |
| 2xx, the secret not found that way, including an empty body, a body echoing the request, or the secret only after the first 500 characters | `InvalidResponse`, with the status code |
| a 5xx status | `ServerError`, with the status code |
| any other status | `ClientError`, with the status code |
| no answer within 10 seconds | `Timeout` |
| the host name does not resolve | `DnsFailure` |
| the secure connection fails | `TlsFailure` |
| any other failure to connect or read the answer | `InvalidResponse` |
| refused before sending (see HOOKS-006, DELIVERY-016) | `RefusedTarget` |

#### Scenario: the secret inside a JSON answer
- **GIVEN** Planner's saved secret is `vfy_0123456789abcdef0123456789abcdef0123456789abcdef`
- **WHEN** Planner's server answers the verification with 200 and `{"ok":true,"secret":"vfy_0123456789abcdef0123456789abcdef0123456789abcdef"}`
- **THEN** Planner's webhook URL is verified

#### Scenario: a listing approved meanwhile
- **GIVEN** Planner is awaiting review, and PlayerOne has pressed Verify and its server has not answered yet
- **WHEN** the maintainer approves Planner and its server then answers with the secret
- **THEN** Planner's webhook URL is verified
- **AND** Planner is still Public

#### Scenario: the request echoed back
- **GIVEN** Planner's webhook URL is not verified
- **WHEN** Planner's server answers the verification with 200 and `{"type":"url_verification"}`
- **THEN** the page says "It answered 200, but without the secret"
- **AND** Planner's webhook URL stays not verified

### Requirement: HOOKS-013 Nothing is sent to a webhook URL that has not passed verification
A delivery, test or session hand-off MUST NOT be sent to a webhook URL that has not passed verification (see
DELIVERY-001, PGSESS-001), and a verification MUST hold until the webhook URL changes, delivery is turned off or a new
secret is saved: it MUST NOT expire or be checked again on its own.

#### Scenario: an old verification still holds
- **GIVEN** Planner is in Player ping mode, its webhook URL passed verification on 2026-10-27, nothing about Planner has changed since, and PlayerTwo is connected to it
- **WHEN** PlayerTwo's scores are announced on 2026-11-27
- **THEN** Planner's server receives a delivery

### Requirement: HOOKS-014 The mixes a tool hears about
"From which mixes" MUST offer the mixes whose imports are announced - Phoenix, Phoenix 2, Rise and Rise Arcade (see
DELIVERY-005) - as chips, newest first, a picked one lit, and after them any other mix the tool still has picked, so
it can be taken out, saying that XX and older mixes never send anything. A Save MUST replace the tool's mixes with the
ones picked. A tool with mixes picked hears only about those mixes, and a tool with none picked about every mix (see
DELIVERY-001, PGSESS-001).

#### Scenario: unpicking a mix
- **GIVEN** Planner has Phoenix and Phoenix 2 picked, and PlayerOne has unpicked Phoenix
- **WHEN** PlayerOne presses Save
- **THEN** Phoenix 2 alone is picked
#### Scenario: a mix that never sends
- **GIVEN** Planner has Prime picked from before
- **WHEN** PlayerOne opens its deliveries
- **THEN** Prime is offered beside the four, picked
- **AND** once it is unpicked and saved, it is not offered again

### Requirement: HOOKS-015 Send a test fires a marked delivery about the maker
Once a tool's delivery mode is not Nothing and its webhook URL is verified, its maker MUST be offered "Send a test",
which MUST send one test delivery (see DELIVERY-006), wait for the server's answer, say "Test sent to {host}. What
came back is in the list.", and show that answer first in "What was sent" (see HOOKS-018). While a change is not saved
the button MUST be off, saying "Save first." and where a test goes. In PIUGame session mode it MUST be off, saying
instead, saved or not, that a session is never written down, so there is nothing to test with.

#### Scenario: a Score Push test
- **GIVEN** Planner is in Score Push mode with a verified webhook URL and only Phoenix picked
- **WHEN** PlayerOne presses "Send a test"
- **THEN** Planner's server receives a test delivery about PlayerOne on Phoenix
- **AND** its answer is the first line of "What was sent"

### Requirement: HOOKS-016 The page says when a delivery arrives twice
Beside the webhook sample the page MUST say "A delivery can arrive twice: when your server got it but answered late or
with an error, it is sent again. Its X-PIU-Delivery-Id stays the same, so skip one you've already seen. PIUGame
session deliveries are never sent again." (see DELIVERY-014, PGSESS-009).

#### Scenario: a maker writes a handler
- **GIVEN** Planner's mode is Score Push
- **WHEN** PlayerOne opens its deliveries
- **THEN** the page says that a delivery can arrive twice, and that its id stays the same

### Requirement: HOOKS-017 The old Debug address moves here for good
`GET /Developers/{toolId}/Debug` MUST answer with a permanent redirect (301) to `/Developers/{toolId}/webhooks` for any
tool id, whoever asks.

#### Scenario: an old bookmark
- **GIVEN** a maker kept a bookmark to their tool's Debug page
- **WHEN** they open it
- **THEN** the answer is a 301 to the tool's deliveries

### Requirement: HOOKS-018 What was sent stands above the settings
Once anything was sent, the deliveries' panel MUST open with "What was sent": the delivery lines among the tool's 500
most recent activity lines (see INSIGHT-007), at most 50, newest first, each with its day and time, the status code
when the server answered one, and the words of the table. While any failed, "{n} failed" MUST show those alone, and
`/Developers/{toolId}/webhooks#failed` MUST open them so; with Nothing selected the list MUST show at that address
only. Under them MUST stand what becomes of a failed one: it is tried five times in all, over about an hour, and then
not sent again (see DELIVERY-010), and for a tool in PIUGame session mode that a session is handed over once (see
PGSESS-009).

| The delivery | Its words |
|---|---|
| got through | "Delivered" |
| waits for its first answer | "On its way" |
| failed with `Timeout` | "No answer in 10 seconds" |
| failed with `DnsFailure` or `TlsFailure` | "Couldn't reach your server" |
| failed for another reason, with a status code | "Your server answered", with the code |
| failed for another reason, with none | "Not delivered" |

#### Scenario: looking for what went wrong
- **GIVEN** three of Planner's last twenty deliveries were answered `500`
- **WHEN** PlayerOne presses "3 failed"
- **THEN** three lines are left, each "Your server answered" with `500`
