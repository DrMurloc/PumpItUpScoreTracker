---
prefix: HOOKS
claims:
  routes: [/Developers/{ToolId:guid}/webhooks]
  api: [GET Developers/{toolId:guid}/Debug]
---
# Webhooks - setting up how a tool hears about new scores

## Purpose

A tool's maker can have PIU Scores call their own server when a player the tool reads has new scores, instead of
asking the API for them. The Webhooks section of a tool's console is where they set that up: what arrives (the
delivery mode), where it goes (Your API, the tool's webhook URL), the request header their server checks, the response
secret that proves the server is theirs, and which mixes count. Nothing is sent until the webhook URL passes
verification, and a maker can then send a test. What a delivery carries, how retries work and how many times one can
arrive are the webhook deliveries spec's; handing a PIUGame session to a tool is the PIUGame session spec's; the console
around this section is the Developers spec's, and the record of what was sent is on Insights. The maker's server is
another system, and its behavior is not described here.

## Requirements

### Requirement: HOOKS-001 The Webhooks section belongs to the tool's maker and the maintainer
`/Developers/{ToolId}/webhooks` MUST let a tool's maker and the maintainer change its delivery settings and verify its
webhook URL, and MUST refuse those changes from anyone else with "That tool doesn't exist, or isn't yours.", as it does
for a tool that does not exist; only the maker MUST be offered "Send a test" and be able to send one (see HOOKS-015).
Who may open the section at all is the console's rule (see CONSOLE-001).

| Action | The maker | The maintainer | Anyone else |
|---|---|---|---|
| Save the delivery mode, Your API, the header, the secret and the mixes | yes | yes | refused |
| Verify | yes | yes | refused |
| Send a test | yes | not offered, and refused | refused |

#### Scenario: the maintainer opens another maker's tool
- **GIVEN** the tool Planner belongs to PlayerOne, its webhook URL is verified and its mode is Score Push
- **WHEN** the maintainer opens Planner's Webhooks section
- **THEN** they can change and save its delivery settings
- **AND** no "Send a test" button is shown

### Requirement: HOOKS-002 Four delivery modes, and Nothing hides the rest
The section MUST offer four delivery modes as buttons, the selected one filled, with one line under them describing
the selected mode, as the table says; what each mode sends is stated in DELIVERY-004 and PGSESS-007. With Nothing
selected the section MUST show no other card; with any other mode it MUST show Your API, and once Your API holds a URL,
the Request Header, Response Secret and Mixes cards. A mode other than Nothing MUST NOT be saved without a webhook URL:
the page refuses it with "Pick where to deliver, or choose Nothing.", and saving Nothing MUST clear the saved webhook
URL and its verification.

| Button | The line under it |
|---|---|
| `Nothing` | "Poll the API instead." |
| `Score Push` | "The scores themselves, 100 per delivery, with a next link when there are more." |
| `Player ping` | "Just "this player imported". You pull what you need from the API." |
| `PIUGame session` | a line saying the player's official-site session key is forwarded so the tool runs its own import, or the locked line while the button is locked (see HOOKS-003) |

#### Scenario: turning deliveries off
- **GIVEN** Planner is in Score Push mode with a verified webhook URL
- **WHEN** PlayerOne selects Nothing and presses Save
- **THEN** Planner's mode is Nothing and it has no saved webhook URL
- **AND** only the Delivery card is shown

### Requirement: HOOKS-003 PIUGame session mode is entered only with no connected players and a header
Entering PIUGame session mode MUST need no connected players and a request header, and a session MUST be delivered
only to a verified webhook URL; the `PIUGame session` button's lock and both refusals are as PGSESS-006 states, and a
header value typed in the same Save counts (see HOOKS-009).

#### Scenario: no header saved
- **GIVEN** Planner is in Score Push mode with a verified webhook URL, no connected players and no header value saved
- **WHEN** PlayerOne selects `PIUGame session` and presses Save with the header box empty
- **THEN** Planner stays in Score Push mode

### Requirement: HOOKS-004 Your API takes an http or https URL
Your API MUST take up to 500 characters, and Save MUST refuse, before anything is saved, a URL that is not an absolute
address whose scheme is `https` or `http`, with "\"{0}\" isn't a valid link. Include https://", the URL in place
of {0}.

#### Scenario: an ftp address
- **GIVEN** Planner is in Score Push mode, and PlayerOne has entered `ftp://hooks.example.com/score` as Your API
- **WHEN** PlayerOne presses Save
- **THEN** the page says "\"ftp://hooks.example.com/score\" isn't a valid link. Include https://"
- **AND** Planner's saved webhook URL is unchanged

### Requirement: HOOKS-005 A private-network address is refused
Where private webhook targets are not allowed (`CommunityTools:AllowPrivateWebhookTargets`), a webhook URL whose host
is a private-network name or resolves to a private address MUST be refused with "That address is on a private network,
so we won't deliver to it — from our servers it would point at our own infrastructure rather than yours. Use a public
hostname, or run PIU Scores locally to develop against localhost."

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
- **AND** the result line reads "Failed: RefusedTarget"

### Requirement: HOOKS-007 One request header, its value the maker's
Every Save MUST store the header value - the one typed, or else the one already saved - under the name
`X-PIU-Scores-Token`, which the Request Header card shows and the maker cannot change, and the verification request
MUST carry the stored header with its value unchanged, and no such header while no value is saved; deliveries carry it
as DELIVERY-002 states. The value MUST be kept so that it can be sent and MUST NOT be shown back: a saved value shows as
"Set" beside "Set a new one", which opens an empty box (up to 128 characters) for a replacement. A Save with the box
empty MUST keep the saved value, so a saved value can be replaced but never removed.

#### Scenario: saving the mixes leaves the header alone
- **GIVEN** Planner has a header value saved, and PlayerOne has changed its mixes without opening "Set a new one"
- **WHEN** PlayerOne presses Save
- **THEN** Planner's next verification request carries the same header value as before

### Requirement: HOOKS-008 The response secret proves the server is the maker's
The response secret MUST NOT be sent with any request PIU Scores makes and MUST be kept only as a hash, so it can never
be shown back: a saved secret shows as "Set" beside "Set a new one". The box takes up to 128 characters, any text is
accepted as the secret, and spaces around it are not part of it; "Generate one" MUST fill the box with a new secret -
`vfy_` followed by 48 lowercase hexadecimal characters - shown with a Copy button and "Copy it into your handler and
press Save. Only a hash is kept, so this is the last time you'll see it here." until the maker leaves the page. A Save
with a secret typed MUST replace the saved one and withdraw the webhook URL's verification; a Save with the box empty
MUST keep the saved secret.

#### Scenario: a new secret means verifying again
- **GIVEN** Planner's webhook URL was verified against its saved secret, and PlayerOne has generated a new secret
- **WHEN** PlayerOne presses Save
- **THEN** Planner's webhook URL shows "Not verified — nothing is being sent"

### Requirement: HOOKS-009 Save stores the header, then the secret, then the delivery
Save MUST first run the page's own checks (see HOOKS-002, HOOKS-004), then store the header value, then the secret
when one is typed, then the mode, webhook URL and mixes together, and say "Saved". A step that is refused MUST show its
refusal, MUST leave the steps before it saved and the steps after it not, and the section MUST then show the tool as it
is stored. A saved webhook URL that differs from the one before MUST withdraw the verification; changing only the mode
with the same URL MUST keep it, and a URL that differs from the saved one only in how it is written - the slash a bare
host is saved with, or the letter case of its host - MUST count as the same URL.

#### Scenario: a refused URL keeps the new header
- **GIVEN** private webhook targets are not allowed, Planner is in Player ping mode with a header value saved, and PlayerOne has typed a new header value and changed Your API to `http://localhost:5000/hook`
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
Verify MUST be shown whenever Your API holds a URL, and MUST be enabled only while a secret is saved, a webhook URL is
saved, the box holds the saved URL and no verification is running; the card MUST say why, and MUST show the URL's
state, as the table says.

| State | The card shows |
|---|---|
| No secret saved | Verify disabled, and "Save a verification secret first." |
| A secret saved, and the box holds a URL not yet saved | Verify disabled, and "Save first." |
| The saved URL not verified | "Not verified — nothing is being sent" |
| The saved URL verified | "Verified {date}", the day it was verified, as `24 Nov 2026` |
| A verification passed | "Verified — deliveries are on." |
| A verification failed | "Failed: {reason}", with the status code in brackets when the server answered, as `Failed: ClientError (404)` |
| Verify refused with a message | that message, and no result line |

#### Scenario: an edited URL waits for Save
- **GIVEN** Planner has a secret and the webhook URL `https://hooks.example.com/score` saved
- **WHEN** PlayerOne changes Your API to `https://hooks.example.com/v2/score`
- **THEN** Verify is disabled
- **AND** the card says "Save first."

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
the webhook URL verified at that moment.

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
| refused before sending (see HOOKS-006) | `RefusedTarget` |

#### Scenario: the secret inside a JSON answer
- **GIVEN** Planner's saved secret is `vfy_0123456789abcdef0123456789abcdef0123456789abcdef`
- **WHEN** Planner's server answers the verification with 200 and `{"ok":true,"secret":"vfy_0123456789abcdef0123456789abcdef0123456789abcdef"}`
- **THEN** Planner's webhook URL is verified

#### Scenario: the request echoed back
- **GIVEN** Planner's webhook URL is not verified
- **WHEN** Planner's server answers the verification with 200 and `{"type":"url_verification"}`
- **THEN** the result line reads "Failed: InvalidResponse (200)"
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
The Mixes card MUST offer every mix as a chip, the five the mix picker shows directly (XX, Phoenix, Phoenix 2, Rise and
Rise Arcade) first and the rest under "Older mixes ({n})", each group newest first, a picked chip lit, and a Save MUST
replace the tool's mixes with the ones picked. A tool with mixes picked hears only about those mixes, and a tool with
none picked about every mix (see DELIVERY-001, PGSESS-001).

#### Scenario: unpicking a mix
- **GIVEN** Planner has Phoenix and Phoenix 2 picked, and PlayerOne has unpicked Phoenix
- **WHEN** PlayerOne presses Save
- **THEN** Planner's Mixes card shows Phoenix 2 alone picked

### Requirement: HOOKS-015 Send a test fires a marked delivery about the maker
Once a tool's delivery mode is not Nothing and its webhook URL is verified, its maker MUST be offered "Send a test",
which MUST send one test delivery, as DELIVERY-006 states, on one of the tool's picked mixes or on Phoenix 2 when none
is picked, and say "Test sent — what came back is on Insights." In PIUGame session mode the button MUST still be
offered, and pressing it MUST be refused with DELIVERY-006's message, sending nothing.

#### Scenario: a Score Push test
- **GIVEN** Planner is in Score Push mode with a verified webhook URL and only Phoenix picked
- **WHEN** PlayerOne presses "Send a test"
- **THEN** Planner's server receives a test delivery about PlayerOne on Phoenix
- **AND** the page says "Test sent — what came back is on Insights."

### Requirement: HOOKS-016 The section warns that a delivery can arrive twice
While the selected mode is not Nothing, the Delivery card MUST say "A delivery can arrive twice. If PIU Scores
restarts mid-import, that import is sent again once it comes back — key your handler on the chart and the score's
recorded time rather than on each delivery being unique. PIUGame session deliveries are the exception: those are never
re-sent, because the session is gone by then."; when the same scores do arrive again is stated in DELIVERY-014, and a restart mid-import is not one of those
times.

#### Scenario: choosing Player ping
- **GIVEN** Planner's mode is Nothing
- **WHEN** PlayerOne selects `Player ping`
- **THEN** the Delivery card shows the arrive-twice notice

### Requirement: HOOKS-017 The old Debug address moves here for good
`GET /Developers/{toolId}/Debug` MUST answer with a permanent redirect (301) to `/Developers/{toolId}/webhooks` for any
tool id, whoever asks.

#### Scenario: an old bookmark
- **GIVEN** a maker kept a bookmark to their tool's Debug page
- **WHEN** they open it
- **THEN** the answer is a 301 to the tool's Webhooks section
